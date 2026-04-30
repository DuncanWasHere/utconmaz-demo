using System;
using UnityEngine;

namespace Utconmaz.Items {
    [Serializable]
    public sealed class LoadedAmmoState {
        public Item ammoItem;

        [Min(0)] public int cartridgeCount;

        public bool HasAmmo => ammoItem != null;
        public bool HasCartridges => cartridgeCount > 0;
        public AmmoItem Ammo => ammoItem as AmmoItem;
        public AmmoMagazineItem AmmoMagazine => ammoItem as AmmoMagazineItem;
        public AmmoCartridgeItem AmmoCartridge => ammoItem as AmmoCartridgeItem;

        public LoadedAmmoState Clone() {
            return new LoadedAmmoState {
                ammoItem = ammoItem,
                cartridgeCount = Mathf.Max(0, cartridgeCount)
            };
        }

        public bool IsEquivalentTo(LoadedAmmoState other) {
            if (other == null) {
                return ammoItem == null && cartridgeCount == 0;
            }

            return ammoItem == other.ammoItem &&
                   cartridgeCount == other.cartridgeCount;
        }

        public void Clear() {
            ammoItem = null;
            cartridgeCount = 0;
        }
    }
}