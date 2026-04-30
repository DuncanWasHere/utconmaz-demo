namespace Utconmaz.Computers {
    public sealed class WhoAmIBuiltin : IShellBuiltin {
        public string Name => "whoami";
        public string HelpText => "whoami";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return ShellCommandResult.Ok(context.Shell.EffectiveUserName);
        }
    }
}