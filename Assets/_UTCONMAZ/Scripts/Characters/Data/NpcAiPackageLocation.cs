using System;
using UnityEngine;
using Utconmaz.Core;

namespace Utconmaz.Characters {
    public enum NpcAiPackageLocationMode {
        CurrentLocation,
        EditorLocation,
        LinkedReference,
        PersistentReference,
        Tag
    }

    [Serializable]
    public struct NpcAiPackageLocation {
        [SerializeField] private NpcAiPackageLocationMode mode;

        [SerializeField] private PersistentObjectReference persistentReference;

        [SerializeField] private string tag;

        public NpcAiPackageLocationMode Mode => mode;
        public PersistentObjectReference PersistentReference => persistentReference;
        public string Tag => tag;

        public Vector3 ResolvePosition(NpcAi ai) {
            Transform target = ResolveTransform(ai);

            if (target != null) {
                return target.position;
            }

            switch (mode) {
                case NpcAiPackageLocationMode.CurrentLocation:
                    return ai.transform.position;

                case NpcAiPackageLocationMode.EditorLocation:
                    return ai.HomePosition;

                default:
                    return ai.HomePosition;
            }
        }

        public Transform ResolveTransform(NpcAi ai) {
            switch (mode) {
                case NpcAiPackageLocationMode.LinkedReference:
                    LinkedSceneReference linkedReference = ai.GetComponent<LinkedSceneReference>();
                    return linkedReference != null ? linkedReference.TargetTransform : null;

                case NpcAiPackageLocationMode.PersistentReference:
                    return persistentReference.ResolveTransform();

                case NpcAiPackageLocationMode.Tag:
                    if (string.IsNullOrWhiteSpace(tag)) {
                        return null;
                    }

                    GameObject taggedObject = GameObject.FindGameObjectWithTag(tag);
                    return taggedObject != null ? taggedObject.transform : null;

                default:
                    return null;
            }
        }
    }
}
