namespace Utconmaz.Computers {
    public interface ILineInputTerminalProgram {
        public bool IsFinished { get; }
        ShellCommandResult Submit(string input);
    }
}
