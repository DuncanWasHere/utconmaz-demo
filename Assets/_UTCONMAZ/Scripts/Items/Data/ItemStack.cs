using System;
using UnityEngine;

namespace Utconmaz.Items {
    [Serializable]
    public struct ItemStack {
        public Item item;

        [Min(1)] public int quantity;

        [Range(0, 1)] public float condition;

        [SerializeReference] public LoadedAmmoState loadedAmmo;

        public ItemStack(Item item, int quantity, float condition = -1) {
            this.item = item;
            this.quantity = Mathf.Max(1, quantity);
            this.condition = condition;
            loadedAmmo = null;
        }

        public bool IsValid => item != null;

        public int MaxStack {
            get {
                if (item is IStackableItem stackableItem) {
                    return Mathf.Max(1, stackableItem.MaxStack);
                }

                return 1;
            }
        }

        public bool IsStackable => MaxStack > 1;
        public bool IsDegradable => item is IDegradableItem;
        public float NormalizedCondition => condition < 0f ? 1f : Mathf.Clamp01(condition);

        public int LoadedCartridgeCount => loadedAmmo != null ? Mathf.Max(0, loadedAmmo.cartridgeCount) : 0;
        public Item LoadedAmmoItem => loadedAmmo != null ? loadedAmmo.ammoItem : null;
        public AmmoItem LoadedAmmo => loadedAmmo != null ? loadedAmmo.Ammo : null;
        public AmmoCartridgeItem LoadedAmmoCartridgeItem => loadedAmmo != null ? loadedAmmo.AmmoCartridge : null;
        public AmmoMagazineItem LoadedAmmoMagazineItem => loadedAmmo != null ? loadedAmmo.AmmoMagazine : null;

        public ItemStack Clone() {
            return new ItemStack {
                item = item,
                quantity = Mathf.Max(1, quantity),
                condition = condition,
                loadedAmmo = loadedAmmo != null ? loadedAmmo.Clone() : null
            };
        }

        public bool CanMergeWith(ItemStack other) {
            if (item != other.item) {
                return false;
            }

            if (!Mathf.Approximately(NormalizedCondition, other.NormalizedCondition)) {
                return false;
            }

            return LoadedAmmoEquivalent(loadedAmmo, other.loadedAmmo);
        }

        private static bool LoadedAmmoEquivalent(LoadedAmmoState left, LoadedAmmoState right) {
            if (left == null) {
                return right == null || right.IsEquivalentTo(null);
            }

            return left.IsEquivalentTo(right);
        }
    }
}
