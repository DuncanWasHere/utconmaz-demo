using System.Globalization;

namespace Utconmaz.Computers {
    public sealed class SleepBuiltin : IShellBuiltin {
        public string Name => "sleep";
        public string HelpText => "sleep NUMBER";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 1) {
                return Programtilities.UsageError(Name, "sleep NUMBER");
            }

            if (!double.TryParse(context.Arguments[0], NumberStyles.Float, CultureInfo.InvariantCulture,
                    out var seconds)) {
                return Programtilities.Error(Name, "invalid time interval '" + context.Arguments[0] + "'");
            }

            if (seconds < 0d) {
                return Programtilities.Error(Name, "invalid time interval '" + context.Arguments[0] + "'");
            }

            if (!context.Shell.HasCurrentProcess) {
                return Programtilities.Error(Name, "no current process is available to sleep");
            }

            throw new ShellSleepRequestException(seconds);
        }
    }
}