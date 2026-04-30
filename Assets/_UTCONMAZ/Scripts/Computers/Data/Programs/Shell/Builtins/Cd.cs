namespace Utconmaz.Computers {
    public sealed class CdBuiltin : IShellBuiltin {
        public string Name => "cd";
        public string HelpText => "cd [dir]";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length > 1) {
                return Programtilities.Error(Name, "too many arguments");
            }

            string targetPath = context.Arguments.Length == 0
                ? context.Shell.HomeDirectoryPath
                : context.Shell.ResolvePath(context.Arguments[0]);

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            DirectoryEntryState directory = device.GetDirectory(targetPath);

            if (directory == null) {
                return Programtilities.Error(
                    Name,
                    context.Arguments.Length == 0
                        ? "No such file or directory"
                        : context.Arguments[0] + ": No such file or directory"
                );
            }

            if (!directory.CanExecute(
                    context.Shell.SecurityContext.EffectiveUser?.Id,
                    context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                    context.Shell.SecurityContext.IsInGroup
                )) {
                return Programtilities.Error(
                    Name,
                    context.Arguments.Length == 0
                        ? "Permission denied"
                        : context.Arguments[0] + ": Permission denied"
                );
            }

            context.Shell.ChangeDirectory(targetPath);
            return ShellCommandResult.Ok();
        }
    }
}
