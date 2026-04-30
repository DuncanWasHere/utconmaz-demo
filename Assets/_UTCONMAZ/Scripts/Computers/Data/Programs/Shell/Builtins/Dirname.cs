namespace Utconmaz.Computers {
    public sealed class DirnameBuiltin : IShellBuiltin {
        public string Name => "dirname";
        public string HelpText => "dirname NAME";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 1) {
                return Programtilities.UsageError(Name, "dirname NAME");
            }

            return ShellCommandResult.Ok(ComputerPath.GetDirectoryName(context.Arguments[0]));
        }
    }
}