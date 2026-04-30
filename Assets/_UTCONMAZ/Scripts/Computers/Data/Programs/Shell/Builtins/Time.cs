using System;
using System.Globalization;

namespace Utconmaz.Computers {
    public sealed class TimeBuiltin : IShellBuiltin {
        public string Name => "time";
        public string HelpText => "time COMMAND [ARG]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "time COMMAND [ARG]...");
            }

            var commandName = context.Arguments[0];
            var args = new string[context.Arguments.Length - 1];
            Array.Copy(context.Arguments, 1, args, 0, args.Length);

            var startedAt = DateTime.UtcNow;

            var result = context.Shell.ExecuteExpandedCommand(
                context.Shell.SecurityContext,
                string.Join(" ", context.Arguments),
                commandName,
                args
            );

            var elapsed = DateTime.UtcNow - startedAt;
            var timingLine = "real " + elapsed.TotalMilliseconds.ToString("0", CultureInfo.InvariantCulture) + "ms";

            if (string.IsNullOrWhiteSpace(result.Output)) {
                return result.Success
                    ? ShellCommandResult.Ok(timingLine)
                    : ShellCommandResult.Error(timingLine, result.ExitCode);
            }

            var combinedOutput = result.Output + "\n" + timingLine;

            return result.Success
                ? ShellCommandResult.Ok(combinedOutput)
                : ShellCommandResult.Error(combinedOutput, result.ExitCode);
        }
    }
}