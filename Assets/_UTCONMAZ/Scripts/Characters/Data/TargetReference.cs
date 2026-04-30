using System;
using UnityEngine;
using Utconmaz.Core;

namespace Utconmaz.Characters {
    public enum TargetReferenceMode {
        PersistentReference,
        Tag
    }

    [Serializable]
    public struct TargetReference {
        [SerializeField] private TargetReferenceMode mode;
        [SerializeField] private PersistentObjectReference persistentReference;
        [SerializeField] private string tag;

        public TargetReferenceMode Mode => mode;
        public PersistentObjectReference PersistentReference => persistentReference;
        public string Tag => tag;

        public Transform ResolveTransform() {
            switch (mode) {
                case TargetReferenceMode.PersistentReference:
                    return persistentReference.ResolveTransform();

                case TargetReferenceMode.Tag:
                    if (string.IsNullOrWhiteSpace(tag)) {
                        return null;
                    }

                    GameObject taggedObject = GameObject.FindGameObjectWithTag(tag);
                    return taggedObject != null ? taggedObject.transform : null;

                default:
                    return null;
            }
        }

        public bool Matches(GameObject candidate) {
            if (candidate == null) {
                return false;
            }

            switch (mode) {
                case TargetReferenceMode.PersistentReference:
                    Transform target = persistentReference.ResolveTransform();
                    return target != null && target.gameObject == candidate;

                case TargetReferenceMode.Tag:
                    return !string.IsNullOrWhiteSpace(tag) && candidate.CompareTag(tag);

                default:
                    return false;
            }
        }
    }
}
