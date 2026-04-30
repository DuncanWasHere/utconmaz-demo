using System;
using UnityEngine;

namespace Utconmaz.Computers {
    public sealed class FileEntryState {
        private File file;
        private string name;
        private string ownerAccountId;
        private StorageEntryPermissions entryPermissions = StorageEntryPermissions.DefaultFile();
        private bool encrypted;
        private string encryptionKey;

        public FileEntryState(
            File file,
            string name = null,
            string ownerAccountId = null,
            StorageEntryPermissions entryPermissions = null,
            bool encrypted = false,
            string encryptionKey = null
        ) {
            if (file == null) {
                throw new ArgumentNullException(nameof(file), "File asset cannot be null.");
            }

            this.file = file;
            this.name = string.IsNullOrWhiteSpace(name) ? file.name : name.Trim();
            this.ownerAccountId = NormalizeAccountId(ownerAccountId);
            this.entryPermissions = entryPermissions ?? StorageEntryPermissions.DefaultFile();
            this.encrypted = encrypted;
            this.encryptionKey = encryptionKey;
        }

        public File File {
            get => file;
            set {
                if (value == null) {
                    Debug.LogWarning("FileEntryState.File could not be set because the provided file asset was null.");
                    return;
                }

                file = value;

                if (string.IsNullOrWhiteSpace(name)) {
                    name = value.name;
                }
            }
        }

        public string Name {
            get => string.IsNullOrWhiteSpace(name)
                ? file != null ? file.name : string.Empty
                : name;
            set {
                if (string.IsNullOrWhiteSpace(value)) {
                    Debug.LogWarning("FileEntryState.Name could not be set because the provided file name was null or empty.");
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
            set => entryPermissions = value ?? StorageEntryPermissions.DefaultFile();
        }

        public bool Encrypted {
            get => encrypted;
            set => encrypted = value;
        }

        public string EncryptionKey {
            get => encryptionKey;
            set => encryptionKey = value;
        }

        public string GetFileName() {
            return Name;
        }

        public void SetFileName(string newName) {
            if (string.IsNullOrWhiteSpace(newName)) {
                Debug.LogWarning("SetFileName failed because the new file name was null or empty.");
                return;
            }

            name = newName.Trim();
        }

        public bool HasAccess(
            string actingAccountId,
            StorageAccess requiredAccess,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            StorageEntryPermissions permissions = entryPermissions ?? StorageEntryPermissions.DefaultFile();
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

        private static string NormalizeAccountId(string accountId) {
            return string.IsNullOrWhiteSpace(accountId) ? string.Empty : accountId.Trim();
        }
    }
}
