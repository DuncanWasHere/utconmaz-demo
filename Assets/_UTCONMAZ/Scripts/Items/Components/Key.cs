namespace Utconmaz.Items {
    public class KeyComponent : ItemComponent {
        [UnityEngine.Tooltip("Key item asset represented by this world item prefab.")]
        public KeyItem asset;

        protected override Item Asset => asset;

        public override bool TryAssignAsset(Item item) {
            if (item is not KeyItem keyItem) {
                return false;
            }

            asset = keyItem;
            return true;
        }

        protected override bool CanDirectEquip() {
            return false;
        }
    }
}
