using System;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class DirectoryEntry {
        [Tooltip("Full path of the directory.")]
        public string path = "/";

        [Tooltip("Owner account of this directory.")]
        public UserAccount owner;

        [Tooltip("Permissions for this directory.")]
        public StorageEntryPermissions entryPermissions = StorageEntryPermissions.DefaultDirectory();

        [Tooltip("Whether this directory is encrypted.")]
        public bool encrypted;

        [Tooltip("Encryption key required for this directory.")]
        public string encryptionKey;
    }
}
