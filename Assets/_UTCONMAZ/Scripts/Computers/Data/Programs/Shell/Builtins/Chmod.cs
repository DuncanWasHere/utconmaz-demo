using System;

namespace Utconmaz.Computers {
    public sealed class ChmodBuiltin : IShellBuiltin {
        public string Name => "chmod";
        public string HelpText => "chmod MODE FILE...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length < 2) {
                return Programtilities.UsageError(Name, "chmod MODE FILE...");
            }

            StorageEntryPermissions parsedPermissions;

            try {
                parsedPermissions = Programtilities.ParseMode(context.Arguments[0]);
            } catch (Exception exception) {
                return Programtilities.Error(Name, exception.Message.Replace("chmod: ", string.Empty));
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();

            for (int i = 1; i < context.Arguments.Length; i++) {
                string path = context.Shell.ResolvePath(context.Arguments[i]);

                FileEntryState file = device.GetFile(path);
                if (file != null) {
                    if (!Programtilities.CanChmod(context.Shell.SecurityContext, file.OwnerAccountId)) {
                        return Programtilities.Error(Name, context.Arguments[i] + ": Operation not permitted");
                    }

                    file.EntryPermissions.owner = parsedPermissions.owner;
                    file.EntryPermissions.group = parsedPermissions.group;
                    file.EntryPermissions.other = parsedPermissions.other;

                    if (!string.IsNullOrWhiteSpace(parsedPermissions.groupName)) {
                        file.EntryPermissions.groupName = parsedPermissions.groupName;
                    }

                    continue;
                }

                DirectoryEntryState directory = device.GetDirectory(path);
                if (directory != null) {
                    if (!Programtilities.CanChmod(context.Shell.SecurityContext, directory.OwnerAccountId)) {
                        return Programtilities.Error(Name, context.Arguments[i] + ": Operation not permitted");
                    }

                    directory.EntryPermissions.owner = parsedPermissions.owner;
                    directory.EntryPermissions.group = parsedPermissions.group;
                    directory.EntryPermissions.other = parsedPermissions.other;

                    if (!string.IsNullOrWhiteSpace(parsedPermissions.groupName)) {
                        directory.EntryPermissions.groupName = parsedPermissions.groupName;
                    }

                    continue;
                }

                return Programtilities.Error(
                    Name,
                    "cannot access '" + context.Arguments[i] + "': No such file or directory"
                );
            }

            return ShellCommandResult.Ok();
        }
    }
}
