using UnityEngine;

namespace Utconmaz.Core {
    public readonly struct HitEvent {
        public readonly GameObject source;
        public readonly GameObject target;
        public readonly Collider collider;
        public readonly Vector3 point;
        public readonly Vector3 normal;
        public readonly Vector3 direction;
        public readonly float damage;
        public readonly ImpactDecalMode decalMode;

        public HitEvent(
            GameObject source,
            GameObject target,
            Collider collider,
            Vector3 point,
            Vector3 normal,
            Vector3 direction,
            float damage,
            ImpactDecalMode decalMode
        ) {
            this.source = source;
            this.target = target;
            this.collider = collider;
            this.point = point;
            this.normal = normal;
            this.direction = direction;
            this.damage = damage;
            this.decalMode = decalMode;
        }
    }
}
