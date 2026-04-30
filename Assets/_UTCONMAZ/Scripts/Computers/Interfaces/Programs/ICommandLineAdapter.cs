namespace Utconmaz.Computers {
    public interface ICommandLineAdapter {
        string CommandName { get; }
        string HelpText { get; }

        ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance);
    }
}
