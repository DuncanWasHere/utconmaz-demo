namespace Utconmaz.Computers {
    public interface IStandardInputCommandLineAdapter : ICommandLineAdapter {
        ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance, string stdinText);
    }
}
