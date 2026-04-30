using System.Text;

namespace Utconmaz.Computers {
    public sealed class FileBuiltin : IShellBuiltin {
        public string Name => "file";
        public string HelpText => "file FILE...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "file FILE...");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            StringBuilder builder = new StringBuilder();

            for (int i = 0; i < context.Arguments.Length; i++) {
                string originalPath = context.Arguments[i];
                string path = context.Shell.ResolvePath(originalPath);

                if (i > 0) {
                    builder.Append('\n');
                }

                FileEntryState file = device.GetFile(path);
                if (file != null) {
                    string typeName = file.File switch {
                        SymbolicLinkFile linkFile => linkFile.directory
                            ? "symbolic link to directory"
                            : "symbolic link",
                        TextFile => "text",
                        ExecutableFile => "executable",
                        ImageFile => "image",
                        WebDocumentFile => "web document",
                        _ => "file"
                    };

                    builder.Append(originalPath).Append(": ").Append(typeName);

                    if (file.File is SymbolicLinkFile symbolicLinkFile) {
                        builder.Append(" -> ").Append(symbolicLinkFile.targetPath ?? string.Empty);
                    }

                    continue;
                }

                DirectoryEntryState directory = device.GetDirectory(path);
                if (directory != null) {
                    builder.Append(originalPath).Append(": directory");
                    continue;
                }

                builder.Append(originalPath).Append(": cannot open (No such file or directory)");
            }

            return ShellCommandResult.Ok(builder.ToString());
        }
    }
}
