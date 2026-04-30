namespace Utconmaz.Computers {
    public sealed class UnlinkBuiltin : IShellBuiltin {
        public string Name => "unlink";
        public string HelpText => "unlink FILE";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 1) {
                return Programtilities.UsageError(Name, "unlink FILE");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string actingAccountId = context.Shell.SecurityContext.EffectiveUser != null
                ? context.Shell.SecurityContext.EffectiveUser.Id
                : string.Empty;
            bool actingAsRoot = context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated;

            string originalPath = context.Arguments[0];
            string path = context.Shell.ResolvePath(originalPath);

            FileEntryState file = device.GetFile(path);
            if (file == null) {
                return Programtilities.Error(Name, "cannot unlink '" + originalPath + "': No such file or directory");
            }

            string parentPath = ComputerPath.GetDirectoryName(path);
            DirectoryEntryState parent = device.ResolveDirectory(parentPath);

            if (parent == null) {
                return Programtilities.Error(Name, "cannot unlink '" + originalPath + "'");
            }

            if (!parent.CanWrite(
                    context.Shell.SecurityContext.EffectiveUser?.Id,
                    actingAsRoot,
                    context.Shell.SecurityContext.IsInGroup
                )) {
                return Programtilities.Error(Name, "cannot unlink '" + originalPath + "': Permission denied");
            }

            FileEntryState removed = device.DeleteFile(path, actingAccountId, actingAsRoot);
            if (removed == null) {
                return Programtilities.Error(Name, "cannot unlink '" + originalPath + "'");
            }

            return ShellCommandResult.Ok();
        }
    }
}
