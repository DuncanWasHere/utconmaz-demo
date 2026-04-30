using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Items {
    [CreateAssetMenu(menuName = "UTCONMAZ/Items/Apparel")]
    public sealed class ApparelItem : Item, IDegradableItem {
        [Header("Apparel Visuals")]
        [Tooltip("Model prefab spawned on the actor when this item is equipped.")]
        [SerializeField]
        public GameObject equipModel;

        [Tooltip("The equipment slot this apparel item occupies.")] [SerializeField]
        public EquipSlot equipSlot;

        [Header("Apparel Stats")] [Tooltip("Armor value provided by this item.")] [SerializeField] [Min(0)]
        public float armorRating;

        [Header("Durability")]
        [Tooltip("Durability, measured in maximum uses for this apparel item.")]
        [SerializeField]
        [Min(1)]
        private int durability = 100;

        public int Durability => durability;

        protected override void AddDefaultTags(List<string> results) {
            AddTag(results, "apparel");
            AddTag(results, equipSlot.ToString());
        }
    }
}
