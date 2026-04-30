using System;

namespace Utconmaz.Computers {
    public sealed class ShBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "sh";
        public string HelpText => "sh [FILE]\nsh -c COMMAND";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            if (context.Arguments.Length == 0) {
                return ShellExecutor.ExecuteScript(
                    context.Shell,
                    context.Shell.SecurityContext,
                    stdinText ?? string.Empty
                );
            }

            if (context.Arguments.Length == 2 && context.Arguments[0] == "-c") {
                return context.Shell.ExecuteWithSecurityContext(
                    context.Shell.SecurityContext,
                    context.Arguments[1]
                );
            }

            if (context.Arguments.Length == 1) {
                try {
                    var scriptText = Programtilities.ReadAllText(context.Shell, context.Arguments[0]);
                    var body = ShellScriptRuntime.ExtractBody(scriptText);
                    return ShellExecutor.ExecuteScript(
                        context.Shell,
                        context.Shell.SecurityContext,
                        body
                    );
                } catch (Exception exception) {
                    return Programtilities.Error(Name, exception.Message);
                }
            }

            return Programtilities.UsageError(Name, "sh [FILE]");
        }
    }
}