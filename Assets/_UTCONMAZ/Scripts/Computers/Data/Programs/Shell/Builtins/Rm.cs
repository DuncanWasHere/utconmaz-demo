using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class RmBuiltin : IShellBuiltin {
        public string Name => "rm";
        public string HelpText => "rm [-r] FILE...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "rm [-r] FILE...");
            }

            bool recursive = false;
            List<string> operands = new List<string>();

            for (int i = 0; i < context.Arguments.Length; i++) {
                string arg = context.Arguments[i];

                if (arg == "--") {
                    for (int j = i + 1; j < context.Arguments.Length; j++) {
                        operands.Add(context.Arguments[j]);
                    }

                    break;
                }

                if (arg == "-r" || arg == "-R" || arg == "-rf" || arg == "-fr") {
                    recursive = true;
                    continue;
                }

                if (arg.StartsWith("-", StringComparison.Ordinal) && arg != "-") {
                    return Programtilities.Error(Name, "invalid option -- '" + arg + "'");
                }

                operands.Add(arg);
            }

            if (operands.Count == 0) {
                return Programtilities.UsageError(Name, "rm [-r] FILE...");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string actingAccountId = context.Shell.SecurityContext.EffectiveUser != null
                ? context.Shell.SecurityContext.EffectiveUser.Id
                : string.Empty;
            bool actingAsRoot = context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated;

            for (int i = 0; i < operands.Count; i++) {
                string originalPath = operands[i];
                string path = context.Shell.ResolvePath(originalPath);

                if (path == "/") {
                    return Programtilities.Error(Name, "it is dangerous to operate recursively on '/'");
                }

                FileEntryState file = device.GetFile(path);
                if (file != null) {
                    string parentPath = ComputerPath.GetDirectoryName(path);
                    DirectoryEntryState parent = device.GetDirectory(parentPath);

                    if (parent == null) {
                        return Programtilities.Error(Name, "cannot remove '" + originalPath + "'");
                    }

                    if (!parent.CanWrite(
                            context.Shell.SecurityContext.EffectiveUser?.Id,
                            actingAsRoot,
                            context.Shell.SecurityContext.IsInGroup
                        )) {
                        return Programtilities.Error(Name, "cannot remove '" + originalPath + "': Permission denied");
                    }

                    FileEntryState removedFile = device.DeleteFile(path, actingAccountId, actingAsRoot);
                    if (removedFile == null) {
                        return Programtilities.Error(Name, "cannot remove '" + originalPath + "'");
                    }

                    continue;
                }

                DirectoryEntryState directory = device.GetDirectory(path);
                if (directory != null) {
                    if (!recursive) {
                        return Programtilities.Error(Name, "cannot remove '" + originalPath + "': Is a directory");
                    }

                    string parentPath = ComputerPath.GetDirectoryName(path);
                    string directoryName = ComputerPath.GetFileName(path);
                    DirectoryEntryState parent = device.GetDirectory(parentPath);

                    if (parent == null) {
                        return Programtilities.Error(Name, "cannot remove '" + originalPath + "'");
                    }

                    if (!parent.CanWrite(
                            context.Shell.SecurityContext.EffectiveUser?.Id,
                            actingAsRoot,
                            context.Shell.SecurityContext.IsInGroup
                        )) {
                        return Programtilities.Error(Name, "cannot remove '" + originalPath + "': Permission denied");
                    }

                    if (!Programtilities.RemoveDirectoryRecursive(parent, directoryName, context.Shell.SecurityContext)) {
                        return Programtilities.Error(Name, "cannot remove '" + originalPath + "'");
                    }

                    continue;
                }

                return Programtilities.Error(Name, "cannot remove '" + originalPath + "': No such file or directory");
            }

            return ShellCommandResult.Ok();
        }
    }
}
