namespace Utconmaz.Computers {
    public sealed class MkdirBuiltin : IShellBuiltin {
        public string Name => "mkdir";
        public string HelpText => "mkdir DIRECTORY...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "mkdir DIRECTORY...");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string actingAccountId = context.Shell.SecurityContext.EffectiveUser != null
                ? context.Shell.SecurityContext.EffectiveUser.Id
                : string.Empty;

            for (int i = 0; i < context.Arguments.Length; i++) {
                string originalPath = context.Arguments[i];
                string path = context.Shell.ResolvePath(originalPath);
                string parentPath = ComputerPath.GetDirectoryName(path);
                string directoryName = ComputerPath.GetFileName(path);
                DirectoryEntryState parent = device.GetDirectory(parentPath);

                if (parent == null) {
                    return Programtilities.Error(
                        Name,
                        "cannot create directory '" + originalPath + "': No such file or directory"
                    );
                }

                if (!parent.CanWrite(
                        context.Shell.SecurityContext.EffectiveUser?.Id,
                        context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                        context.Shell.SecurityContext.IsInGroup
                    )) {
                    return Programtilities.Error(
                        Name,
                        "cannot create directory '" + originalPath + "': Permission denied"
                    );
                }

                if (device.GetDirectory(path) != null || device.GetFile(path) != null) {
                    return Programtilities.Error(
                        Name,
                        "cannot create directory '" + originalPath + "': File exists"
                    );
                }

                DirectoryEntryState created = device.CreateDirectory(
                    parentPath,
                    directoryName,
                    actingAccountId,
                    StorageEntryPermissions.DefaultDirectory()
                );

                if (created == null) {
                    return Programtilities.Error(Name, "cannot create directory '" + originalPath + "'");
                }
            }

            return ShellCommandResult.Ok();
        }
    }
}
