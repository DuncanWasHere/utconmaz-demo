using System;

namespace Utconmaz.Computers {
    public sealed class ShellExecutionContext {
        public ShellExecutionContext(ShellSession shell, string rawInput, string[] arguments) {
            Shell = shell ?? throw new ArgumentNullException(nameof(shell));
            ComputerDevice = shell.LocalDeviceState ?? throw new InvalidOperationException(
                "Shell execution context requires a local computer device state."
            );
            RawInput = rawInput ?? string.Empty;
            Arguments = arguments ?? Array.Empty<string>();
        }

        public ShellSession Shell { get; }
        public ComputerDeviceState ComputerDevice { get; }
        public string RawInput { get; }
        public string[] Arguments { get; }
    }
}
