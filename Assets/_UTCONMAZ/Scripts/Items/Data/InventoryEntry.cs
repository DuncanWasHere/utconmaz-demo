using System;
using UnityEngine;

namespace Utconmaz.Items {
    [Serializable]
    public sealed class InventoryEntry {
        [Tooltip("Stack stored in this inventory entry.")]
        public ItemStack stack;

        [Tooltip("Top-left inventory cell index occupied by this entry.")] [Min(0)]
        public int cellIndex;

        public InventoryEntry() {
            stack = new ItemStack(null, 1, -1f);
            cellIndex = 0;
        }

        public InventoryEntry(ItemStack stack, int cellIndex) {
            this.stack = stack.Clone();
            this.cellIndex = Mathf.Max(0, cellIndex);
        }

        public int Width => stack.item != null ? Mathf.Max(1, stack.item.inventoryWidth) : 1;
        public int Height => stack.item != null ? Mathf.Max(1, stack.item.inventoryHeight) : 1;

        public int X => cellIndex % InventoryData.RowWidth;
        public int Y => cellIndex / InventoryData.RowWidth;

        public RectInt GetRect() {
            return new RectInt(X, Y, Width, Height);
        }
    }
}
