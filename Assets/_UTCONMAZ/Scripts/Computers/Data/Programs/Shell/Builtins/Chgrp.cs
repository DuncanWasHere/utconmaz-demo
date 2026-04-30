namespace Utconmaz.Computers {
    public sealed class ChgrpBuiltin : IShellBuiltin {
        public string Name => "chgrp";
        public string HelpText => "chgrp GROUP FILE...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length < 2) {
                return Programtilities.UsageError(Name, "chgrp GROUP FILE...");
            }

            string groupName = UserAccountState.NormalizePrincipal(context.Arguments[0]);
            if (string.IsNullOrWhiteSpace(groupName)) {
                return Programtilities.Error(Name, "invalid group");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();

            for (int i = 1; i < context.Arguments.Length; i++) {
                string originalPath = context.Arguments[i];
                string path = context.Shell.ResolvePath(originalPath);

                FileEntryState file = device.GetFile(path);
                if (file != null) {
                    if (!Programtilities.CanChmod(context.Shell.SecurityContext, file.OwnerAccountId)) {
                        return Programtilities.Error(
                            Name,
                            "changing group of '" + originalPath + "': Operation not permitted"
                        );
                    }

                    file.EntryPermissions.groupName = groupName;
                    continue;
                }

                DirectoryEntryState directory = device.GetDirectory(path);
                if (directory != null) {
                    if (!Programtilities.CanChmod(context.Shell.SecurityContext, directory.OwnerAccountId)) {
                        return Programtilities.Error(
                            Name,
                            "changing group of '" + originalPath + "': Operation not permitted"
                        );
                    }

                    directory.EntryPermissions.groupName = groupName;
                    continue;
                }

                return Programtilities.Error(
                    Name,
                    "cannot access '" + originalPath + "': No such file or directory"
                );
            }

            return ShellCommandResult.Ok();
        }
    }
}
