using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Utconmaz.Computers {
    public static class Programtilities {
        public static bool CanChmod(SecurityContext securityContext, string ownerAccountId) {
            if (securityContext == null) {
                return false;
            }

            if (securityContext.IsRoot || securityContext.Elevated) {
                return true;
            }

            if (string.IsNullOrWhiteSpace(ownerAccountId) || securityContext.EffectiveUser == null) {
                return false;
            }

            return string.Equals(securityContext.EffectiveUser.Id, ownerAccountId, StringComparison.Ordinal);
        }

        public static StorageEntryPermissions ParseMode(string mode) {
            if (string.IsNullOrWhiteSpace(mode)) {
                throw new InvalidOperationException("chmod: invalid mode");
            }

            string normalized = mode.Trim();

            if (normalized.Length == 1) {
                StorageAccess access = ParseOctalDigit(normalized[0]);
                return new StorageEntryPermissions {
                    owner = access,
                    group = access,
                    other = access
                };
            }

            if (normalized.Length == 2) {
                return new StorageEntryPermissions {
                    owner = ParseOctalDigit(normalized[0]),
                    group = ParseOctalDigit(normalized[1]),
                    other = ParseOctalDigit(normalized[1])
                };
            }

            if (normalized.Length == 3) {
                return new StorageEntryPermissions {
                    owner = ParseOctalDigit(normalized[0]),
                    group = ParseOctalDigit(normalized[1]),
                    other = ParseOctalDigit(normalized[2])
                };
            }

            throw new InvalidOperationException("chmod: unsupported mode '" + mode + "'");
        }

        public static string ReadTextSliceFromString(string text, int lineCount, bool fromStart) {
            string[] lines = (text ?? string.Empty).Replace("\r\n", "\n").Split('\n');

            if (lineCount == 0) {
                return string.Empty;
            }

            if (fromStart) {
                int count = Math.Min(lineCount, lines.Length);
                return string.Join("\n", lines, 0, count);
            }

            int start = Math.Max(0, lines.Length - lineCount);
            int tailCount = lines.Length - start;
            return string.Join("\n", lines, start, tailCount);
        }

        public static string ReadTextSlice(
            ShellExecutionContext context,
            string pathArgument,
            int lineCount,
            bool fromStart
        ) {
            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string path = context.Shell.ResolvePath(pathArgument);
            FileEntryState file = device.GetFile(path);

            if (file == null) {
                throw new InvalidOperationException((fromStart ? "head" : "tail") + ": no such file: " + path);
            }

            if (!file.CanRead(
                    context.Shell.SecurityContext.EffectiveUser?.Id,
                    context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                    context.Shell.SecurityContext.IsInGroup
                )) {
                throw new InvalidOperationException((fromStart ? "head" : "tail") + ": permission denied: " + path);
            }

            if (file.File is not TextFile textFile) {
                throw new InvalidOperationException(
                    (fromStart ? "head" : "tail") + ": unsupported file type: " + file.GetFileName()
                );
            }

            return ReadTextSliceFromString(textFile.textContent ?? string.Empty, lineCount, fromStart);
        }

        public static string ReadAllText(ShellSession shell, string path) {
            StorageDeviceState device = shell.LocalDeviceState.GetPrimaryStorageDeviceOrThrow();
            FileEntryState file = device.GetFile(shell.ResolvePath(path));

            if (file == null) {
                throw new InvalidOperationException("No such file: " + path);
            }

            if (!file.CanRead(
                    shell.SecurityContext.EffectiveUser?.Id,
                    shell.SecurityContext.IsRoot || shell.SecurityContext.Elevated,
                    shell.SecurityContext.IsInGroup
                )) {
                throw new InvalidOperationException("Permission denied: " + path);
            }

            if (file.File is not TextFile textFile) {
                throw new InvalidOperationException("Unsupported file type: " + file.GetFileName());
            }

            return textFile.textContent ?? string.Empty;
        }

        public static FileEntryState ResolveExistingFile(ShellSession shell, string path) {
            StorageDeviceState device = shell.LocalDeviceState.GetPrimaryStorageDeviceOrThrow();
            return device.GetFile(shell.ResolvePath(path));
        }

        public static DirectoryEntryState ResolveExistingDirectory(ShellSession shell, string path) {
            StorageDeviceState device = shell.LocalDeviceState.GetPrimaryStorageDeviceOrThrow();
            return device.GetDirectory(shell.ResolvePath(path));
        }

        public static string FormatBytes(long byteCount) {
            double value = Math.Max(0L, byteCount);

            if (value >= 1024d * 1024d * 1024d) {
                return (value / (1024d * 1024d * 1024d)).ToString("0.0", CultureInfo.InvariantCulture) + "G";
            }

            if (value >= 1024d * 1024d) {
                return (value / (1024d * 1024d)).ToString("0.0", CultureInfo.InvariantCulture) + "M";
            }

            if (value >= 1024d) {
                return (value / 1024d).ToString("0.0", CultureInfo.InvariantCulture) + "K";
            }

            return value.ToString("0", CultureInfo.InvariantCulture) + "B";
        }

        public static long EstimateDirectorySize(DirectoryEntryState directory) {
            if (directory == null) {
                return 0L;
            }

            long total = 0L;

            for (int i = 0; i < directory.Files.Count; i++) {
                FileEntryState file = directory.Files[i];
                if (file?.File == null) {
                    continue;
                }

                total += file.File.size;
            }

            for (int i = 0; i < directory.Directories.Count; i++) {
                total += EstimateDirectorySize(directory.Directories[i]);
            }

            return total;
        }

        public static string ComputeCksum(string text) {
            if (text == null) {
                text = string.Empty;
            }

            byte[] bytes = Encoding.UTF8.GetBytes(text);
            uint crc = 0xFFFFFFFFu;

            for (int i = 0; i < bytes.Length; i++) {
                crc ^= bytes[i];

                for (int bit = 0; bit < 8; bit++) {
                    bool lsb = (crc & 1u) != 0u;
                    crc >>= 1;
                    if (lsb) {
                        crc ^= 0xEDB88320u;
                    }
                }
            }

            crc ^= 0xFFFFFFFFu;
            return crc.ToString(CultureInfo.InvariantCulture) + " " +
                   bytes.Length.ToString(CultureInfo.InvariantCulture);
        }

        public static string ReadStringsFromText(string text, int minimumLength = 4) {
            if (text == null) {
                return string.Empty;
            }

            StringBuilder result = new StringBuilder();
            StringBuilder current = new StringBuilder();

            for (int i = 0; i < text.Length; i++) {
                char c = text[i];

                if (!char.IsControl(c)) {
                    current.Append(c);
                    continue;
                }

                FlushStringsBuffer(result, current, minimumLength);
            }

            FlushStringsBuffer(result, current, minimumLength);
            return result.ToString();
        }

        public static string QuoteForOutput(string value) {
            value ??= string.Empty;

            if (value.IndexOfAny(new[] { ' ', '\t', '\n', '"' }) < 0) {
                return value;
            }

            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        public static int CompareTextLines(string left, string right, bool ignoreCase = false) {
            return string.Compare(
                left ?? string.Empty,
                right ?? string.Empty,
                ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal
            );
        }

        public static bool RemoveDirectoryRecursive(
            DirectoryEntryState parent,
            string directoryName,
            SecurityContext securityContext
        ) {
            DirectoryEntryState directory = parent.GetDirectory(directoryName);
            if (directory == null) {
                return false;
            }

            for (int i = directory.Files.Count - 1; i >= 0; i--) {
                if (!directory.CanWrite(
                        securityContext.EffectiveUser?.Id,
                        securityContext.IsRoot || securityContext.Elevated,
                        securityContext.IsInGroup
                    )) {
                    return false;
                }

                FileEntryState file = directory.Files[i];
                FileEntryState removed = directory.RemoveFile(file.GetFileName());
                if (removed == null) {
                    return false;
                }
            }

            for (int i = directory.Directories.Count - 1; i >= 0; i--) {
                DirectoryEntryState child = directory.Directories[i];
                if (!RemoveDirectoryRecursive(directory, child.Name, securityContext)) {
                    return false;
                }
            }

            DirectoryEntryState removedDirectory = parent.RemoveDirectory(directoryName);
            return removedDirectory != null;
        }

        public static ShellCommandResult Error(string commandName, string message) {
            return ShellCommandResult.Error(FormatError(commandName, message));
        }

        public static ShellCommandResult Error(string commandName, string message, int exitCode) {
            return ShellCommandResult.Error(FormatError(commandName, message), exitCode);
        }

        public static ShellCommandResult UsageError(string commandName, string usageText) {
            return ShellCommandResult.Error(commandName + ": usage: " + usageText);
        }

        public static string FormatError(string commandName, string message) {
            if (string.IsNullOrWhiteSpace(commandName)) {
                return message ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(message)) {
                return commandName + ": error";
            }

            return commandName + ": " + message;
        }

        public static string Fit(string value, int width) {
            string text = value ?? string.Empty;

            if (text.Length <= width) {
                return text;
            }

            if (width <= 1) {
                return text.Substring(0, width);
            }

            return text.Substring(0, width - 1) + "…";
        }

        public static string PadLeft(string value, int width) {
            return (value ?? string.Empty).PadLeft(width);
        }

        public static string PadRight(string value, int width) {
            return (value ?? string.Empty).PadRight(width);
        }

        public static ShellCommandResult WriteTextFile(
            ShellSession shell,
            string pathArgument,
            string text,
            bool overwrite
        ) {
            if (shell == null) {
                throw new ArgumentNullException(nameof(shell));
            }

            StorageDeviceState device = shell.LocalDeviceState.GetPrimaryStorageDeviceOrThrow();
            string path = shell.ResolvePath(pathArgument);
            string parentPath = ComputerPath.GetDirectoryName(path);
            string fileName = ComputerPath.GetFileName(path);
            DirectoryEntryState parent = device.GetDirectory(parentPath);

            if (parent == null) {
                return Error("write", "cannot write '" + pathArgument + "': No such file or directory");
            }

            if (!parent.CanWrite(
                    shell.SecurityContext.EffectiveUser?.Id,
                    shell.SecurityContext.IsRoot || shell.SecurityContext.Elevated,
                    shell.SecurityContext.IsInGroup
                )) {
                return Error("write", "cannot write '" + pathArgument + "': Permission denied");
            }

            FileEntryState existing = device.GetFile(path);
            if (existing != null) {
                if (!overwrite) {
                    return Error("write", "cannot write '" + pathArgument + "': File exists");
                }

                if (existing.File is not TextFile existingTextFile) {
                    return Error("write", "cannot write '" + pathArgument + "': unsupported file type");
                }

                if (!existing.CanWrite(
                        shell.SecurityContext.EffectiveUser?.Id,
                        shell.SecurityContext.IsRoot || shell.SecurityContext.Elevated,
                        shell.SecurityContext.IsInGroup
                    )) {
                    return Error("write", "cannot write '" + pathArgument + "': Permission denied");
                }

                existingTextFile.textContent = text ?? string.Empty;
                existingTextFile.size = Encoding.UTF8.GetByteCount(existingTextFile.textContent);
                return ShellCommandResult.Ok();
            }

            TextFile newFile = ScriptableObject.CreateInstance<TextFile>();
            newFile.name = fileName;
            newFile.textContent = text ?? string.Empty;
            newFile.size = Encoding.UTF8.GetByteCount(newFile.textContent);
            newFile.hideFlags = HideFlags.HideAndDontSave;

            string ownerAccountId = shell.SecurityContext?.EffectiveUser?.Id ?? string.Empty;

            FileEntryState created = device.CreateFile(
                parentPath,
                newFile,
                fileName,
                ownerAccountId,
                StorageEntryPermissions.DefaultFile()
            );

            if (created == null) {
                return Error("write", "cannot write '" + pathArgument + "'");
            }

            return ShellCommandResult.Ok();
        }

        public static UserAccountState GetAuthenticatedUser(ProgramRuntimeContext runtimeContext) {
            if (runtimeContext == null) {
                throw new ArgumentNullException(nameof(runtimeContext));
            }

            if (runtimeContext.SecurityContext == null || runtimeContext.SecurityContext.AuthenticatedUser == null) {
                throw new InvalidOperationException("Program runtime context has no authenticated user.");
            }

            return runtimeContext.SecurityContext.AuthenticatedUser;
        }

        public static UserAccountState GetEffectiveUser(ProgramRuntimeContext runtimeContext) {
            if (runtimeContext == null) {
                throw new ArgumentNullException(nameof(runtimeContext));
            }

            if (runtimeContext.SecurityContext == null || runtimeContext.SecurityContext.EffectiveUser == null) {
                throw new InvalidOperationException("Program runtime context has no effective user.");
            }

            return runtimeContext.SecurityContext.EffectiveUser;
        }

        public static UserAccountState GetRootAccount(ProgramRuntimeContext runtimeContext) {
            if (runtimeContext == null) {
                throw new ArgumentNullException(nameof(runtimeContext));
            }

            if (!runtimeContext.SourceComputerDevice.Security.TryGetAccount("root", out UserAccountState rootAccount)) {
                throw new InvalidOperationException(
                    "Program runtime context local computer device has no root account."
                );
            }

            return rootAccount;
        }

        public static string GetUserHomePath(UserAccountState account) {
            return StorageDeviceState.GetUserHomePath(account);
        }

        public static string GetUserDownloadsPath(UserAccountState account) {
            return StorageDeviceState.GetUserDownloadsPath(account);
        }

        public static void EnsureStandardUserDirectories(
            ProgramRuntimeContext runtimeContext,
            StorageDeviceState storageDevice,
            UserAccountState account
        ) {
            if (runtimeContext == null) {
                throw new ArgumentNullException(nameof(runtimeContext));
            }

            if (storageDevice == null) {
                throw new ArgumentNullException(nameof(storageDevice));
            }

            if (account == null) {
                throw new ArgumentNullException(nameof(account));
            }

            storageDevice.AddValidAccountId(account.Id);

            if (!account.IsRoot && !string.IsNullOrWhiteSpace(account.UserName)) {
                storageDevice.EnsureDefaultHomeLayout(account.Id, account.UserName);
            }
        }

        private static StorageAccess ParseOctalDigit(char digit) {
            return digit switch {
                '0' => StorageAccess.None,
                '1' => StorageAccess.Execute,
                '2' => StorageAccess.Write,
                '3' => StorageAccess.Write | StorageAccess.Execute,
                '4' => StorageAccess.Read,
                '5' => StorageAccess.Read | StorageAccess.Execute,
                '6' => StorageAccess.Read | StorageAccess.Write,
                '7' => StorageAccess.Read | StorageAccess.Write | StorageAccess.Execute,
                _ => throw new InvalidOperationException("chmod: invalid mode digit '" + digit + "'")
            };
        }

        private static void FlushStringsBuffer(StringBuilder result, StringBuilder current, int minimumLength) {
            if (current.Length < minimumLength) {
                current.Clear();
                return;
            }

            if (result.Length > 0) {
                result.Append('\n');
            }

            result.Append(current);
            current.Clear();
        }
    }
}
