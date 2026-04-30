using System;
using System.Collections.Generic;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class LsBuiltin : IShellBuiltin {
        public string Name => "ls";
        public string HelpText => "ls [-a] [FILE]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            bool showAll = false;
            int argumentIndex = 0;

            while (argumentIndex < context.Arguments.Length) {
                string argument = context.Arguments[argumentIndex];

                if (argument == "--") {
                    argumentIndex++;
                    break;
                }

                if (argument == "-a") {
                    showAll = true;
                    argumentIndex++;
                    continue;
                }

                if (argument.StartsWith("-", StringComparison.Ordinal) && argument != "-") {
                    return Programtilities.Error(Name, "invalid option -- '" + argument + "'");
                }

                break;
            }

            List<string> operands = new List<string>();

            for (int i = argumentIndex; i < context.Arguments.Length; i++) {
                operands.Add(context.Arguments[i]);
            }

            if (operands.Count == 0) {
                operands.Add(context.Shell.CurrentDirectory);
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            StringBuilder output = new StringBuilder();
            bool multipleOperands = operands.Count > 1;

            for (int operandIndex = 0; operandIndex < operands.Count; operandIndex++) {
                string operand = operands[operandIndex];
                string targetPath = operand == "-"
                    ? context.Shell.CurrentDirectory
                    : context.Shell.ResolvePath(operand);

                DirectoryEntryState directory = device.GetDirectory(targetPath);
                if (directory != null) {
                    if (!directory.CanRead(
                            context.Shell.SecurityContext.EffectiveUser?.Id,
                            context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                            context.Shell.SecurityContext.IsInGroup
                        ) ||
                        !directory.CanExecute(
                            context.Shell.SecurityContext.EffectiveUser?.Id,
                            context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                            context.Shell.SecurityContext.IsInGroup
                        )) {
                        return Programtilities.Error(Name, operand + ": Permission denied");
                    }

                    List<string> entries = new List<string>();

                    for (int i = 0; i < directory.Directories.Count; i++) {
                        DirectoryEntryState child = directory.Directories[i];
                        if (!showAll && child.Name.StartsWith(".", StringComparison.Ordinal)) {
                            continue;
                        }

                        entries.Add(child.Name + "/");
                    }

                    for (int i = 0; i < directory.Files.Count; i++) {
                        FileEntryState child = directory.Files[i];
                        if (!showAll && child.Name.StartsWith(".", StringComparison.Ordinal)) {
                            continue;
                        }

                        entries.Add(child.GetFileName());
                    }

                    entries.Sort(StringComparer.OrdinalIgnoreCase);

                    if (output.Length > 0) {
                        output.Append('\n');
                    }

                    if (multipleOperands) {
                        output.Append(operand).Append(':').Append('\n');
                    }

                    output.Append(string.Join("\n", entries));
                    continue;
                }

                FileEntryState file = device.GetFile(targetPath);
                if (file == null) {
                    return Programtilities.Error(Name, "cannot access '" + operand + "': No such file or directory");
                }

                if (!file.CanRead(
                        context.Shell.SecurityContext.EffectiveUser?.Id,
                        context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                        context.Shell.SecurityContext.IsInGroup
                    )) {
                    return Programtilities.Error(Name, "cannot access '" + operand + "': Permission denied");
                }

                if (output.Length > 0) {
                    output.Append('\n');
                }

                if (multipleOperands) {
                    output.Append(operand).Append(':').Append('\n');
                }

                output.Append(file.GetFileName());
            }

            return ShellCommandResult.Ok(output.ToString());
        }
    }
}
