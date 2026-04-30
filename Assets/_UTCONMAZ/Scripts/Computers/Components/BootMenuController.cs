using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [RequireComponent(typeof(UIDocument))]
    public sealed class BootMenuController : ComputerScreen {
        private const float BiosBeepDelay = 0.15f;
        private const float LoadingDuration = 8.75f;
        private const float BlackScreenDuration = 1.5f;
        private const float LoadingStepInterval = 0.12f;
        private const float LoadingTravelDuration = 3.4f;

        [Header("BIOS Phase")] [Tooltip("Installed memory size in GiB shown by the BIOS memory test line.")]
        public int memory = 4;

        [Tooltip("Skips the boot sequence and immediately completes startup.")]
        public bool instantStartup;

        [Header("Loading Phase")] [Tooltip("Number of vertical stripes used inside the loading bar.")]
        public int progressStripeCount = 4;

        private VisualElement biosStage;
        private Label biosText;

        private Coroutine bootRoutine;

        private UIDocument document;
        private bool initialized;
        private VisualElement loadingStage;
        private VisualElement progressStripeScroller;

        private void OnEnable() {
            document = GetComponent<UIDocument>();
            document.visualTreeAsset = menuAsset;

            var root = document.rootVisualElement;
            biosStage = root.Q<VisualElement>("boot-bios-stage");
            biosText = root.Q<Label>("boot-bios-text");
            loadingStage = root.Q<VisualElement>("boot-loading-stage");
            progressStripeScroller = root.Q<VisualElement>("boot-progress-stripe-scroller");

            BuildProgressStripes();
            ResetVisualState();

            initialized = true;
            bootRoutine = StartCoroutine(BootRoutine());
        }

        private void OnDisable() {
            if (bootRoutine != null) {
                StopCoroutine(bootRoutine);
                bootRoutine = null;
            }

            initialized = false;
        }

        private void BuildProgressStripes() {
            progressStripeScroller.Clear();

            var stripeCount = Mathf.Max(progressStripeCount, 1);

            for (var i = 0; i < stripeCount; i++) {
                var stripe = new VisualElement();
                stripe.AddToClassList("boot-progress-stripe");
                progressStripeScroller.Add(stripe);
            }
        }

        private void ResetVisualState() {
            biosStage.style.display = DisplayStyle.Flex;
            loadingStage.style.display = DisplayStyle.None;
            biosText.text = string.Empty;
            progressStripeScroller.style.translate = new Translate(new Length(-120f, LengthUnit.Pixel), 0);
        }

        private IEnumerator BootRoutine() {
            ResetVisualState();

            if (instantStartup) {
                if (TryFailBootIfIntegrityBroken()) {
                    bootRoutine = null;
                    yield break;
                }

                biosStage.style.display = DisplayStyle.None;
                loadingStage.style.display = DisplayStyle.None;
                yield return null;
                bootRoutine = null;
                computer.OnBootComplete();
                enabled = false;
                yield break;
            }

            yield return new WaitForSecondsRealtime(BiosBeepDelay);
            computer.PlayBiosBeep();

            yield return RunBiosPhase();

            if (!initialized) {
                yield break;
            }

            if (TryFailBootIfIntegrityBroken()) {
                bootRoutine = null;
                yield break;
            }

            biosStage.style.display = DisplayStyle.None;
            loadingStage.style.display = DisplayStyle.Flex;

            yield return RunLoadingPhase();

            if (!initialized) {
                yield break;
            }

            computer.PlayBootCompleteAudio();

            loadingStage.style.display = DisplayStyle.None;
            yield return new WaitForSecondsRealtime(BlackScreenDuration);

            if (!initialized) {
                yield break;
            }

            bootRoutine = null;
            computer.OnBootComplete();
            enabled = false;
        }

        private IEnumerator RunBiosPhase() {
            var biosLines = BuildBiosLines();

            for (var i = 0; i < biosLines.Count; i++) {
                if (!initialized) {
                    yield break;
                }

                var line = biosLines[i];

                if (!line.HasCompletion) {
                    biosText.text += line.text + "\n";
                    continue;
                }

                yield return AnimateBiosCheckLine(line);
            }
        }

        private IEnumerator AnimateBiosCheckLine(BiosLine line) {
            var dotCount = Mathf.Max(1, line.dotCount);
            var stepDuration = line.duration / dotCount;

            AppendLine(line.text);

            for (var i = 1; i <= dotCount; i++) {
                if (!initialized) {
                    yield break;
                }

                yield return new WaitForSecondsRealtime(stepDuration);

                if (!initialized) {
                    yield break;
                }

                ReplaceLastLine(line.text + " " + new string('.', i));
            }

            ReplaceLastLine(line.text + " " + new string('.', dotCount) + line.completion);
        }

        private IEnumerator RunLoadingPhase() {
            var elapsed = 0f;

            yield return null;

            var viewportWidth = progressStripeScroller.parent.layout.width;
            var contentWidth = progressStripeScroller.layout.width;

            if (viewportWidth <= 0f || contentWidth <= 0f) {
                Debug.LogError(
                    $"BootMenuController: Invalid stripe layout during loading. Viewport={viewportWidth}, Content={contentWidth}.",
                    this
                );
                throw new InvalidOperationException(
                    "BootMenuController requires valid layout sizes for stripe animation.");
            }

            var startX = -contentWidth;
            var endX = viewportWidth;
            var travelDistance = endX - startX;
            var stepsPerPass = Mathf.Max(1, Mathf.RoundToInt(LoadingTravelDuration / LoadingStepInterval));
            var stepDistance = travelDistance / stepsPerPass;
            var currentX = startX;

            progressStripeScroller.style.translate =
                new Translate(new Length(currentX, LengthUnit.Pixel), 0);

            while (elapsed < LoadingDuration) {
                if (!initialized) {
                    yield break;
                }

                yield return new WaitForSecondsRealtime(LoadingStepInterval);

                if (!initialized) {
                    yield break;
                }

                elapsed += LoadingStepInterval;
                currentX += stepDistance;

                if (currentX >= endX) {
                    currentX = startX;
                }

                progressStripeScroller.style.translate =
                    new Translate(new Length(currentX, LengthUnit.Pixel), 0);
            }

            progressStripeScroller.style.translate =
                new Translate(new Length(endX, LengthUnit.Pixel), 0);
        }

        private void AppendLine(string line) {
            biosText.text += line + "\n";
        }

        private void ReplaceLastLine(string line) {
            var current = biosText.text ?? string.Empty;
            var lines = current.Split('\n');

            if (lines.Length == 0) {
                biosText.text = line + "\n";
                return;
            }

            var lastLineIndex = lines.Length - 1;

            if (lastLineIndex > 0 && lines[lastLineIndex].Length == 0) {
                lastLineIndex--;
            }

            if (lastLineIndex < 0) {
                biosText.text = line + "\n";
                return;
            }

            lines[lastLineIndex] = line;

            var builder = new StringBuilder();
            for (var i = 0; i < lines.Length; i++) {
                builder.Append(lines[i]);

                if (i < lines.Length - 1) {
                    builder.Append('\n');
                }
            }

            if (builder.Length == 0 || builder[builder.Length - 1] != '\n') {
                builder.Append('\n');
            }

            biosText.text = builder.ToString();
        }

        private List<BiosLine> BuildBiosLines() {
            var memoryKiB = memory * 1024L * 1024L;

            return new List<BiosLine> {
                new("Bleichert BIOS v12.00PG, An ISCS Silicon Award Winner"),
                new("Copyright (C) 1994-2032, Bleichert Infraware, Inc."),
                new(string.Empty),
                new("Bravo b1050SR Chipset"),
                new(string.Empty),
                new("Main Processor : Bravo Sierra(R) 4 2.00GHz(200x10)"),
                new("testing memory", $" OK ({memoryKiB} KiB)", 2.7f),
                new("detecting ide drives", " OK", 0.45f, 3),
                new("detecting usb devices", " OK", 0.4f, 3),
                new("initializing keyboard", " OK", 0.3f, 2),
                new("initializing video", " OK", 0.35f, 2),
                new("verifying dmi pool data", " OK", 0.95f, 4),
                new("checking boot media", " OK", 2.35f),
                new("starting operating system", " OK", 0.5f, 3)
            };
        }

        private bool TryFailBootIfIntegrityBroken() {
            if (computer.DeviceState.GetPrimaryStorageDeviceOrThrow().CanBootSystem()) {
                return false;
            }

            ShowBootFailure();
            return true;
        }

        private void ShowBootFailure() {
            biosStage.style.display = DisplayStyle.Flex;
            loadingStage.style.display = DisplayStyle.None;

            var builder = new StringBuilder();
            builder.AppendLine("Bleichert BIOS v12.00PG, An ISCS Silicon Award Winner");
            builder.AppendLine("Copyright (C) 1994-2032, Bleichert Infraware, Inc.");
            builder.AppendLine();
            builder.AppendLine("checking boot media ...... FAILED");
            builder.AppendLine();
            builder.AppendLine("SYSTEM HALTED");
            builder.AppendLine("No bootable disk image found.");

            biosText.text = builder.ToString();
        }

        private sealed class BiosLine {
            public readonly string completion;
            public readonly int dotCount;
            public readonly float duration;
            public readonly string text;

            public BiosLine(string text) {
                this.text = text;
            }

            public BiosLine(string text, string completion, float duration, int dotCount = 6) {
                this.text = text;
                this.completion = completion;
                this.duration = duration;
                this.dotCount = dotCount;
            }

            public bool HasCompletion => !string.IsNullOrEmpty(completion);
        }
    }
}