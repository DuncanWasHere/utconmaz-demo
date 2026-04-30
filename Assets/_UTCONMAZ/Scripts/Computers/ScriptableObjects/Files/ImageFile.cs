using UnityEngine;

namespace Utconmaz.Computers {
    [CreateAssetMenu(menuName = "UTCONMAZ/Computers/Files/Image File")]
    public sealed class ImageFile : File {
        [Tooltip("Texture displayed when this image file is rendered in the browser or other viewers.")]
        public Texture2D texture;

        [Tooltip("Optional display title shown by viewers when this image is opened directly.")]
        public string title = string.Empty;

        protected override void OnValidate() {
            base.OnValidate();

            if (texture != null && size <= 0) {
                size = texture.width * texture.height * 4;
            }
        }
    }
}