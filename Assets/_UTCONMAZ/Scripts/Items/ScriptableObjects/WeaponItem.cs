using System.Collections.Generic;
using UnityEngine;
using Utconmaz.Core;

namespace Utconmaz.Items {
    [CreateAssetMenu(menuName = "UTCONMAZ/Items/Weapon")]
    public sealed class WeaponItem : Item, IDegradableItem {
        [Header("Weapon Art")]
        [Tooltip("Sound played when this weapon attacks.")]
        public AudioClip attackSound;

        [Tooltip("Prefab spawned from the muzzle when this weapon fires.")]
        public GameObject muzzleFlashPrefab;

        [Header("Weapon Stats")]
        [Tooltip("Weapon category used for behavior and animation.")]
        [SerializeField] public WeaponType weaponType;

        [Tooltip("Base damage added by this weapon before ammo damage is applied.")]
        [SerializeField, Min(0f)] public float damage;

        [Tooltip("Attacks per second.")]
        [SerializeField, Min(0.01f)] public float attackSpeed = 1f;

        [Tooltip("Seconds required to reload this weapon.")]
        [SerializeField, Min(0f)] public float reloadTime = 1f;

        [Tooltip("Range used by this weapon. Firearms use raycast range. Melee uses reach.")]
        [SerializeField, Min(0f)] public float range = 100f;

        [Tooltip("Hit radius used by melee weapons. Firearms can leave this at 0.")]
        [SerializeField, Min(0f)] public float radius = 0f;

        [Tooltip("Sway added when this weapon fires.")]
        [SerializeField, Min(0f)] public float recoil = 3f;

        [Header("Ammo")]
        [Tooltip("Number of ammo items this weapon can hold.")]
        [SerializeField, Min(1)] public int capacity = 1;

        [Tooltip("Item assets this weapon can use as ammo.")]
        [SerializeField] public AssetList ammoList;

        [Tooltip("Durability, measured in maximum uses for this weapon.")]
        [SerializeField, Min(1)] private int durability = 100;

        public int Durability => durability;
        public bool UsesAmmo => weaponType != WeaponType.Melee && ammoList != null && ammoList.Count > 0;
        public int Capacity => Mathf.Max(1, capacity);
        public IReadOnlyList<ScriptableObject> CompatibleAmmoItems => ammoList != null ? ammoList.Assets : System.Array.Empty<ScriptableObject>();

        public bool IsCompatibleAmmo(Item item) {
            return item != null && ammoList != null && ammoList.Contains(item);
        }

        protected override void AddDefaultTags(List<string> results) {
            AddTag(results, "weapon");
            AddTag(results, weaponType.ToString());
        }
    }
}
