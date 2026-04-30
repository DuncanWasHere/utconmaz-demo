namespace Utconmaz.Computers {
    public interface IShellBuiltin {
        string Name { get; }
        string HelpText { get; }

        ShellCommandResult Execute(ShellExecutionContext context);
    }
}
