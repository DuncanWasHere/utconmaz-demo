using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class FindBuiltin : IShellBuiltin {
        public string Name => "find";
        public string HelpText => "find [PATH]... [-name PATTERN]";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            List<string> startPaths = new List<string>();
            string namePattern = string.Empty;
            int argumentIndex = 0;

            while (argumentIndex < context.Arguments.Length) {
                string argument = context.Arguments[argumentIndex];

                if (argument == "-name") {
                    if (argumentIndex + 1 >= context.Arguments.Length) {
                        return Programtilities.Error(Name, "missing argument to `-name'");
                    }

                    namePattern = context.Arguments[argumentIndex + 1];
                    argumentIndex += 2;
                    continue;
                }

                if (argument.StartsWith("-", StringComparison.Ordinal)) {
                    return Programtilities.Error(Name, "unknown predicate '" + argument + "'");
                }

                startPaths.Add(argument);
                argumentIndex++;
            }

            if (startPaths.Count == 0) {
                startPaths.Add(context.Shell.CurrentDirectory);
            }

            StorageDeviceState storage = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            List<string> matches = new List<string>();

            for (int i = 0; i < startPaths.Count; i++) {
                string originalPath = startPaths[i];
                string resolvedPath = context.Shell.ResolvePath(originalPath);
                DirectoryEntryState startDirectory = storage.GetDirectory(resolvedPath);

                if (startDirectory == null) {
                    return Programtilities.Error(Name, "`" + originalPath + "': No such file or directory");
                }

                if (!startDirectory.CanRead(
                        context.Shell.SecurityContext.EffectiveUser?.Id,
                        context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                        context.Shell.SecurityContext.IsInGroup
                    ) ||
                    !startDirectory.CanExecute(
                        context.Shell.SecurityContext.EffectiveUser?.Id,
                        context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                        context.Shell.SecurityContext.IsInGroup
                    )) {
                    return Programtilities.Error(Name, "`" + originalPath + "': Permission denied");
                }

                FindMatches(matches, startDirectory, resolvedPath, namePattern, context.Shell.SecurityContext);
            }

            return ShellCommandResult.Ok(string.Join("\n", matches));
        }

        private static void FindMatches(
            List<string> matches,
            DirectoryEntryState directory,
            string path,
            string pattern,
            SecurityContext securityContext
        ) {
            if (string.IsNullOrEmpty(pattern) || NameMatches(directory.Name, pattern)) {
                matches.Add(path);
            }

            for (int i = 0; i < directory.Directories.Count; i++) {
                DirectoryEntryState child = directory.Directories[i];

                if (!child.CanRead(
                        securityContext.EffectiveUser?.Id,
                        securityContext.IsRoot || securityContext.Elevated,
                        securityContext.IsInGroup
                    ) ||
                    !child.CanExecute(
                        securityContext.EffectiveUser?.Id,
                        securityContext.IsRoot || securityContext.Elevated,
                        securityContext.IsInGroup
                    )) {
                    continue;
                }

                string childPath = path == "/"
                    ? "/" + child.Name
                    : path + "/" + child.Name;

                FindMatches(matches, child, childPath, pattern, securityContext);
            }

            for (int i = 0; i < directory.Files.Count; i++) {
                FileEntryState child = directory.Files[i];

                if (!child.CanRead(
                        securityContext.EffectiveUser?.Id,
                        securityContext.IsRoot || securityContext.Elevated,
                        securityContext.IsInGroup
                    )) {
                    continue;
                }

                if (!string.IsNullOrEmpty(pattern) && !NameMatches(child.GetFileName(), pattern)) {
                    continue;
                }

                string childPath = path == "/"
                    ? "/" + child.GetFileName()
                    : path + "/" + child.GetFileName();

                matches.Add(childPath);
            }
        }

        private static bool NameMatches(string name, string pattern) {
            return string.Equals(name, pattern, StringComparison.Ordinal);
        }
    }
}
