using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    public sealed partial class StorageDeviceState {
        [Serializable]
        private sealed class FileAssociationConfigData {
            [Tooltip("Explicit content-type to executable mappings.")]
            public List<FileAssociationEntryData> entries = new();
        }

        [Serializable]
        private sealed class FileAssociationEntryData {
            [Tooltip("Detected content type string.")]
            public string contentType = string.Empty;

            [Tooltip("Executable file name in /bin used to open this content type.")]
            public string handlerExecutable = string.Empty;
        }

        public const string DirectoryContentType = "inode/directory";
        public const string SymbolicLinkContentType = "inode/symlink";
        public const string ExecutableContentType = "program/x-utconmaz-executable";
        public const string TextContentType = "text/plain";
        public const string JsonContentType = "program/json";
        public const string HtmlContentType = "text/html";
        public const string ImageContentType = "image/x-utconmaz-image";
        public const string ShortcutContentType = "program/x-utconmaz-shortcut";
        public const string SoundContentType = "audio/x-utconmaz-sound";
        public const string UnknownBinaryContentType = "program/octet-stream";

        private const string SystemAssociationPath = "/etc/file-associations.json";
        private const string UserAssociationRelativePath = ".config/file-associations.json";

        public static string DetectContentType(FileEntryState file) {
            if (file == null || file.File == null) {
                return UnknownBinaryContentType;
            }

            if (file.File is SymbolicLinkFile) {
                return SymbolicLinkContentType;
            }

            if (file.File is ExecutableFile) {
                return ExecutableContentType;
            }
            
            if (file.File is ShortcutFile) {
                return ShortcutContentType;
            }

            if (file.File is SoundFile) {
                return SoundContentType;
            }

            if (file.File is ImageFile) {
                return ImageContentType;
            }

            if (file.File is TextFile) {
                string extension = GetNormalizedExtension(file.GetFileName());

                if (string.Equals(extension, ".json", StringComparison.Ordinal)) {
                    return JsonContentType;
                }

                if (string.Equals(extension, ".htm", StringComparison.Ordinal) ||
                    string.Equals(extension, ".html", StringComparison.Ordinal)) {
                    return HtmlContentType;
                }

                return TextContentType;
            }

            string fallbackExtension = GetNormalizedExtension(file.GetFileName());
            if (string.Equals(fallbackExtension, ".json", StringComparison.Ordinal)) {
                return JsonContentType;
            }

            if (string.Equals(fallbackExtension, ".htm", StringComparison.Ordinal) ||
                string.Equals(fallbackExtension, ".html", StringComparison.Ordinal)) {
                return HtmlContentType;
            }

            if (string.Equals(fallbackExtension, ".txt", StringComparison.Ordinal) ||
                string.Equals(fallbackExtension, ".log", StringComparison.Ordinal) ||
                string.Equals(fallbackExtension, ".cfg", StringComparison.Ordinal) ||
                string.Equals(fallbackExtension, ".ini", StringComparison.Ordinal) ||
                string.Equals(fallbackExtension, ".snl", StringComparison.Ordinal)) {
                return TextContentType;
            }

            return UnknownBinaryContentType;
        }

        public string ResolveHandlerExecutableName(UserAccountState userAccount, string contentType) {
            string userOverride = ResolveConfiguredHandler(GetUserAssociationPath(userAccount), contentType);
            if (!string.IsNullOrWhiteSpace(userOverride)) {
                return userOverride;
            }

            string systemOverride = ResolveConfiguredHandler(SystemAssociationPath, contentType);
            if (!string.IsNullOrWhiteSpace(systemOverride)) {
                return systemOverride;
            }

            return ResolveDefaultHandler(contentType);
        }

        public string FindAbsolutePathForFile(FileEntryState targetFile) {
            if (targetFile == null) {
                throw new ArgumentNullException(nameof(targetFile));
            }

            return FindFilePathRecursive(rootDirectory, "/", targetFile) ?? string.Empty;
        }

        private string ResolveConfiguredHandler(string path, string contentType) {
            if (string.IsNullOrWhiteSpace(path)) {
                return string.Empty;
            }

            FileEntryState configEntry = GetFile(path);
            if (configEntry == null || configEntry.File is not TextFile textFile || string.IsNullOrWhiteSpace(textFile.textContent)) {
                return string.Empty;
            }

            try {
                FileAssociationConfigData config = JsonUtility.FromJson<FileAssociationConfigData>(textFile.textContent);
                if (config == null || config.entries == null) {
                    return string.Empty;
                }

                for (int i = 0; i < config.entries.Count; i++) {
                    FileAssociationEntryData entry = config.entries[i];
                    if (entry == null) {
                        continue;
                    }

                    if (!string.Equals(entry.contentType, contentType, StringComparison.OrdinalIgnoreCase)) {
                        continue;
                    }

                    return string.IsNullOrWhiteSpace(entry.handlerExecutable)
                        ? string.Empty
                        : entry.handlerExecutable.Trim();
                }
            } catch (Exception exception) {
                Debug.LogWarning(
                    "StorageDeviceState: Failed to parse file association config '" +
                    path +
                    "'. " +
                    exception.Message
                );
            }

            return string.Empty;
        }

        private static string ResolveDefaultHandler(string contentType) {
            switch (contentType) {
                case TextContentType:
                case JsonContentType:
                case HtmlContentType:
                    return "textedit";
                default:
                    return string.Empty;
            }
        }

        private static string GetUserAssociationPath(UserAccountState userAccount) {
            if (userAccount == null) {
                return string.Empty;
            }

            return ComputerPath.Combine(GetUserHomePath(userAccount), UserAssociationRelativePath);
        }

        private static string FindFilePathRecursive(DirectoryEntryState directory, string currentPath, FileEntryState targetFile) {
            if (directory == null || targetFile == null) {
                return null;
            }

            for (int i = 0; i < directory.Files.Count; i++) {
                FileEntryState child = directory.Files[i];
                if (!ReferenceEquals(child, targetFile)) {
                    continue;
                }

                return currentPath == "/"
                    ? "/" + child.GetFileName()
                    : currentPath + "/" + child.GetFileName();
            }

            for (int i = 0; i < directory.Directories.Count; i++) {
                DirectoryEntryState childDirectory = directory.Directories[i];
                string childPath = currentPath == "/"
                    ? "/" + childDirectory.Name
                    : currentPath + "/" + childDirectory.Name;

                string result = FindFilePathRecursive(childDirectory, childPath, targetFile);
                if (!string.IsNullOrWhiteSpace(result)) {
                    return result;
                }
            }

            return null;
        }

        private static string GetNormalizedExtension(string fileName) {
            if (string.IsNullOrWhiteSpace(fileName)) {
                return string.Empty;
            }

            int dotIndex = fileName.LastIndexOf('.');
            if (dotIndex < 0 || dotIndex >= fileName.Length - 1) {
                return string.Empty;
            }

            return fileName.Substring(dotIndex).ToLowerInvariant();
        }
    }
}
