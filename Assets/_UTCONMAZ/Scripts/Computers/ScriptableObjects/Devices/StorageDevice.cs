using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [CreateAssetMenu(menuName = "UTCONMAZ/Computers/Storage Device")]
    public sealed class StorageDevice : ScriptableObject {
        [Tooltip("Display label for the storage device.")]
        public string label = "Disk";

        [Tooltip("Kind of physical storage device this represents.")]
        public StorageDeviceKind kind = StorageDeviceKind.HardDisk;

        [Tooltip("Whether this device is removable.")]
        public bool removable;

        [Header("File System")] [Tooltip("Capacity of the single file system on this device.")]
        public int capacity = 1024 * 1024;

        [Tooltip("Directories created on this device.")]
        public List<DirectoryEntry> directories = new();

        [Tooltip("Files created on this device.")]
        public List<FileEntry> files = new();

        private void OnValidate() {
            if (capacity < 0) {
                capacity = 0;
            }
        }
    }
}