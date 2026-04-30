using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class GrepBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "grep";
        public string HelpText => "grep [-i] PATTERN [FILE]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "grep [-i] PATTERN [FILE]...");
            }

            bool ignoreCase = false;
            int argumentIndex = 0;

            while (argumentIndex < context.Arguments.Length) {
                string option = context.Arguments[argumentIndex];

                if (option == "--") {
                    argumentIndex++;
                    break;
                }

                if (option == "-i") {
                    ignoreCase = true;
                    argumentIndex++;
                    continue;
                }

                if (option.StartsWith("-", StringComparison.Ordinal) && option != "-") {
                    return Programtilities.Error(Name, "invalid option -- '" + option + "'");
                }

                break;
            }

            if (argumentIndex >= context.Arguments.Length) {
                return Programtilities.UsageError(Name, "grep [-i] PATTERN [FILE]...");
            }

            string pattern = context.Arguments[argumentIndex];
            argumentIndex++;

            StringComparison comparison = ignoreCase
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            List<string> outputLines = new List<string>();

            if (argumentIndex < context.Arguments.Length) {
                StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
                bool includeFileName = context.Arguments.Length - argumentIndex > 1;

                for (int i = argumentIndex; i < context.Arguments.Length; i++) {
                    string fileArgument = context.Arguments[i];

                    if (fileArgument == "-") {
                        AppendMatches(outputLines, string.Empty, stdinText ?? string.Empty, pattern, comparison, false);
                        continue;
                    }

                    string path = context.Shell.ResolvePath(fileArgument);
                    FileEntryState file = device.GetFile(path);

                    if (file == null) {
                        return Programtilities.Error(Name, fileArgument + ": No such file or directory");
                    }

                    if (!file.CanRead(
                            context.Shell.SecurityContext.EffectiveUser?.Id,
                            context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                            context.Shell.SecurityContext.IsInGroup
                        )) {
                        return Programtilities.Error(Name, fileArgument + ": Permission denied");
                    }

                    if (file.File is not TextFile textFile) {
                        return Programtilities.Error(Name, fileArgument + ": unsupported file type");
                    }

                    AppendMatches(outputLines, fileArgument, textFile.textContent, pattern, comparison, includeFileName);
                }
            } else {
                AppendMatches(outputLines, string.Empty, stdinText ?? string.Empty, pattern, comparison, false);
            }

            if (outputLines.Count == 0) {
                return ShellCommandResult.Error(string.Empty);
            }

            return ShellCommandResult.Ok(string.Join("\n", outputLines));
        }

        private static void AppendMatches(
            List<string> outputLines,
            string fileName,
            string text,
            string pattern,
            StringComparison comparison,
            bool includeFileName
        ) {
            string[] lines = (text ?? string.Empty).Replace("\r\n", "\n").Split('\n');

            for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++) {
                string line = lines[lineIndex];

                if (line.IndexOf(pattern, comparison) < 0) {
                    continue;
                }

                if (includeFileName) {
                    outputLines.Add(fileName + ":" + line);
                } else {
                    outputLines.Add(line);
                }
            }
        }
    }
}
