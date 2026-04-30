namespace Utconmaz.Computers {
    public sealed class MvBuiltin : IShellBuiltin {
        public string Name => "mv";
        public string HelpText => "mv SOURCE DEST";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 2) {
                return Programtilities.UsageError(Name, "mv SOURCE DEST");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string actingAccountId = context.Shell.SecurityContext.EffectiveUser != null
                ? context.Shell.SecurityContext.EffectiveUser.Id
                : string.Empty;
            bool actingAsRoot = context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated;

            string sourceArgument = context.Arguments[0];
            string destinationArgument = context.Arguments[1];

            string sourcePath = context.Shell.ResolvePath(sourceArgument);
            string destinationPath = context.Shell.ResolvePath(destinationArgument);

            FileEntryState sourceFile = device.GetFile(sourcePath);
            if (sourceFile != null) {
                string destinationParentPath;
                string destinationFileName;
                DirectoryEntryState destinationDirectory = device.GetDirectory(destinationPath);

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
                        "cannot move '" + sourceArgument + "' to '" + destinationArgument + "': No such file or directory"
                    );
                }

                if (!destinationDirectory.CanWrite(
                        context.Shell.SecurityContext.EffectiveUser?.Id,
                        context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                        context.Shell.SecurityContext.IsInGroup
                    )) {
                    return Programtilities.Error(
                        Name,
                        "cannot move '" + sourceArgument + "' to '" + destinationArgument + "': Permission denied"
                    );
                }

                string finalDestinationPath = ComputerPath.Combine(destinationParentPath, destinationFileName);

                if (device.GetDirectory(finalDestinationPath) != null) {
                    return Programtilities.Error(Name, "cannot overwrite directory '" + destinationArgument + "'");
                }

                if (sourcePath == finalDestinationPath) {
                    return ShellCommandResult.Ok();
                }

                FileEntryState existingDestinationFile = device.GetFile(finalDestinationPath);
                if (existingDestinationFile != null) {
                    FileEntryState removedExisting = device.DeleteFile(finalDestinationPath, actingAccountId, actingAsRoot);
                    if (removedExisting == null) {
                        return Programtilities.Error(Name, "cannot remove '" + destinationArgument + "'");
                    }
                }

                string sourceParentPath = ComputerPath.GetDirectoryName(sourcePath);
                DirectoryEntryState sourceParent = device.GetDirectory(sourceParentPath);
                if (sourceParent == null) {
                    return Programtilities.Error(Name, "cannot stat '" + sourceArgument + "'");
                }

                if (!sourceParent.CanWrite(
                        context.Shell.SecurityContext.EffectiveUser?.Id,
                        context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                        context.Shell.SecurityContext.IsInGroup
                    )) {
                    return Programtilities.Error(Name, "cannot move '" + sourceArgument + "': Permission denied");
                }

                FileEntryState removedSource = sourceParent.RemoveFile(sourceFile.GetFileName());
                if (removedSource == null) {
                    return Programtilities.Error(Name, "cannot remove '" + sourceArgument + "'");
                }

                string originalName = removedSource.GetFileName();
                removedSource.SetFileName(destinationFileName);
                FileEntryState added = destinationDirectory.AddFile(removedSource);
                if (added == null) {
                    removedSource.SetFileName(originalName);
                    sourceParent.AddFile(removedSource);
                    return Programtilities.Error(
                        Name,
                        "cannot move '" + sourceArgument + "' to '" + destinationArgument + "'"
                    );
                }

                return ShellCommandResult.Ok();
            }

            DirectoryEntryState sourceDirectory = device.GetDirectory(sourcePath);
            if (sourceDirectory != null) {
                if (sourcePath == "/") {
                    return Programtilities.Error(Name, "cannot move '/': Invalid argument");
                }

                string sourceParentPath = ComputerPath.GetDirectoryName(sourcePath);
                DirectoryEntryState sourceParent = device.GetDirectory(sourceParentPath);
                if (sourceParent == null) {
                    return Programtilities.Error(Name, "cannot stat '" + sourceArgument + "'");
                }

                if (!sourceParent.CanWrite(
                        context.Shell.SecurityContext.EffectiveUser?.Id,
                        context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                        context.Shell.SecurityContext.IsInGroup
                    )) {
                    return Programtilities.Error(Name, "cannot move '" + sourceArgument + "': Permission denied");
                }

                DirectoryEntryState destinationDirectory = device.GetDirectory(destinationPath);
                string destinationParentPath;
                string destinationDirectoryName;

                if (destinationDirectory != null) {
                    destinationParentPath = destinationPath;
                    destinationDirectoryName = sourceDirectory.Name;
                } else {
                    destinationParentPath = ComputerPath.GetDirectoryName(destinationPath);
                    destinationDirectoryName = ComputerPath.GetFileName(destinationPath);
                    destinationDirectory = device.GetDirectory(destinationParentPath);
                }

                if (destinationDirectory == null) {
                    return Programtilities.Error(
                        Name,
                        "cannot move '" + sourceArgument + "' to '" + destinationArgument + "': No such file or directory"
                    );
                }

                if (!destinationDirectory.CanWrite(
                        context.Shell.SecurityContext.EffectiveUser?.Id,
                        context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                        context.Shell.SecurityContext.IsInGroup
                    )) {
                    return Programtilities.Error(
                        Name,
                        "cannot move '" + sourceArgument + "' to '" + destinationArgument + "': Permission denied"
                    );
                }

                string finalDestinationPath = ComputerPath.Combine(destinationParentPath, destinationDirectoryName);

                if (sourcePath == finalDestinationPath) {
                    return ShellCommandResult.Ok();
                }

                if (device.GetDirectory(finalDestinationPath) != null || device.GetFile(finalDestinationPath) != null) {
                    return Programtilities.Error(
                        Name,
                        "cannot move '" + sourceArgument + "' to '" + destinationArgument + "': File exists"
                    );
                }

                DirectoryEntryState removedSource = sourceParent.RemoveDirectory(sourceDirectory.Name);
                if (removedSource == null) {
                    return Programtilities.Error(Name, "cannot remove '" + sourceArgument + "'");
                }

                string originalName = removedSource.Name;
                removedSource.Name = destinationDirectoryName;
                DirectoryEntryState added = destinationDirectory.AddDirectory(removedSource);
                if (added == null) {
                    removedSource.Name = originalName;
                    sourceParent.AddDirectory(removedSource);
                    return Programtilities.Error(
                        Name,
                        "cannot move '" + sourceArgument + "' to '" + destinationArgument + "'"
                    );
                }

                return ShellCommandResult.Ok();
            }

            return Programtilities.Error(Name, "cannot stat '" + sourceArgument + "': No such file or directory");
        }
    }
}
