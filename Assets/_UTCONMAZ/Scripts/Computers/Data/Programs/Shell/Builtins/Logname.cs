namespace Utconmaz.Computers {
    public sealed class LognameBuiltin : IShellBuiltin {
        public string Name => "logname";
        public string HelpText => "logname";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 0) {
                return Programtilities.Error(Name, "extra operand '" + context.Arguments[0] + "'");
            }

            return ShellCommandResult.Ok(context.Shell.AuthenticatedUserName);
        }
    }
}