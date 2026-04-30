namespace Utconmaz.Computers {
    public sealed class RmDirBuiltin : IShellBuiltin {
        public string Name => "rmdir";
        public string HelpText => "rmdir DIRECTORY...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "rmdir DIRECTORY...");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();

            for (int i = 0; i < context.Arguments.Length; i++) {
                string originalPath = context.Arguments[i];
                string path = context.Shell.ResolvePath(originalPath);

                if (path == "/") {
                    return Programtilities.Error(Name, "failed to remove '/': Invalid argument");
                }

                DirectoryEntryState directory = device.GetDirectory(path);
                if (directory == null) {
                    return Programtilities.Error(
                        Name,
                        "failed to remove '" + originalPath + "': No such file or directory"
                    );
                }

                if (directory.Files.Count > 0 || directory.Directories.Count > 0) {
                    return Programtilities.Error(
                        Name,
                        "failed to remove '" + originalPath + "': Directory not empty"
                    );
                }

                string parentPath = ComputerPath.GetDirectoryName(path);
                DirectoryEntryState parent = device.GetDirectory(parentPath);

                if (parent == null) {
                    return Programtilities.Error(Name, "failed to remove '" + originalPath + "'");
                }

                if (!parent.CanWrite(
                        context.Shell.SecurityContext.EffectiveUser?.Id,
                        context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                        context.Shell.SecurityContext.IsInGroup
                    )) {
                    return Programtilities.Error(
                        Name,
                        "failed to remove '" + originalPath + "': Permission denied"
                    );
                }

                DirectoryEntryState removed = parent.RemoveDirectory(directory.Name);
                if (removed == null) {
                    return Programtilities.Error(Name, "failed to remove '" + originalPath + "'");
                }
            }

            return ShellCommandResult.Ok();
        }
    }
}
