using UnityEngine;

namespace Utconmaz.Computers {
    public sealed class TouchBuiltin : IShellBuiltin {
        public string Name => "touch";
        public string HelpText => "touch FILE...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "touch FILE...");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string actingAccountId = context.Shell.SecurityContext.EffectiveUser != null
                ? context.Shell.SecurityContext.EffectiveUser.Id
                : string.Empty;

            for (int i = 0; i < context.Arguments.Length; i++) {
                string originalPath = context.Arguments[i];
                string path = context.Shell.ResolvePath(originalPath);
                FileEntryState existing = device.GetFile(path);

                if (existing != null) {
                    continue;
                }

                string parentPath = ComputerPath.GetDirectoryName(path);
                string fileName = ComputerPath.GetFileName(path);
                DirectoryEntryState parent = device.GetDirectory(parentPath);

                if (parent == null) {
                    return Programtilities.Error(Name, "cannot touch '" + originalPath + "': No such file or directory");
                }

                if (!parent.CanWrite(
                        context.Shell.SecurityContext.EffectiveUser?.Id,
                        context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                        context.Shell.SecurityContext.IsInGroup
                    )) {
                    return Programtilities.Error(Name, "cannot touch '" + originalPath + "': Permission denied");
                }

                if (device.GetDirectory(path) != null) {
                    return Programtilities.Error(Name, "cannot touch '" + originalPath + "': Is a directory");
                }

                TextFile newFile = ScriptableObject.CreateInstance<TextFile>();
                newFile.name = fileName;
                newFile.textContent = string.Empty;
                newFile.size = 0;
                newFile.hideFlags = HideFlags.HideAndDontSave;

                FileEntryState created = device.CreateFile(
                    parentPath,
                    newFile,
                    fileName,
                    actingAccountId,
                    StorageEntryPermissions.DefaultFile()
                );

                if (created == null) {
                    return Programtilities.Error(Name, "cannot touch '" + originalPath + "'");
                }
            }

            return ShellCommandResult.Ok();
        }
    }
}
