using UnityEngine;
using Utconmaz.Items;

namespace Utconmaz.Characters {
    public readonly struct MurderEvent {
        public readonly Actor murderer;
        public readonly Actor victim;
        public readonly GameObject murdererObject;
        public readonly GameObject victimObject;
        public readonly WeaponItem weapon;
        public readonly Vector3 point;
        public readonly Vector3 direction;
        public readonly float damage;

        public MurderEvent(
            Actor murderer,
            Actor victim,
            GameObject murdererObject,
            GameObject victimObject,
            WeaponItem weapon,
            Vector3 point,
            Vector3 direction,
            float damage
        ) {
            this.murderer = murderer;
            this.victim = victim;
            this.murdererObject = murdererObject;
            this.victimObject = victimObject;
            this.weapon = weapon;
            this.point = point;
            this.direction = direction;
            this.damage = damage;
        }
    }
}
