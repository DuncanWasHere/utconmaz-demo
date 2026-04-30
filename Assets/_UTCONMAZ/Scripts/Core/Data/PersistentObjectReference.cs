using System;
using UnityEngine;

namespace Utconmaz.Core {
    [Serializable]
    public struct PersistentObjectReference {
        [SerializeField] private string guid;

        public string Guid => guid;
        public bool HasGuid => !string.IsNullOrWhiteSpace(guid);

        public PersistentObjectReference(PersistentObject persistentObject) {
            guid = persistentObject != null ? persistentObject.Guid : null;
        }

        public bool TryResolve(out PersistentObject persistentObject) {
            return PersistentObjectRegistry.TryGetByGuid(guid, out persistentObject);
        }

        public Transform ResolveTransform() {
            return PersistentObjectRegistry.GetTransformByGuid(guid);
        }
    }
}
