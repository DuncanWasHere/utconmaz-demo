using System;

namespace Utconmaz.Computers {
    public sealed class LnBuiltin : IShellBuiltin {
        public string Name => "ln";
        public string HelpText => "ln -s TARGET LINK_NAME";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 3 || context.Arguments[0] != "-s") {
                return Programtilities.UsageError(Name, "ln -s TARGET LINK_NAME");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string actingAccountId = context.Shell.SecurityContext.EffectiveUser != null
                ? context.Shell.SecurityContext.EffectiveUser.Id
                : string.Empty;

            string targetArgument = context.Arguments[1];
            string linkArgument = context.Arguments[2];
            string linkPath = context.Shell.ResolvePath(linkArgument);
            string parentPath = ComputerPath.GetDirectoryName(linkPath);
            string linkName = ComputerPath.GetFileName(linkPath);

            DirectoryEntryState parent = device.ResolveDirectory(parentPath);
            if (parent == null) {
                return Programtilities.Error(
                    Name,
                    "failed to create symbolic link '" + linkArgument + "': No such file or directory"
                );
            }

            if (!parent.CanWrite(
                    context.Shell.SecurityContext.EffectiveUser?.Id,
                    context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                    context.Shell.SecurityContext.IsInGroup
                )) {
                return Programtilities.Error(
                    Name,
                    "failed to create symbolic link '" + linkArgument + "': Permission denied"
                );
            }

            if (device.GetFile(linkPath) != null || device.GetDirectory(linkPath) != null) {
                return Programtilities.Error(
                    Name,
                    "failed to create symbolic link '" + linkArgument + "': File exists"
                );
            }

            string resolvedTargetPath = targetArgument.StartsWith("/", StringComparison.Ordinal)
                ? ComputerPath.Normalize(targetArgument)
                : targetArgument;

            bool directory = device.ResolveDirectory(context.Shell.ResolvePath(targetArgument)) != null;

            FileEntryState created = device.CreateSymbolicLink(
                parentPath,
                linkName,
                resolvedTargetPath,
                directory,
                actingAccountId,
                StorageEntryPermissions.DefaultFile()
            );

            if (created == null) {
                return Programtilities.Error(Name, "failed to create symbolic link '" + linkArgument + "'");
            }

            return ShellCommandResult.Ok();
        }
    }
}
