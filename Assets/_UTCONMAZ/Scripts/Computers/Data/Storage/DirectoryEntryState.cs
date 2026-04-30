using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    public sealed class DirectoryEntryState {
        private string name = "folder";
        private string ownerAccountId;
        private StorageEntryPermissions entryPermissions = StorageEntryPermissions.DefaultDirectory();
        private bool encrypted;
        private string encryptionKey;
        private List<DirectoryEntryState> directories = new();
        private List<FileEntryState> files = new();

        public DirectoryEntryState(
            string name,
            string ownerAccountId,
            StorageEntryPermissions entryPermissions,
            bool encrypted = false,
            string encryptionKey = null
        ) {
            this.name = string.IsNullOrWhiteSpace(name) ? "folder" : name.Trim();
            this.ownerAccountId = NormalizeAccountId(ownerAccountId);
            this.entryPermissions = entryPermissions ?? StorageEntryPermissions.DefaultDirectory();
            this.encrypted = encrypted;
            this.encryptionKey = encryptionKey;
        }

        public DirectoryEntryState(
            string name,
            string ownerAccountId,
            bool encrypted = false,
            string encryptionKey = null
        ) : this(name, ownerAccountId, StorageEntryPermissions.DefaultDirectory(), encrypted, encryptionKey) {
        }

        public DirectoryEntryState(
            string name,
            bool encrypted = false,
            string encryptionKey = null
        ) : this(name, string.Empty, StorageEntryPermissions.DefaultDirectory(), encrypted, encryptionKey) {
        }

        public string Name {
            get => name;
            set {
                if (string.IsNullOrWhiteSpace(value)) {
                    Debug.LogWarning("DirectoryEntryState.Name could not be set because the provided name was null or empty.");
                    return;
                }

                name = value.Trim();
            }
        }

        public string OwnerAccountId {
            get => ownerAccountId ?? string.Empty;
            set => ownerAccountId = NormalizeAccountId(value);
        }

        public StorageEntryPermissions EntryPermissions {
            get => entryPermissions;
            set => entryPermissions = value ?? StorageEntryPermissions.DefaultDirectory();
        }

        public bool Encrypted {
            get => encrypted;
            set => encrypted = value;
        }

        public string EncryptionKey {
            get => encryptionKey;
            set => encryptionKey = value;
        }

        public IReadOnlyList<DirectoryEntryState> Directories => directories;
        public IReadOnlyList<FileEntryState> Files => files;

        public DirectoryEntryState GetDirectory(string directoryName) {
            if (string.IsNullOrWhiteSpace(directoryName)) {
                Debug.LogWarning("GetDirectory failed because the requested directory name was null or empty.");
                return null;
            }

            for (int i = 0; i < directories.Count; i++) {
                if (string.Equals(directories[i].name, directoryName, StringComparison.Ordinal)) {
                    return directories[i];
                }
            }

            return null;
        }

        public FileEntryState GetFile(string fileName) {
            if (string.IsNullOrWhiteSpace(fileName)) {
                Debug.LogWarning("GetFile failed because the requested file name was null or empty.");
                return null;
            }

            for (int i = 0; i < files.Count; i++) {
                if (string.Equals(files[i].GetFileName(), fileName, StringComparison.Ordinal)) {
                    return files[i];
                }
            }

            return null;
        }

        public bool ContainsDirectory(string directoryName) {
            return GetDirectory(directoryName) != null;
        }

        public bool ContainsFile(string fileName) {
            return GetFile(fileName) != null;
        }

        public DirectoryEntryState AddDirectory(DirectoryEntryState directory) {
            if (directory == null) {
                Debug.LogWarning("AddDirectory failed because the provided directory was null.");
                return null;
            }

            if (ContainsDirectory(directory.name)) {
                Debug.LogWarning("AddDirectory failed because directory '" + directory.name + "' already exists in '" + name + "'.");
                return null;
            }

            directories.Add(directory);
            return directory;
        }

        public FileEntryState AddFile(FileEntryState file) {
            if (file == null) {
                Debug.LogWarning("AddFile failed because the provided file was null.");
                return null;
            }

            if (ContainsFile(file.GetFileName())) {
                Debug.LogWarning("AddFile failed because file '" + file.GetFileName() + "' already exists in '" + name + "'.");
                return null;
            }

            files.Add(file);
            return file;
        }

        public DirectoryEntryState RemoveDirectory(string directoryName) {
            DirectoryEntryState directory = GetDirectory(directoryName);
            if (directory == null) {
                Debug.LogWarning("RemoveDirectory failed because directory '" + directoryName + "' does not exist in '" + name + "'.");
                return null;
            }

            directories.Remove(directory);
            return directory;
        }

        public FileEntryState RemoveFile(string fileName) {
            FileEntryState file = GetFile(fileName);
            if (file == null) {
                Debug.LogWarning("RemoveFile failed because file '" + fileName + "' does not exist in '" + name + "'.");
                return null;
            }

            files.Remove(file);
            return file;
        }

        public DirectoryEntryState RenameDirectory(string oldName, string newName) {
            if (string.IsNullOrWhiteSpace(newName)) {
                Debug.LogWarning("RenameDirectory failed because the new directory name was null or empty.");
                return null;
            }

            DirectoryEntryState directory = GetDirectory(oldName);
            if (directory == null) {
                Debug.LogWarning("RenameDirectory failed because directory '" + oldName + "' does not exist in '" + name + "'.");
                return null;
            }

            if (!string.Equals(oldName, newName, StringComparison.Ordinal) && ContainsDirectory(newName)) {
                Debug.LogWarning("RenameDirectory failed because directory '" + newName + "' already exists in '" + name + "'.");
                return null;
            }

            directory.name = newName.Trim();
            return directory;
        }

        public FileEntryState RenameFile(string oldName, string newName) {
            if (string.IsNullOrWhiteSpace(newName)) {
                Debug.LogWarning("RenameFile failed because the new file name was null or empty.");
                return null;
            }

            FileEntryState file = GetFile(oldName);
            if (file == null) {
                Debug.LogWarning("RenameFile failed because file '" + oldName + "' does not exist in '" + name + "'.");
                return null;
            }

            if (!string.Equals(oldName, newName, StringComparison.Ordinal) && ContainsFile(newName)) {
                Debug.LogWarning("RenameFile failed because file '" + newName + "' already exists in '" + name + "'.");
                return null;
            }

            file.SetFileName(newName);
            return file;
        }

        public bool HasAccess(
            string actingAccountId,
            StorageAccess requiredAccess,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            StorageEntryPermissions permissions = entryPermissions ?? StorageEntryPermissions.DefaultDirectory();
            return permissions.HasAccessForAccount(
                actingAccountId,
                ownerAccountId,
                requiredAccess,
                actingAsRoot,
                isInGroup
            );
        }

        public bool CanRead(
            string actingAccountId,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            return HasAccess(actingAccountId, StorageAccess.Read, actingAsRoot, isInGroup);
        }

        public bool CanWrite(
            string actingAccountId,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            return HasAccess(actingAccountId, StorageAccess.Write, actingAsRoot, isInGroup);
        }

        public bool CanExecute(
            string actingAccountId,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            return HasAccess(actingAccountId, StorageAccess.Execute, actingAsRoot, isInGroup);
        }

        public bool CanEnter(
            string actingAccountId,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            return CanRead(actingAccountId, actingAsRoot, isInGroup) &&
                   CanExecute(actingAccountId, actingAsRoot, isInGroup);
        }

        private static string NormalizeAccountId(string accountId) {
            return string.IsNullOrWhiteSpace(accountId) ? string.Empty : accountId.Trim();
        }
    }
}
