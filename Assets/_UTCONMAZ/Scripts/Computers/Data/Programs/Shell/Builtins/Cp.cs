using UnityEngine;

namespace Utconmaz.Computers {
    public sealed class CpBuiltin : IShellBuiltin {
        public string Name => "cp";
        public string HelpText => "cp SOURCE DEST";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 2) {
                return Programtilities.UsageError(Name, "cp SOURCE DEST");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string actingAccountId = context.Shell.SecurityContext.EffectiveUser != null
                ? context.Shell.SecurityContext.EffectiveUser.Id
                : string.Empty;

            string sourceArgument = context.Arguments[0];
            string destinationArgument = context.Arguments[1];

            string sourcePath = context.Shell.ResolvePath(sourceArgument);
            string destinationPath = context.Shell.ResolvePath(destinationArgument);

            FileEntryState sourceFile = device.GetFile(sourcePath);
            if (sourceFile == null) {
                return Programtilities.Error(Name, "cannot stat '" + sourceArgument + "': No such file or directory");
            }

            if (!sourceFile.CanRead(
                    context.Shell.SecurityContext.EffectiveUser?.Id,
                    context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                    context.Shell.SecurityContext.IsInGroup
                )) {
                return Programtilities.Error(
                    Name,
                    "cannot open '" + sourceArgument + "' for reading: Permission denied"
                );
            }

            DirectoryEntryState destinationDirectory = device.GetDirectory(destinationPath);
            string destinationParentPath;
            string destinationFileName;

            if (destinationDirectory != null) {
                destinationParentPath = destinationPath;
                destinationFileName = sourceFile.GetFileName();
            } else {
                destinationParentPath = ComputerPath.GetDirectoryName(destinationPath);
                destinationFileName = ComputerPath.GetFileName(destinationPath);
                destinationDirectory = device.GetDirectory(destinationParentPath);
            }

            if (destinationDirectory == null) {
                return Programtilities.Error(
                    Name,
                    "cannot create regular file '" + destinationArgument + "': No such file or directory"
                );
            }

            if (!destinationDirectory.CanWrite(
                    context.Shell.SecurityContext.EffectiveUser?.Id,
                    context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                    context.Shell.SecurityContext.IsInGroup
                )) {
                return Programtilities.Error(
                    Name,
                    "cannot create regular file '" + destinationArgument + "': Permission denied"
                );
            }

            string finalDestinationPath = ComputerPath.Combine(destinationParentPath, destinationFileName);

            if (device.GetDirectory(finalDestinationPath) != null) {
                return Programtilities.Error(Name, "cannot overwrite directory '" + destinationArgument + "'");
            }

            FileEntryState existingDestinationFile = device.GetFile(finalDestinationPath);
            if (existingDestinationFile != null) {
                FileEntryState removed = device.DeleteFile(
                    finalDestinationPath,
                    actingAccountId,
                    context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated
                );

                if (removed == null) {
                    return Programtilities.Error(Name, "cannot remove '" + destinationArgument + "'");
                }
            }

            File clonedFile = Object.Instantiate(sourceFile.File);
            clonedFile.name = destinationFileName;
            clonedFile.hideFlags = HideFlags.HideAndDontSave;

            FileEntryState created = device.CreateFile(
                destinationParentPath,
                clonedFile,
                destinationFileName,
                actingAccountId,
                new StorageEntryPermissions {
                    owner = sourceFile.EntryPermissions.owner,
                    group = sourceFile.EntryPermissions.group,
                    other = sourceFile.EntryPermissions.other,
                    groupName = sourceFile.EntryPermissions.groupName
                }
            );

            if (created == null) {
                return Programtilities.Error(Name, "cannot create regular file '" + destinationArgument + "'");
            }

            return ShellCommandResult.Ok();
        }
    }
}
