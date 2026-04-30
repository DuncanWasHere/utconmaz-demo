using System;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class FileEntry {
        [Tooltip("Full path of the file including its file name.")]
        public string path = "/unnamed";

        [Tooltip("File asset placed at this path.")]
        public File file;

        [Tooltip("Owner account of this file.")]
        public UserAccount owner;

        [Tooltip("Permissions for this file.")]
        public StorageEntryPermissions entryPermissions = StorageEntryPermissions.DefaultFile();

        [Tooltip("Whether this file is encrypted.")]
        public bool encrypted;

        [Tooltip("Encryption key required for this file.")]
        public string encryptionKey;
    }
}
