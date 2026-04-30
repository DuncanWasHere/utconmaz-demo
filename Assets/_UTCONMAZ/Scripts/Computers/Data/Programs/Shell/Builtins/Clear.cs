namespace Utconmaz.Computers {
    public sealed class ClearBuiltin : IShellBuiltin {
        public string Name => "clear";
        public string HelpText => "clear";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return ShellCommandResult.Ok(string.Empty);
        }
    }
}