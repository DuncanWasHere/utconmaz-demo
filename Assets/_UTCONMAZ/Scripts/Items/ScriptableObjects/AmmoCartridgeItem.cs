using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Items {
    [CreateAssetMenu(menuName = "UTCONMAZ/Items/Ammo Cartridge")]
    public sealed class AmmoCartridgeItem : AmmoItem, IStackableItem {
        [Header("Ammo")] [SerializeField, Min(0f)]
        private float damage = 1f;

        [SerializeField, Min(1)] private int maxStack = 50;

        public override float Damage => damage;
        public int MaxStack => maxStack;

        protected override void AddDefaultTags(List<string> results) {
            AddTag(results, "ammo");
            AddTag(results, "cartridge");
        }
    }
}
