namespace Utconmaz.Computers {
    public sealed class TrueBuiltin : IShellBuiltin {
        public string Name => "true";
        public string HelpText => "true";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return ShellCommandResult.Ok();
        }
    }
}