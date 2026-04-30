namespace Utconmaz.Computers {
    public sealed class FalseBuiltin : IShellBuiltin {
        public string Name => "false";
        public string HelpText => "false";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return ShellCommandResult.Error(string.Empty);
        }
    }
}