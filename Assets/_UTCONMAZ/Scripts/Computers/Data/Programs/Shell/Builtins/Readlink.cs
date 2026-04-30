namespace Utconmaz.Computers {
    public sealed class ReadlinkBuiltin : IShellBuiltin {
        public string Name => "readlink";
        public string HelpText => "readlink FILE";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 1) {
                return Programtilities.UsageError(Name, "readlink FILE");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string path = context.Shell.ResolvePath(context.Arguments[0]);

            if (!device.TryGetSymbolicLink(path, out _, out SymbolicLinkFile symbolicLinkFile)) {
                return Programtilities.Error(Name, context.Arguments[0] + ": Invalid argument");
            }

            return ShellCommandResult.Ok(symbolicLinkFile.targetPath ?? string.Empty);
        }
    }
}
