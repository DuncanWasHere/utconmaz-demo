using System;
using UnityEngine;
using Utconmaz.Items;

namespace Utconmaz.Characters {
    [Serializable]
    public sealed class BuiltInWeapon {
        [Tooltip("Display name used for this actor's built-in attack.")] [SerializeField]
        private string displayName = "Fists";

        [Tooltip("Animation weapon type used when this built-in attack is unholstered.")] [SerializeField]
        private WeaponType weaponType = WeaponType.Unarmed;

        [Tooltip("Damage dealt by this built-in attack.")] [SerializeField]
        private float damage = 8f;

        [Tooltip("Forward reach of this built-in attack.")] [SerializeField]
        private float range = 1.35f;

        [Tooltip("Hit radius used by this built-in attack.")] [SerializeField]
        private float radius = 0.35f;

        [Tooltip("Delay between built-in attacks.")] [SerializeField]
        private float attackDelay = 0.55f;

        [Tooltip("Artificial recoil added by this built-in attack.")] [SerializeField]
        private float recoil;

        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? "Built-In Weapon" : displayName;
        public WeaponType WeaponType => weaponType;
        public float Damage => Mathf.Max(0f, damage);
        public float Range => Mathf.Max(0.01f, range);
        public float Radius => Mathf.Max(0f, radius);
        public float EffectiveRange => Range + Radius;
        public float AttackDelay => Mathf.Max(0.01f, attackDelay);
        public float Recoil => Mathf.Max(0f, recoil);
    }
}
