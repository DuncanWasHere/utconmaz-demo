using System;
using UnityEngine;

namespace Utconmaz.Computers {
    [Flags]
    public enum StorageAccess {
        None = 0,
        Execute = 1 << 0,
        Write = 1 << 1,
        Read = 1 << 2
    }

    [Serializable]
    public sealed class StorageEntryPermissions {
        [Tooltip("Permissions granted to the owner of the entry.")]
        public StorageAccess owner = StorageAccess.Read | StorageAccess.Write;

        [Tooltip("Permissions granted to users in the entry's owning group.")]
        public StorageAccess group = StorageAccess.Read;

        [Tooltip("Permissions granted to everyone else.")]
        public StorageAccess other = StorageAccess.Read;

        [Tooltip("Owning group name for this entry. Leave blank to fall back to other access rules.")]
        public string groupName = string.Empty;

        public static StorageEntryPermissions DefaultFile() {
            return new StorageEntryPermissions {
                owner = StorageAccess.Read | StorageAccess.Write,
                group = StorageAccess.Read,
                other = StorageAccess.Read,
                groupName = string.Empty
            };
        }

        public static StorageEntryPermissions DefaultDirectory() {
            return new StorageEntryPermissions {
                owner = StorageAccess.Read | StorageAccess.Write | StorageAccess.Execute,
                group = StorageAccess.Read | StorageAccess.Execute,
                other = StorageAccess.Read | StorageAccess.Execute,
                groupName = string.Empty
            };
        }

        public StorageAccess ResolveAccessForAccount(
            string actingAccountId,
            string ownerAccountId,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            if (actingAsRoot) {
                return StorageAccess.Read | StorageAccess.Write | StorageAccess.Execute;
            }

            if (!string.IsNullOrWhiteSpace(actingAccountId) &&
                !string.IsNullOrWhiteSpace(ownerAccountId) &&
                string.Equals(actingAccountId.Trim(), ownerAccountId.Trim(), StringComparison.Ordinal)) {
                return owner;
            }

            if (!string.IsNullOrWhiteSpace(groupName) && isInGroup != null && isInGroup(groupName)) {
                return group;
            }

            return other;
        }

        public bool HasAccessForAccount(
            string actingAccountId,
            string ownerAccountId,
            StorageAccess requiredAccess,
            bool actingAsRoot,
            Func<string, bool> isInGroup = null
        ) {
            StorageAccess granted = ResolveAccessForAccount(
                actingAccountId,
                ownerAccountId,
                actingAsRoot,
                isInGroup
            );

            return (granted & requiredAccess) == requiredAccess;
        }

        public string ToOctalString() {
            return EncodeAccess(owner).ToString() +
                   EncodeAccess(group).ToString() +
                   EncodeAccess(other).ToString();
        }

        public static StorageEntryPermissions FromOctalString(string value, string groupName = "") {
            if (string.IsNullOrWhiteSpace(value)) {
                throw new ArgumentException("Permission mode cannot be null or empty.", nameof(value));
            }

            string normalized = value.Trim();
            if (normalized.Length != 3) {
                throw new ArgumentException(
                    "Permission mode must be a 3-digit octal string like 644 or 755.",
                    nameof(value)
                );
            }

            return new StorageEntryPermissions {
                owner = DecodeAccess(normalized[0]),
                group = DecodeAccess(normalized[1]),
                other = DecodeAccess(normalized[2]),
                groupName = groupName ?? string.Empty
            };
        }

        private static int EncodeAccess(StorageAccess access) {
            int value = 0;

            if ((access & StorageAccess.Read) != 0) {
                value += 4;
            }

            if ((access & StorageAccess.Write) != 0) {
                value += 2;
            }

            if ((access & StorageAccess.Execute) != 0) {
                value += 1;
            }

            return value;
        }

        private static StorageAccess DecodeAccess(char digit) {
            return digit switch {
                '0' => StorageAccess.None,
                '1' => StorageAccess.Execute,
                '2' => StorageAccess.Write,
                '3' => StorageAccess.Write | StorageAccess.Execute,
                '4' => StorageAccess.Read,
                '5' => StorageAccess.Read | StorageAccess.Execute,
                '6' => StorageAccess.Read | StorageAccess.Write,
                '7' => StorageAccess.Read | StorageAccess.Write | StorageAccess.Execute,
                _ => throw new ArgumentException("Invalid permission digit '" + digit + "'.", nameof(digit))
            };
        }
    }
}
