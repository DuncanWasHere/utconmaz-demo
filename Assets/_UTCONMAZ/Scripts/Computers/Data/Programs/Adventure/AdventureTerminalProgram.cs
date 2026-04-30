using System;
using System.Text;
using UnityEngine;

namespace Utconmaz.Computers {
    public sealed class AdventureTerminalProgram : ITerminalProgram, IInteractiveTerminalProgram {
        private readonly AdventureRuntime runtime;
        private readonly StringBuilder transcript = new();
        private readonly string userName;

        private bool needsInitialFrame = true;

        public AdventureTerminalProgram(AdventureRuntime runtime, string userName) {
            this.runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            this.userName = string.IsNullOrWhiteSpace(userName) ? "player" : userName;
        }

        public void OnKeyDown(KeyCode keyCode, bool ctrl, bool shift, bool alt) { }

        public bool IsFinished { get; private set; }

        public void Start() {
            AppendLine("Colossal Cave Adventure");
            AppendLine("Welcome, " + userName + ".");
            AppendLine(string.Empty);
            AppendLine(runtime.DescribeCurrentLocation(false));
            AppendPrompt();
        }

        public void Update(float deltaTime) { }

        public string GetFrame() {
            return transcript.ToString().TrimEnd();
        }

        public ShellCommandResult Submit(string input) {
            var command = (input ?? string.Empty).Trim();

            if (needsInitialFrame) {
                needsInitialFrame = false;
            }

            if (command.Length > 0) {
                AppendLine("> " + command);
            }

            var result = runtime.Execute(command);

            if (!string.IsNullOrWhiteSpace(result.Text)) {
                AppendLine(result.Text);
            }

            if (result.ShouldQuit) {
                IsFinished = true;
            } else {
                AppendPrompt();
            }

            return ShellCommandResult.Ok();
        }

        private void AppendPrompt() {
            AppendLine("> ");
        }

        private void AppendLine(string text) {
            if (transcript.Length > 0) {
                transcript.Append('\n');
            }

            transcript.Append(text ?? string.Empty);
        }
    }
}