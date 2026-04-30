using System.Text;

namespace Utconmaz.Computers {
    public sealed class DuBuiltin : IShellBuiltin {
        public string Name => "du";
        public string HelpText => "du [FILE]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            StringBuilder builder = new StringBuilder();

            if (context.Arguments.Length == 0) {
                return AppendEntry(builder, device, context.Shell.CurrentDirectory, context.Shell.CurrentDirectory, context);
            }

            for (int i = 0; i < context.Arguments.Length; i++) {
                if (i > 0) {
                    builder.Append('\n');
                }

                ShellCommandResult result = AppendEntry(
                    builder,
                    device,
                    context.Arguments[i],
                    context.Shell.ResolvePath(context.Arguments[i]),
                    context
                );

                if (!result.Success) {
                    return result;
                }
            }

            return ShellCommandResult.Ok(builder.ToString());
        }

        private static ShellCommandResult AppendEntry(
            StringBuilder builder,
            StorageDeviceState device,
            string originalPath,
            string resolvedPath,
            ShellExecutionContext context
        ) {
            DirectoryEntryState directory = device.GetDirectory(resolvedPath);
            if (directory != null) {
                long size = Programtilities.EstimateDirectorySize(directory);
                builder.Append(Programtilities.FormatBytes(size)).Append('\t').Append(originalPath);
                return ShellCommandResult.Ok();
            }

            FileEntryState file = device.GetFile(resolvedPath);
            if (file != null) {
                long size = file.File != null ? file.File.size : 0;
                builder.Append(Programtilities.FormatBytes(size)).Append('\t').Append(originalPath);
                return ShellCommandResult.Ok();
            }

            return Programtilities.Error("du", "cannot access '" + originalPath + "': No such file or directory");
        }
    }
}
