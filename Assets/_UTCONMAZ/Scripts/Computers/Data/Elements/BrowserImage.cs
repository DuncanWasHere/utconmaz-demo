using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [UxmlElement]
    public partial class BrowserImage : VisualElement {
        public BrowserImage() {
            AddToClassList("browser-image");
            pickingMode = PickingMode.Ignore;
        }

        [UxmlAttribute]
        public string src { get; set; } = string.Empty;
    }
}
