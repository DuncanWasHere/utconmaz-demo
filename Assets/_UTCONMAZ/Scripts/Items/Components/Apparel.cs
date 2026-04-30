namespace Utconmaz.Items {
    public class Apparel : ItemComponent {
        [UnityEngine.Tooltip("Apparel asset represented by this world or equipped armor prefab.")]
        public ApparelItem asset;

        protected override Item Asset => asset;

        public override bool TryAssignAsset(Item item) {
            if (item is not ApparelItem apparelItem) {
                return false;
            }

            asset = apparelItem;
            return true;
        }

        protected override bool CanDirectEquip() {
            return asset != null;
        }

        protected override EquipSlot GetDirectEquipSlot() {
            return asset != null ? asset.equipSlot : EquipSlot.Torso;
        }
    }
}
