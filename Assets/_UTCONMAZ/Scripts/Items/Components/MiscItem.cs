namespace Utconmaz.Items {
    public class MiscItemComponent : ItemComponent {
        [UnityEngine.Tooltip("Miscellaneous item asset represented by this world item prefab.")]
        public MiscItem asset;

        protected override Item Asset => asset;

        public override bool TryAssignAsset(Item item) {
            if (item is not MiscItem miscItem) {
                return false;
            }

            asset = miscItem;
            return true;
        }

        protected override bool CanDirectEquip() {
            return false;
        }
    }
}
