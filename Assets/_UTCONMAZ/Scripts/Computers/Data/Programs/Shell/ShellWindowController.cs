using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Utconmaz.Core;

namespace Utconmaz.Computers {
    public sealed class SnailWindowController : IDesktopWindowUpdater {
        private const string DefaultTextColor = "#c0c0c0";
        private const string PromptColor = "#6aa0ff";
        private const float ScrollStep = 18f;
        private readonly List<string> inputHistory = new();

        private readonly StringBuilder outputBuilder = new();
        private ITerminalProgram activeProgram;
        private string activeProgramFrame = string.Empty;
        private string currentInputText = string.Empty;

        private int historyIndex = -1;
        private TextField inputField;
        private VisualElement inputRow;
        private VisualElement inputTextInput;
        private Label outputLabel;
        private ScrollView outputScroll;
        private string pendingInput = string.Empty;
        private Label promptLabel;

        private VisualElement root;

        private SnailProgramInstance snail;
        private bool suppressInputValueChanged;

        public void Update() {
            snail.ShellSession.ResumeSleepingProcesses();
            HandleScrollWheel();

            if (activeProgram == null) {
                return;
            }

            activeProgram.Update(Time.unscaledDeltaTime);
            activeProgramFrame = GetFormattedProgramFrame(activeProgram);
            RenderOutput();

            if (!activeProgram.IsFinished) {
                return;
            }

            StopActiveProgram();
            EndActiveProgram();
        }

        public void Initialize(VisualElement rootElement, SnailProgramInstance snailInstance) {
            root = rootElement;
            snail = snailInstance;

            outputScroll = root.Q<ScrollView>("snail-output-scroll");
            outputLabel = root.Q<Label>("snail-output");
            promptLabel = root.Q<Label>("snail-prompt");
            inputField = root.Q<TextField>("snail-input");
            inputRow = root.Q<VisualElement>("snail-input-row");
            inputTextInput = inputField.Q(className: TextField.textInputUssName);

            outputLabel.enableRichText = true;
            promptLabel.enableRichText = true;

            inputField.multiline = true;

            root.focusable = true;

            root.RegisterCallback<KeyDownEvent>(OnRootKeyDown, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationMoveEvent>(OnRootNavigationMove, TrickleDown.TrickleDown);

            if (inputTextInput != null) {
                inputTextInput.RegisterCallback<KeyDownEvent>(OnInputKeyDown, TrickleDown.TrickleDown);
            } else {
                inputField.RegisterCallback<KeyDownEvent>(OnInputKeyDown, TrickleDown.TrickleDown);
            }

            inputField.RegisterValueChangedCallback(OnInputValueChanged);

            inputField.textSelection.selectAllOnFocus = false;
            inputField.textSelection.selectAllOnMouseUp = false;

            RefreshPrompt();
            RefreshInputMode();
            inputField.Focus();
        }

        public ShellCommandResult ExecuteCommand(string commandLine) {
            string sanitizedCommandLine = SanitizeSubmittedInput(commandLine);

            if (string.IsNullOrWhiteSpace(sanitizedCommandLine)) {
                RefreshPrompt();
                RefreshInputMode();
                RenderOutput();
                inputField.Focus();
                MoveCursorToEnd();
                return ShellCommandResult.Ok();
            }

            AppendTranscript(
                WrapColoredText(snail.ShellSession.GetPrompt() + " ", PromptColor) +
                EscapeRichText(sanitizedCommandLine)
            );

            inputHistory.Add(sanitizedCommandLine);
            historyIndex = -1;
            pendingInput = string.Empty;
            SetInputValue(string.Empty);

            ShellCommandResult result = snail.ShellSession.Execute(sanitizedCommandLine);
            ApplyShellResult(result);

            return result;
        }

        private void HandleScrollWheel() {
            Vector2 scrollValue = Controls.scrollWheelAction.ReadValue<Vector2>();

            if (scrollValue == Vector2.zero) {
                return;
            }

            Vector2 offset = outputScroll.scrollOffset;
            offset.y += -scrollValue.y * ScrollStep;

            if (offset.y < 0f) {
                offset.y = 0f;
            }

            outputScroll.scrollOffset = offset;
        }

        private void OnRootKeyDown(KeyDownEvent evt) {
            if (activeProgram == null) {
                return;
            }

            if (evt.ctrlKey && evt.keyCode == KeyCode.C) {
                evt.StopImmediatePropagation();
                InterruptActiveProgram();
                return;
            }

            if (activeProgram is IInteractiveTerminalProgram interactiveProgram) {
                interactiveProgram.OnKeyDown(evt.keyCode, evt.ctrlKey, evt.shiftKey, evt.altKey);
                evt.StopImmediatePropagation();
            }
        }

        private void OnRootNavigationMove(NavigationMoveEvent evt) {
            if (activeProgram == null) {
                return;
            }

            evt.StopPropagation();
            root.focusController?.IgnoreEvent(evt);
        }

        private void OnInputKeyDown(KeyDownEvent evt) {
            if (activeProgram != null && activeProgram is not ILineInputTerminalProgram) {
                evt.StopImmediatePropagation();
                inputField.focusController?.IgnoreEvent(evt);
                return;
            }

            if (evt.ctrlKey && evt.keyCode == KeyCode.C) {
                evt.StopImmediatePropagation();
                inputField.focusController?.IgnoreEvent(evt);

                if (activeProgram != null) {
                    InterruptActiveProgram();
                }

                return;
            }

            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) {
                evt.StopImmediatePropagation();
                evt.StopPropagation();
                inputField.focusController?.IgnoreEvent(evt);

                if (evt.shiftKey) {
                    InsertNewLineAtCaret();
                    return;
                }

                inputField.Blur();
                inputField.schedule.Execute(SubmitInput);
                return;
            }

            if (evt.keyCode == KeyCode.UpArrow) {
                evt.StopImmediatePropagation();
                inputField.focusController?.IgnoreEvent(evt);
                NavigateHistoryUp();
                return;
            }

            if (evt.keyCode == KeyCode.DownArrow) {
                evt.StopImmediatePropagation();
                inputField.focusController?.IgnoreEvent(evt);
                NavigateHistoryDown();
            }
        }

        private void OnInputValueChanged(ChangeEvent<string> evt) {
            if (suppressInputValueChanged) {
                return;
            }

            currentInputText = evt.newValue ?? string.Empty;

            if (historyIndex != -1) {
                string historyValue = inputHistory[historyIndex];

                if (!string.Equals(currentInputText, historyValue, StringComparison.Ordinal)) {
                    historyIndex = -1;
                }
            }
        }

        private void NavigateHistoryUp() {
            if (inputHistory.Count == 0) {
                return;
            }

            if (historyIndex == -1) {
                pendingInput = currentInputText;
                historyIndex = inputHistory.Count - 1;
            } else if (historyIndex > 0) {
                historyIndex--;
            }

            SetInputValue(inputHistory[historyIndex]);
        }

        private void NavigateHistoryDown() {
            if (inputHistory.Count == 0 || historyIndex == -1) {
                return;
            }

            if (historyIndex < inputHistory.Count - 1) {
                historyIndex++;
                SetInputValue(inputHistory[historyIndex]);
                return;
            }

            historyIndex = -1;
            SetInputValue(pendingInput);
        }

        private void SubmitInput() {
            string commandLine = SanitizeSubmittedInput(currentInputText);

            if (activeProgram is ILineInputTerminalProgram lineInputProgram) {
                bool hideSubmittedInput = activeProgram is ISecureLineInputTerminalProgram secureLineInputProgram &&
                                          secureLineInputProgram.HideSubmittedInput;

                if (!hideSubmittedInput && !string.IsNullOrEmpty(commandLine)) {
                    AppendTranscript(EscapeRichText(commandLine));
                }

                SetInputValue(string.Empty);

                ShellCommandResult lineResult = lineInputProgram.Submit(commandLine);

                if (!lineInputProgram.IsFinished) {
                    activeProgramFrame = GetFormattedProgramFrame(activeProgram);
                    RefreshInputMode();
                    RenderOutput();
                    inputField.Focus();
                    MoveCursorToEnd();
                    return;
                }

                if (!string.IsNullOrWhiteSpace(lineResult.Output)) {
                    AppendOutput(lineResult);
                }

                StopActiveProgram();
                EndActiveProgram();
                return;
            }

            ExecuteCommand(commandLine);
        }

        private void ApplyShellResult(ShellCommandResult result) {
            if (result == null) {
                RefreshPrompt();
                RefreshInputMode();
                RenderOutput();
                inputField.Focus();
                MoveCursorToEnd();
                return;
            }

            if (result.HasProgram) {
                activeProgram = result.Program;
                activeProgram.Start();
                activeProgramFrame = GetFormattedProgramFrame(activeProgram);
                RefreshInputMode();
                RenderOutput();
                inputField.Focus();
                MoveCursorToEnd();
                return;
            }

            if (!string.IsNullOrWhiteSpace(result.Output)) {
                AppendOutput(result);
            }

            RefreshPrompt();
            RefreshInputMode();
            RenderOutput();
            inputField.Focus();
            MoveCursorToEnd();
        }

        private void InsertNewLineAtCaret() {
            int start = Mathf.Min(inputField.cursorIndex, inputField.selectIndex);
            int end = Mathf.Max(inputField.cursorIndex, inputField.selectIndex);

            string text = currentInputText ?? string.Empty;
            string updated = text.Substring(0, start) + "\n" + text.Substring(end);

            SetInputValue(updated);

            int newCaretIndex = start + 1;
            inputField.schedule.Execute(() => {
                inputField.Focus();
                inputField.SelectRange(newCaretIndex, newCaretIndex);
            });
        }

        private void InterruptActiveProgram() {
            StopActiveProgram();
            AppendTranscript(WrapColoredText("^C", DefaultTextColor));
            EndActiveProgram();
        }

        private void StopActiveProgram() {
            if (activeProgram is IStoppableTerminalProgram stoppableProgram) {
                stoppableProgram.Stop();
            }
        }

        private void EndActiveProgram() {
            activeProgram = null;
            activeProgramFrame = string.Empty;
            RefreshPrompt();
            RefreshInputMode();
            RenderOutput();
            inputField.Focus();
            MoveCursorToEnd();
        }

        private void RefreshInputMode() {
            bool lineInputMode = activeProgram is ILineInputTerminalProgram;
            bool passwordMode = activeProgram is ISecureLineInputTerminalProgram secureLineInputProgram &&
                                secureLineInputProgram.IsPasswordInput;

            inputRow.style.display = lineInputMode || activeProgram == null
                ? DisplayStyle.Flex
                : DisplayStyle.None;

            inputField.SetEnabled(activeProgram == null || lineInputMode);
            inputField.isPasswordField = passwordMode;
            promptLabel.style.display = lineInputMode ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void SetInputValue(string value) {
            currentInputText = value ?? string.Empty;

            suppressInputValueChanged = true;
            inputField.value = currentInputText;
            suppressInputValueChanged = false;

            inputField.schedule.Execute(() => {
                inputField.Focus();
                MoveCursorToEnd();
            });
        }

        private void MoveCursorToEnd() {
            inputField.SelectRange(currentInputText.Length, currentInputText.Length);
        }

        private void RefreshPrompt() {
            promptLabel.text = WrapColoredText(snail.ShellSession.GetPrompt() + " ", PromptColor);
        }

        private void AppendOutput(ShellCommandResult result) {
            AppendOutput(result.Output, result.HasColor ? result.Color : DefaultTextColor);
        }

        private void AppendOutput(string text, string color) {
            AppendTranscript(WrapColoredText(text, color));
        }

        private void AppendTranscript(string richText) {
            if (outputBuilder.Length > 0) {
                outputBuilder.AppendLine();
            }

            outputBuilder.Append(richText);
            RenderOutput();
        }

        private void RenderOutput() {
            if (!string.IsNullOrEmpty(activeProgramFrame)) {
                if (outputBuilder.Length > 0) {
                    outputLabel.text = outputBuilder + "\n" + activeProgramFrame;
                } else {
                    outputLabel.text = activeProgramFrame;
                }
            } else {
                outputLabel.text = outputBuilder.ToString();
            }

            outputScroll.schedule.Execute(() => {
                float maxY = outputScroll.contentContainer.layout.height - outputScroll.layout.height;

                if (maxY < 0f) {
                    maxY = 0f;
                }

                outputScroll.scrollOffset = new Vector2(0f, maxY);
            });
        }

        private static string GetFormattedProgramFrame(ITerminalProgram program) {
            if (program is IRichTextTerminalProgram richTextProgram) {
                return richTextProgram.GetRichTextFrame();
            }

            return WrapColoredText(program.GetFrame(), DefaultTextColor);
        }

        private static string SanitizeSubmittedInput(string text) {
            return (text ?? string.Empty).Replace("\r\n", "\n").TrimEnd('\r', '\n');
        }

        private static string WrapColoredText(string text, string color) {
            string wrappedText = WrapNoParse(text);

            if (string.IsNullOrWhiteSpace(color)) {
                return wrappedText;
            }

            return "<color=" + color + ">" + wrappedText + "</color>";
        }

        private static string EscapeRichText(string text) {
            return WrapNoParse(text);
        }

        private static string WrapNoParse(string text) {
            string value = (text ?? string.Empty).Replace("\r\n", "\n");

            if (value.Length == 0) {
                return "<noparse></noparse>";
            }

            return "<noparse>" + value.Replace("</noparse>", "</noparse><noparse>") + "</noparse>";
        }
    }
}
