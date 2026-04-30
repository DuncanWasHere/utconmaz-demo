using UnityEngine;

namespace Utconmaz.Computers {
    public abstract class File : ScriptableObject {
        [Tooltip("Whether this file should be hidden from normal browsing.")]
        public bool hidden;

        [Tooltip("Logical size reported by the file system for new files created from this definition.")]
        public int size;

        protected virtual void OnValidate() {
            if (size < 0) {
                size = 0;
            }
        }
    }
}