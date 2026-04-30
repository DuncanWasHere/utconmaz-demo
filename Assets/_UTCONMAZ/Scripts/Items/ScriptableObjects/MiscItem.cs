using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Items {
    [CreateAssetMenu(menuName = "UTCONMAZ/Items/Misc Item")]
    public sealed class MiscItem : Item, IStackableItem {
        [Header("Stacking")] [Tooltip("Maximum number of this item per stack.")] [SerializeField] [Min(1)]
        private int maxStack = 1;

        public int MaxStack => maxStack;

        protected override void AddDefaultTags(List<string> results) {
            AddTag(results, "misc");
        }
    }
}
