using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [UxmlElement]
    public partial class BrowserHyperlink : Label {
        public BrowserHyperlink() {
            AddToClassList("browser-hyperlink");
            pickingMode = PickingMode.Position;
            focusable = true;
            tabIndex = 0;
        }

        [UxmlAttribute]
        public string href { get; set; } = string.Empty;

        [UxmlAttribute]
        public bool download { get; set; }
    }
}
