using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Items {
    [CreateAssetMenu(menuName = "UTCONMAZ/Items/Consumable")]
    public sealed class ConsumableItem : Item, IStackableItem {
        [Header("Stacking")] [Tooltip("Maximum number of this consumable per stack.")] [SerializeField] [Min(1)]
        private int maxStack = 1;

        public int MaxStack => maxStack;

        protected override void AddDefaultTags(List<string> results) {
            AddTag(results, "consumable");
        }
    }
}
