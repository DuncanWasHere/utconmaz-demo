using UnityEngine;

namespace Utconmaz.Characters {
    public abstract class NpcAiPackage : ScriptableObject {
        [Header("Flags")] [Tooltip("Package behavior flags.")] [SerializeField]
        private NpcAiPackageFlags flags;

        public NpcAiPackageFlags Flags => flags;

        public bool HasFlag(NpcAiPackageFlags flag) {
            return (flags & flag) != 0;
        }

        public abstract NpcAiPackageInstance CreateInstance(NpcAi ai);
    }

    public abstract class NpcAiPackageInstance {
        protected readonly NpcAi ai;
        protected readonly NpcAiPackage package;

        protected NpcAiPackageInstance(NpcAi ai, NpcAiPackage package) {
            this.ai = ai;
            this.package = package;
        }

        public virtual void Start() { }

        public virtual void Stop() { }

        public abstract void Tick(float deltaTime);
    }
}
