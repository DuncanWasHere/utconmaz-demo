using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Items {
    [CreateAssetMenu(menuName = "UTCONMAZ/Items/Ammo Magazine")]
    public sealed class AmmoMagazineItem : AmmoItem {
        [Header("Magazine")] public AmmoCartridgeItem ammoItem;

        [Min(1)] public int capacity = 10;

        public override float Damage => ammoItem != null ? ammoItem.Damage : 0f;

        protected override void AddDefaultTags(List<string> results) {
            AddTag(results, "ammo");
            AddTag(results, "magazine");
        }
    }
}
