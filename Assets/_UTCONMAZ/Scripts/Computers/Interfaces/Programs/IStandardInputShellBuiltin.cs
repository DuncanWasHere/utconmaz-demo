namespace Utconmaz.Computers {
    public interface IStandardInputShellBuiltin : IShellBuiltin {
        ShellCommandResult Execute(ShellExecutionContext context, string stdinText);
    }
}
