using UnityEngine;

namespace Utconmaz.Items {
    public readonly struct WeaponAttackResult {
        public readonly bool hit;
        public readonly GameObject hitObject;
        public readonly Collider collider;
        public readonly Vector3 origin;
        public readonly Vector3 direction;
        public readonly Vector3 point;
        public readonly Vector3 normal;
        public readonly float damage;

        public WeaponAttackResult(
            bool hit,
            GameObject hitObject,
            Collider collider,
            Vector3 origin,
            Vector3 direction,
            Vector3 point,
            Vector3 normal,
            float damage
        ) {
            this.hit = hit;
            this.hitObject = hitObject;
            this.collider = collider;
            this.origin = origin;
            this.direction = direction;
            this.point = point;
            this.normal = normal;
            this.damage = damage;
        }
    }
}
