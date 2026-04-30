using UnityEngine;

namespace Utconmaz.Core {
    [DisallowMultipleComponent]
    public sealed class LinkedSceneReference : MonoBehaviour {
        [Tooltip("Persistent object linked from this object.")] [SerializeField]
        private PersistentObjectReference target;

        public PersistentObjectReference Target => target;
        public Transform TargetTransform => target.ResolveTransform();

        public PersistentObject TargetPersistentObject {
            get {
                target.TryResolve(out PersistentObject persistentObject);
                return persistentObject;
            }
        }

        public void SetTarget(PersistentObject persistentObject) {
            target = new PersistentObjectReference(persistentObject);
        }

        public void ClearTarget() {
            target = default;
        }
    }
}
