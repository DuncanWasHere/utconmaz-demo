using System.Text;

namespace Utconmaz.Computers {
    public sealed class CatBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "cat";
        public string HelpText => "cat [FILE]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            if (context.Arguments.Length == 0) {
                return ShellCommandResult.Ok(stdinText ?? string.Empty);
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            StringBuilder builder = new();

            for (int i = 0; i < context.Arguments.Length; i++) {
                string argument = context.Arguments[i];

                if (argument == "-") {
                    if (builder.Length > 0) {
                        builder.Append('\n');
                    }

                    builder.Append(stdinText ?? string.Empty);
                    continue;
                }

                string path = context.Shell.ResolvePath(argument);
                FileEntryState file = device.GetFile(path);

                if (file == null) {
                    return Programtilities.Error(Name, argument + ": No such file or directory");
                }

                if (!file.CanRead(
                        context.Shell.SecurityContext.EffectiveUser?.Id,
                        context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                        context.Shell.SecurityContext.IsInGroup
                    )) {
                    return Programtilities.Error(Name, argument + ": Permission denied");
                }

                if (file.File is not TextFile textFile) {
                    return Programtilities.Error(Name, argument + ": unsupported file type");
                }

                if (builder.Length > 0) {
                    builder.Append('\n');
                }

                builder.Append(textFile.textContent ?? string.Empty);
            }

            return ShellCommandResult.Ok(builder.ToString());
        }
    }
}
