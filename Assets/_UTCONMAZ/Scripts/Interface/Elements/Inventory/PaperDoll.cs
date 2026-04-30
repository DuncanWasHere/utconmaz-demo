using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    [UxmlElement]
    public partial class PaperDoll : VisualElement {
        private readonly Image imageElement;
        private readonly Label placeholderElement;

        private string placeholderText = "NO MODEL";

        [UxmlAttribute]
        public string PlaceholderText {
            get => placeholderText;
            set {
                placeholderText = string.IsNullOrWhiteSpace(value) ? "NO MODEL" : value.Trim().ToUpperInvariant();
                placeholderElement.text = placeholderText;
            }
        }

        public PaperDoll() {
            AddToClassList("paper-doll");

            imageElement = new Image {
                scaleMode = ScaleMode.ScaleToFit
            };
            imageElement.AddToClassList("paper-doll__image");

            placeholderElement = new Label();
            placeholderElement.AddToClassList("paper-doll__placeholder");

            Add(imageElement);
            Add(placeholderElement);

            pickingMode = PickingMode.Ignore;

            PlaceholderText = "NO MODEL";
            ClearPreview();
        }

        public void SetTexture(Texture texture) {
            imageElement.image = texture;
            imageElement.style.display = texture != null ? DisplayStyle.Flex : DisplayStyle.None;
            placeholderElement.style.display = texture == null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void ClearPreview() {
            SetTexture(null);
        }
    }
}
