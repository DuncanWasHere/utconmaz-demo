using UnityEngine;
using Utconmaz.Items;

namespace Utconmaz.Characters {
    public readonly struct AttackEvent {
        public readonly GameObject attacker;
        public readonly WeaponItem weapon;

        public AttackEvent(GameObject attacker, WeaponItem weapon) {
            this.attacker = attacker;
            this.weapon = weapon;
        }
    }
}
