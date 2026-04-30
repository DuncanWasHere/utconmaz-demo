using System;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class LoggerBuiltin : IShellBuiltin {
        public string Name => "logger";
        public string HelpText => "logger MESSAGE...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "logger MESSAGE...");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string logDirectoryPath = "/var/log";
            string logFilePath = "/var/log/messages.log";

            DirectoryEntryState logDirectory = device.ResolveDirectory(logDirectoryPath);
            if (logDirectory == null) {
                return Programtilities.Error(Name, "log directory '/var/log' does not exist");
            }

            if (!logDirectory.CanWrite(
                    context.Shell.SecurityContext.EffectiveUser?.Id,
                    context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                    context.Shell.SecurityContext.IsInGroup
                )) {
                return Programtilities.Error(Name, "cannot write to '/var/log/messages.log': Permission denied");
            }

            string hostName = string.IsNullOrWhiteSpace(context.Shell.LocalDeviceState.HostName)
                ? context.Shell.LocalDeviceState.Id
                : context.Shell.LocalDeviceState.HostName;

            string message = string.Join(" ", context.Arguments);
            string line =
                DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") +
                " " +
                hostName +
                " " +
                context.Shell.EffectiveUserName +
                ": " +
                message;

            FileEntryState existingFile = device.GetFile(logFilePath);
            if (existingFile == null) {
                ShellCommandResult createResult = Programtilities.WriteTextFile(
                    context.Shell,
                    logFilePath,
                    line,
                    true
                );

                if (!createResult.Success) {
                    return createResult;
                }

                return ShellCommandResult.Ok();
            }

            if (existingFile.File is not TextFile textFile) {
                return Programtilities.Error(
                    Name,
                    "cannot write to '/var/log/messages.log': unsupported file type"
                );
            }

            string existingText = textFile.textContent ?? string.Empty;
            textFile.textContent = string.IsNullOrWhiteSpace(existingText)
                ? line
                : existingText.TrimEnd('\r', '\n') + "\n" + line;

            textFile.size = Encoding.UTF8.GetByteCount(textFile.textContent);
            return ShellCommandResult.Ok();
        }
    }
}
