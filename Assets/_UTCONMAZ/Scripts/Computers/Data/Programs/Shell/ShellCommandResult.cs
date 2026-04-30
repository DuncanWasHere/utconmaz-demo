using System;

namespace Utconmaz.Computers {
    public sealed class ShellCommandResult {
        private ShellCommandResult(
            bool success,
            int exitCode,
            string output,
            string color,
            ITerminalProgram program
        ) {
            Success = success;
            ExitCode = exitCode;
            Output = output ?? string.Empty;
            Color = string.IsNullOrWhiteSpace(color) ? string.Empty : color;
            Program = program;
        }

        public bool Success { get; }
        public int ExitCode { get; }
        public string Output { get; }
        public string Color { get; }
        public ITerminalProgram Program { get; }

        public bool HasColor => !string.IsNullOrWhiteSpace(Color);
        public bool HasProgram => Program != null;

        public static ShellCommandResult Ok(string output = "", string color = "") {
            return new ShellCommandResult(true, 0, output, color, null);
        }

        public static ShellCommandResult Ok(ITerminalProgram program) {
            if (program == null) {
                throw new ArgumentNullException(nameof(program));
            }

            return new ShellCommandResult(true, 0, string.Empty, string.Empty, program);
        }

        public static ShellCommandResult Error(string output, int exitCode = 1, string color = "#ff5555") {
            if (string.IsNullOrWhiteSpace(output)) {
                throw new ArgumentException(nameof(output));
            }

            return new ShellCommandResult(false, exitCode, output, color, null);
        }

        public ShellCommandResult WithColor(string color) {
            return new ShellCommandResult(Success, ExitCode, Output, color, Program);
        }
    }
}