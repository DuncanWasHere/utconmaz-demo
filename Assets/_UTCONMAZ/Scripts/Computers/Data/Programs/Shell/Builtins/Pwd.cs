namespace Utconmaz.Computers {
    public sealed class PwdBuiltin : IShellBuiltin {
        public string Name => "pwd";
        public string HelpText => "pwd";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 0) {
                return Programtilities.Error(Name, "ignoring non-option arguments");
            }

            return ShellCommandResult.Ok(context.Shell.CurrentDirectory);
        }
    }
}