using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Core {
    public static class PersistentObjectRegistry {
        private static readonly Dictionary<string, PersistentObject> objectsByGuid = new();
        private static readonly Dictionary<string, PersistentObject> objectsByStringId = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize() {
            ClearRuntimeCache();
        }

        public static void Register(PersistentObject persistentObject) {
            if (persistentObject == null) {
                return;
            }

            RegisterGuid(persistentObject);
            RegisterStringId(persistentObject);
        }

        public static void Unregister(PersistentObject persistentObject) {
            if (persistentObject == null) {
                return;
            }

            string guid = persistentObject.Guid;

            if (!string.IsNullOrWhiteSpace(guid) &&
                objectsByGuid.TryGetValue(guid, out PersistentObject guidEntry) &&
                guidEntry == persistentObject) {
                objectsByGuid.Remove(guid);
            }

            string stringId = persistentObject.StringId;

            if (!string.IsNullOrWhiteSpace(stringId) &&
                objectsByStringId.TryGetValue(stringId, out PersistentObject stringIdEntry) &&
                stringIdEntry == persistentObject) {
                objectsByStringId.Remove(stringId);
            }
        }

        public static bool TryGetByGuid(string guid, out PersistentObject persistentObject) {
            persistentObject = null;

            if (string.IsNullOrWhiteSpace(guid)) {
                return false;
            }

            if (!objectsByGuid.TryGetValue(guid, out persistentObject)) {
                return false;
            }

            if (persistentObject != null) {
                return true;
            }

            objectsByGuid.Remove(guid);
            return false;
        }

        public static bool TryGetByStringId(string stringId, out PersistentObject persistentObject) {
            persistentObject = null;

            if (string.IsNullOrWhiteSpace(stringId)) {
                return false;
            }

            if (!objectsByStringId.TryGetValue(stringId, out persistentObject)) {
                return false;
            }

            if (persistentObject != null) {
                return true;
            }

            objectsByStringId.Remove(stringId);
            return false;
        }

        public static Transform GetTransformByGuid(string guid) {
            return TryGetByGuid(guid, out PersistentObject persistentObject)
                ? persistentObject.transform
                : null;
        }

        public static Transform GetTransformByStringId(string stringId) {
            return TryGetByStringId(stringId, out PersistentObject persistentObject)
                ? persistentObject.transform
                : null;
        }

        public static void ClearRuntimeCache() {
            objectsByGuid.Clear();
            objectsByStringId.Clear();
        }

        private static void RegisterGuid(PersistentObject persistentObject) {
            string guid = persistentObject.Guid;

            if (string.IsNullOrWhiteSpace(guid)) {
                return;
            }

            if (objectsByGuid.TryGetValue(guid, out PersistentObject existing)) {
                if (existing == null || existing == persistentObject) {
                    objectsByGuid[guid] = persistentObject;
                    return;
                }

                Debug.LogError(
                    "PersistentObject guid collision for '" + guid + "' between '" +
                    existing.name + "' and '" + persistentObject.name + "'.",
                    persistentObject
                );

                return;
            }

            objectsByGuid.Add(guid, persistentObject);
        }

        private static void RegisterStringId(PersistentObject persistentObject) {
            string stringId = persistentObject.StringId;

            if (string.IsNullOrWhiteSpace(stringId)) {
                return;
            }

            if (objectsByStringId.TryGetValue(stringId, out PersistentObject existing)) {
                if (existing == null || existing == persistentObject) {
                    objectsByStringId[stringId] = persistentObject;
                    return;
                }

                Debug.LogError(
                    "PersistentObject string id collision for '" + stringId + "' between '" +
                    existing.name + "' and '" + persistentObject.name + "'.",
                    persistentObject
                );

                return;
            }

            objectsByStringId.Add(stringId, persistentObject);
        }
    }
}
