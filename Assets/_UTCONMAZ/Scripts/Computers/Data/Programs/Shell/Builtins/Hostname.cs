namespace Utconmaz.Computers {
    public sealed class HostnameBuiltin : IShellBuiltin {
        public string Name => "hostname";
        public string HelpText => "hostname";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 0) {
                return Programtilities.Error(Name, "extra operand '" + context.Arguments[0] + "'");
            }

            var node = context.Shell.LocalDeviceState;
            var host = string.IsNullOrWhiteSpace(node.HostName) ? node.Id : node.HostName;
            return ShellCommandResult.Ok(host);
        }
    }
}