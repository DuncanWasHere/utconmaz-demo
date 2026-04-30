using UnityEngine;

namespace Utconmaz.Items {
    public sealed class MagazineComponent : ItemComponent {
        [Tooltip("Magazine asset represented by this item instance.")]
        public AmmoMagazineItem asset;

        protected override Item Asset => asset;

        public override bool TryAssignAsset(Item item) {
            if (item is not AmmoMagazineItem ammoMagazineItem) {
                return false;
            }

            asset = ammoMagazineItem;
            return true;
        }

        protected override bool CanDirectEquip() {
            return false;
        }
    }
}
