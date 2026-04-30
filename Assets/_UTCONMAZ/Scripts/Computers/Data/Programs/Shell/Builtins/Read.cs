namespace Utconmaz.Computers {
    public sealed class ReadBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "read";
        public string HelpText => "read NAME";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            if (context.Arguments.Length != 1) {
                return Programtilities.UsageError(Name, "read NAME");
            }

            var variableName = context.Arguments[0];
            var value = stdinText ?? string.Empty;

            var newlineIndex = value.IndexOf('\n');
            if (newlineIndex >= 0) {
                value = value.Substring(0, newlineIndex);
            }

            value = value.TrimEnd('\r');
            context.Shell.SetVariable(variableName, value);
            return ShellCommandResult.Ok();
        }
    }
}