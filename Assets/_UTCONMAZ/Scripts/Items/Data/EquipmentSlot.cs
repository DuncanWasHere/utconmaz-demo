using System;
using UnityEngine;

namespace Utconmaz.Items {
    [Serializable]
    public class EquippedSlot {
        [Tooltip("The apparel slot this entry represents.")] [SerializeField]
        public EquipSlot slot;

        [Tooltip("Whether this slot currently contains an equipped item.")] [SerializeField]
        public bool hasItem;

        [Tooltip("Item stack currently equipped in this slot.")] [SerializeField]
        public ItemStack stack;
    }
}