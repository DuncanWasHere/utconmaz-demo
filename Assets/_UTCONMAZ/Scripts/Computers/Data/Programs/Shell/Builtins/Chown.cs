namespace Utconmaz.Computers {
    public sealed class ChownBuiltin : IShellBuiltin {
        public string Name => "chown";
        public string HelpText => "chown OWNER[:GROUP] FILE...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length < 2) {
                return Programtilities.UsageError(Name, "chown OWNER[:GROUP] FILE...");
            }

            if (!context.Shell.SecurityContext.IsRoot && !context.Shell.SecurityContext.Elevated) {
                return Programtilities.Error(Name, "Operation not permitted");
            }

            string ownerSpec = context.Arguments[0];
            string ownerName = ownerSpec;
            string groupName = string.Empty;

            int separatorIndex = ownerSpec.IndexOf(':');
            if (separatorIndex >= 0) {
                ownerName = ownerSpec.Substring(0, separatorIndex);
                groupName = ownerSpec.Substring(separatorIndex + 1);
            }

            ownerName = UserAccountState.NormalizePrincipal(ownerName);
            groupName = UserAccountState.NormalizePrincipal(groupName);

            if (string.IsNullOrWhiteSpace(ownerName)) {
                return Programtilities.Error(Name, "invalid user");
            }

            if (!context.Shell.LocalDeviceState.Security.TryGetAccount(ownerName, out UserAccountState targetAccount)) {
                return Programtilities.Error(Name, "invalid user: '" + ownerName + "'");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();

            for (int i = 1; i < context.Arguments.Length; i++) {
                string originalPath = context.Arguments[i];
                string path = context.Shell.ResolvePath(originalPath);

                FileEntryState file = device.GetFile(path);
                if (file != null) {
                    file.OwnerAccountId = targetAccount.Id;

                    if (!string.IsNullOrWhiteSpace(groupName)) {
                        file.EntryPermissions.groupName = groupName;
                    }

                    continue;
                }

                DirectoryEntryState directory = device.GetDirectory(path);
                if (directory != null) {
                    directory.OwnerAccountId = targetAccount.Id;

                    if (!string.IsNullOrWhiteSpace(groupName)) {
                        directory.EntryPermissions.groupName = groupName;
                    }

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
