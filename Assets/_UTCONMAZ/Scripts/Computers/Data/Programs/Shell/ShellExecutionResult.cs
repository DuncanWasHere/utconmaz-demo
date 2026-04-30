namespace Utconmaz.Computers {
    public sealed class ShellExecutionResult {
        public ShellExecutionResult(ShellCommandResult commandResult, string stdout) {
            CommandResult = commandResult;
            Stdout = stdout ?? string.Empty;
        }

        public ShellCommandResult CommandResult { get; }
        public string Stdout { get; }
    }
}