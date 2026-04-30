using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed partial class StorageDeviceState {
        private const int MaxSymbolicLinkDepth = 16;

        [SerializeField] private string id;
        [SerializeField] private string label;
        [SerializeField] private StorageDeviceKind kind;
        [SerializeField] private bool removable;
        [SerializeField] private int capacity;
        [SerializeField] private DirectoryEntryState rootDirectory = new("/");
        [SerializeField] private List<string> validAccountIds = new();

        public StorageDeviceState(
            string id,
            string label,
            StorageDeviceKind kind,
            bool removable,
            int capacity
        ) {
            if (string.IsNullOrWhiteSpace(id)) {
                throw new ArgumentException("Storage device ID cannot be null or empty.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(label)) {
                throw new ArgumentException("Storage device label cannot be null or empty.", nameof(label));
            }

            if (capacity < 0) {
                throw new ArgumentOutOfRangeException(nameof(capacity), "Storage device capacity cannot be negative.");
            }

            this.id = id;
            this.label = label;
            this.kind = kind;
            this.removable = removable;
            this.capacity = capacity;
        }

        public string Id => id;
        public string Label => label;
        public StorageDeviceKind Kind => kind;
        public bool Removable => removable;
        public int Capacity => capacity;
        public DirectoryEntryState RootDirectory => rootDirectory;
        public IReadOnlyList<string> ValidAccountIds => validAccountIds;

        public static StorageDeviceState CreateFromAsset(
            StorageDevice asset,
            string computerDeviceId,
            Func<UserAccount, string> resolveAccountId
        ) {
            if (asset == null) {
                throw new ArgumentNullException(nameof(asset), "Storage device asset cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(computerDeviceId)) {
                throw new ArgumentException("Computer device ID cannot be null or empty.", nameof(computerDeviceId));
            }

            if (resolveAccountId == null) {
                throw new ArgumentNullException(nameof(resolveAccountId));
            }

            StorageDeviceState state = new StorageDeviceState(
                asset.name,
                string.IsNullOrWhiteSpace(asset.label) ? asset.name : asset.label,
                asset.kind,
                asset.removable,
                asset.capacity
            );

            for (int i = 0; i < asset.directories.Count; i++) {
                DirectoryEntry directory = asset.directories[i];
                if (directory == null) {
                    continue;
                }

                state.AddDirectoryFromEntry(directory, resolveAccountId);
            }

            for (int i = 0; i < asset.files.Count; i++) {
                FileEntry file = asset.files[i];
                if (file == null || file.file == null) {
                    continue;
                }

                state.AddFileFromEntry(file, resolveAccountId);
            }

            return state;
        }

        public void AddValidAccountId(string accountId) {
            if (string.IsNullOrWhiteSpace(accountId)) {
                return;
            }

            string normalized = NormalizeAccountId(accountId);

            for (int i = 0; i < validAccountIds.Count; i++) {
                if (string.Equals(validAccountIds[i], normalized, StringComparison.Ordinal)) {
                    return;
                }
            }

            validAccountIds.Add(normalized);
        }

        public bool HasValidAccountId(string accountId) {
            if (string.IsNullOrWhiteSpace(accountId)) {
                return false;
            }

            string normalized = NormalizeAccountId(accountId);

            for (int i = 0; i < validAccountIds.Count; i++) {
                if (string.Equals(validAccountIds[i], normalized, StringComparison.Ordinal)) {
                    return true;
                }
            }

            return false;
        }

        public DirectoryEntryState GetDirectory(string path) {
            return ResolveDirectory(path);
        }

        public FileEntryState GetFile(string path) {
            string normalized = ComputerPath.Normalize(path);
            string parentPath = ComputerPath.GetDirectoryName(normalized);
            string fileName = ComputerPath.GetFileName(normalized);

            DirectoryEntryState parent = ResolveDirectory(parentPath);
            if (parent == null) {
                Debug.LogWarning("GetFile failed because parent directory '" + parentPath + "' does not exist on '" + label + "'.");
                return null;
            }

            return parent.GetFile(fileName);
        }

        public DirectoryEntryState ResolveDirectory(string path) {
            return ResolveDirectory(path, 0);
        }

        public FileEntryState ResolveFile(string path) {
            return ResolveFile(path, 0);
        }

        public bool TryGetSymbolicLink(string path, out FileEntryState linkEntry, out SymbolicLinkFile linkFile) {
            linkEntry = null;
            linkFile = null;

            FileEntryState fileEntry = GetFile(path);
            if (fileEntry == null) {
                return false;
            }

            if (fileEntry.File is not SymbolicLinkFile symbolicLinkFile) {
                return false;
            }

            linkEntry = fileEntry;
            linkFile = symbolicLinkFile;
            return true;
        }

        public bool Exists(string path) {
            return GetDirectory(path) != null || GetFile(path) != null;
        }

        public bool CanReadDirectory(
            string path,
            string actingAccountId,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            DirectoryEntryState directory = ResolveDirectory(path);
            return directory != null && directory.CanRead(actingAccountId, actingAsRoot, isInGroup);
        }

        public bool CanWriteDirectory(
            string path,
            string actingAccountId,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            DirectoryEntryState directory = ResolveDirectory(path);
            return directory != null && directory.CanWrite(actingAccountId, actingAsRoot, isInGroup);
        }

        public bool CanEnterDirectory(
            string path,
            string actingAccountId,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            DirectoryEntryState directory = ResolveDirectory(path);
            return directory != null && directory.CanEnter(actingAccountId, actingAsRoot, isInGroup);
        }

        public bool CanReadFile(
            string path,
            string actingAccountId,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            FileEntryState file = ResolveFile(path);
            return file != null && file.CanRead(actingAccountId, actingAsRoot, isInGroup);
        }

        public bool CanWriteFile(
            string path,
            string actingAccountId,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            FileEntryState file = GetFile(path);
            return file != null && file.CanWrite(actingAccountId, actingAsRoot, isInGroup);
        }

        public bool CanExecuteFile(
            string path,
            string actingAccountId,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            FileEntryState file = ResolveFile(path);
            return file != null && file.CanExecute(actingAccountId, actingAsRoot, isInGroup);
        }

        public bool CanDeleteFile(
            string path,
            string actingAccountId,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            string parentPath = ComputerPath.GetDirectoryName(ComputerPath.Normalize(path));
            DirectoryEntryState parent = ResolveDirectory(parentPath);
            return parent != null && parent.CanWrite(actingAccountId, actingAsRoot, isInGroup);
        }

        public DirectoryEntryState CreateDirectory(
            string parentPath,
            string name,
            string ownerAccountId = null,
            StorageEntryPermissions permissions = null,
            bool encrypted = false,
            string encryptionKey = null
        ) {
            DirectoryEntryState parent = ResolveDirectory(parentPath);
            if (parent == null) {
                Debug.LogWarning("CreateDirectory failed because parent '" + parentPath + "' does not exist on '" + label + "'.");
                return null;
            }

            AddValidAccountId(ownerAccountId);

            return parent.AddDirectory(new DirectoryEntryState(
                name,
                ownerAccountId,
                permissions ?? StorageEntryPermissions.DefaultDirectory(),
                encrypted,
                encryptionKey
            ));
        }

        public FileEntryState CreateFile(
            string parentPath,
            File file,
            string name = null,
            string ownerAccountId = null,
            StorageEntryPermissions permissions = null,
            bool encrypted = false,
            string encryptionKey = null
        ) {
            DirectoryEntryState parent = ResolveDirectory(parentPath);
            if (parent == null) {
                Debug.LogWarning("CreateFile failed because parent '" + parentPath + "' does not exist on '" + label + "'.");
                return null;
            }

            AddValidAccountId(ownerAccountId);

            return parent.AddFile(new FileEntryState(
                file,
                name,
                ownerAccountId,
                permissions ?? StorageEntryPermissions.DefaultFile(),
                encrypted,
                encryptionKey
            ));
        }

        public FileEntryState CreateSymbolicLink(
            string parentPath,
            string name,
            string targetPath,
            bool directory,
            string ownerAccountId = null,
            StorageEntryPermissions permissions = null
        ) {
            if (string.IsNullOrWhiteSpace(targetPath)) {
                Debug.LogWarning("CreateSymbolicLink failed because the target path was null or empty.");
                return null;
            }

            SymbolicLinkFile symbolicLinkFile = ScriptableObject.CreateInstance<SymbolicLinkFile>();
            symbolicLinkFile.name = string.IsNullOrWhiteSpace(name) ? "link" : name.Trim();
            symbolicLinkFile.targetPath = ComputerPath.Normalize(targetPath);
            symbolicLinkFile.directory = directory;
            symbolicLinkFile.size = symbolicLinkFile.targetPath.Length;
            symbolicLinkFile.hideFlags = HideFlags.HideAndDontSave;

            return CreateFile(
                parentPath,
                symbolicLinkFile,
                symbolicLinkFile.name,
                ownerAccountId,
                permissions ?? StorageEntryPermissions.DefaultFile()
            );
        }

        public FileEntryState DeleteFile(
            string path,
            string actingAccountId = null,
            bool actingAsRoot = false
        ) {
            string normalized = ComputerPath.Normalize(path);
            string parentPath = ComputerPath.GetDirectoryName(normalized);
            string fileName = ComputerPath.GetFileName(normalized);

            DirectoryEntryState parent = ResolveDirectory(parentPath);
            if (parent == null) {
                Debug.LogWarning("DeleteFile failed because parent '" + parentPath + "' does not exist on '" + label + "'.");
                return null;
            }

            if (!parent.CanWrite(actingAccountId, actingAsRoot)) {
                Debug.LogWarning("DeleteFile denied due to permissions on '" + normalized + "'.");
                return null;
            }

            return parent.RemoveFile(fileName);
        }

        public DirectoryEntryState DeleteDirectory(
            string path,
            string actingAccountId = null,
            bool actingAsRoot = false
        ) {
            string normalized = ComputerPath.Normalize(path);
            string parentPath = ComputerPath.GetDirectoryName(normalized);
            string directoryName = ComputerPath.GetFileName(normalized);

            DirectoryEntryState parent = ResolveDirectory(parentPath);
            if (parent == null) {
                Debug.LogWarning("DeleteDirectory failed because parent '" + parentPath + "' does not exist on '" + label + "'.");
                return null;
            }

            if (!parent.CanWrite(actingAccountId, actingAsRoot)) {
                Debug.LogWarning("DeleteDirectory denied due to permissions on '" + normalized + "'.");
                return null;
            }

            DirectoryEntryState directory = parent.GetDirectory(directoryName);
            if (directory == null) {
                Debug.LogWarning("DeleteDirectory failed because directory '" + normalized + "' does not exist on '" + label + "'.");
                return null;
            }

            DeleteDirectoryContents(directory);
            return parent.RemoveDirectory(directoryName);
        }

        public static void DeleteDirectoryContents(DirectoryEntryState directory) {
            for (int i = directory.Directories.Count - 1; i >= 0; i--) {
                DirectoryEntryState childDirectory = directory.Directories[i];
                DeleteDirectoryContents(childDirectory);
                directory.RemoveDirectory(childDirectory.Name);
            }

            for (int i = directory.Files.Count - 1; i >= 0; i--) {
                FileEntryState childFile = directory.Files[i];
                directory.RemoveFile(childFile.Name);
            }
        }

        private FileEntryState ResolveFile(string path, int depth) {
            if (depth > MaxSymbolicLinkDepth) {
                Debug.LogWarning("ResolveFile failed because symbolic link resolution exceeded the maximum depth on '" + label + "'.");
                return null;
            }

            FileEntryState fileEntry = GetFile(path);
            if (fileEntry == null) {
                return null;
            }

            if (fileEntry.File is not SymbolicLinkFile symbolicLinkFile) {
                return fileEntry;
            }

            string targetPath = ResolveLinkTargetPath(path, symbolicLinkFile.targetPath);
            if (symbolicLinkFile.directory) {
                Debug.LogWarning("ResolveFile failed because symbolic link '" + path + "' points to a directory.");
                return null;
            }

            return ResolveFile(targetPath, depth + 1);
        }

        private DirectoryEntryState ResolveDirectory(string path, int depth) {
            if (depth > MaxSymbolicLinkDepth) {
                Debug.LogWarning("ResolveDirectory failed because symbolic link resolution exceeded the maximum depth on '" + label + "'.");
                return null;
            }

            string normalized = ComputerPath.Normalize(path);

            if (normalized == "/") {
                return rootDirectory;
            }

            string[] parts = normalized.Trim('/').Split('/');
            DirectoryEntryState current = rootDirectory;
            string currentPath = "/";

            for (int i = 0; i < parts.Length; i++) {
                string part = parts[i];
                DirectoryEntryState nextDirectory = current.GetDirectory(part);

                if (nextDirectory != null) {
                    current = nextDirectory;
                    currentPath = ComputerPath.Combine(currentPath, part);
                    continue;
                }

                FileEntryState possibleLink = current.GetFile(part);
                if (possibleLink == null || possibleLink.File is not SymbolicLinkFile symbolicLinkFile) {
                    // Debug.LogWarning("ResolveDirectory failed at '" + part + "' while resolving '" + path + "' on '" + label + "'.");
                    return null;
                }

                if (!symbolicLinkFile.directory) {
                    Debug.LogWarning("ResolveDirectory failed because symbolic link '" + part + "' does not point to a directory on '" + label + "'.");
                    return null;
                }

                string linkPath = ComputerPath.Combine(currentPath, part);
                string targetPath = ResolveLinkTargetPath(linkPath, symbolicLinkFile.targetPath);

                string remainingPath = "/";
                for (int remainingIndex = i + 1; remainingIndex < parts.Length; remainingIndex++) {
                    remainingPath = ComputerPath.Combine(remainingPath, parts[remainingIndex]);
                }

                string combinedTargetPath = remainingPath == "/"
                    ? targetPath
                    : ComputerPath.Combine(targetPath, remainingPath);

                return ResolveDirectory(combinedTargetPath, depth + 1);
            }

            return current;
        }

        private void AddDirectoryFromEntry(DirectoryEntry entry, Func<UserAccount, string> resolveAccountId) {
            string normalizedPath = NormalizeDirectoryEntryPath(entry.path);
            string ownerAccountId = resolveAccountId != null ? resolveAccountId(entry.owner) : string.Empty;
            AddValidAccountId(ownerAccountId);

            if (normalizedPath == "/") {
                return;
            }

            CreateDirectoryRecursive(
                normalizedPath,
                ownerAccountId,
                entry.entryPermissions ?? StorageEntryPermissions.DefaultDirectory(),
                entry.encrypted,
                entry.encryptionKey
            );
        }

        private void AddFileFromEntry(FileEntry entry, Func<UserAccount, string> resolveAccountId) {
            string normalizedPath = NormalizeFileEntryPath(entry.path, entry.file);
            string parentPath = ComputerPath.GetDirectoryName(normalizedPath);
            string fileName = ResolveFileName(normalizedPath, entry.file);
            string ownerAccountId = resolveAccountId != null ? resolveAccountId(entry.owner) : string.Empty;

            CreateDirectoryRecursive(parentPath);
            AddValidAccountId(ownerAccountId);

            DirectoryEntryState parent = ResolveDirectory(parentPath);
            if (parent == null) {
                throw new InvalidOperationException("Failed to resolve parent directory '" + parentPath + "' for file '" + normalizedPath + "'.");
            }

            parent.AddFile(new FileEntryState(
                entry.file,
                fileName,
                ownerAccountId,
                entry.entryPermissions ?? StorageEntryPermissions.DefaultFile(),
                entry.encrypted,
                entry.encryptionKey
            ));
        }

        private void CreateDirectoryRecursive(
            string path,
            string ownerAccountId = null,
            StorageEntryPermissions permissions = null,
            bool encrypted = false,
            string encryptionKey = null
        ) {
            string normalized = ComputerPath.Normalize(path);
            if (normalized == "/") {
                return;
            }

            string[] parts = normalized.Trim('/').Split('/');
            string currentPath = "/";

            for (int i = 0; i < parts.Length; i++) {
                string part = parts[i];
                DirectoryEntryState current = ResolveDirectory(currentPath);
                if (current == null) {
                    throw new InvalidOperationException("Missing directory '" + currentPath + "' while creating recursive path '" + normalized + "'.");
                }

                DirectoryEntryState next = current.GetDirectory(part);
                string nextPath = ComputerPath.Combine(currentPath, part);

                if (next == null) {
                    bool isLeaf = i == parts.Length - 1;

                    next = current.AddDirectory(new DirectoryEntryState(
                        part,
                        isLeaf ? NormalizeAccountId(ownerAccountId) : string.Empty,
                        isLeaf ? permissions ?? StorageEntryPermissions.DefaultDirectory() : StorageEntryPermissions.DefaultDirectory(),
                        isLeaf && encrypted,
                        isLeaf ? encryptionKey : null
                    ));
                }

                currentPath = nextPath;
            }
        }

        private static string ResolveLinkTargetPath(string linkPath, string targetPath) {
            if (string.IsNullOrWhiteSpace(targetPath)) {
                return "/";
            }

            if (targetPath.StartsWith("/")) {
                return ComputerPath.Normalize(targetPath);
            }

            string parentPath = ComputerPath.GetDirectoryName(ComputerPath.Normalize(linkPath));
            return ComputerPath.Normalize(ComputerPath.Combine(parentPath, targetPath));
        }

        private static string NormalizeDirectoryEntryPath(string path) {
            if (string.IsNullOrWhiteSpace(path)) {
                return "/";
            }

            return ComputerPath.Normalize(path);
        }

        private static string NormalizeFileEntryPath(string path, File file) {
            if (!string.IsNullOrWhiteSpace(path)) {
                return ComputerPath.Normalize(path);
            }

            if (file == null) {
                throw new InvalidOperationException("Cannot normalize a file entry path when the file asset is missing.");
            }

            return ComputerPath.Normalize("/" + file.name);
        }

        private static string ResolveFileName(string normalizedPath, File file) {
            string fileNameFromPath = ComputerPath.GetFileName(normalizedPath);
            if (!string.IsNullOrWhiteSpace(fileNameFromPath)) {
                return fileNameFromPath;
            }

            if (file != null) {
                return file.name;
            }

            throw new InvalidOperationException("Could not resolve a file name for a storage file entry.");
        }

        private static string NormalizeAccountId(string accountId) {
            return string.IsNullOrWhiteSpace(accountId) ? string.Empty : accountId.Trim();
        }
    }
}
