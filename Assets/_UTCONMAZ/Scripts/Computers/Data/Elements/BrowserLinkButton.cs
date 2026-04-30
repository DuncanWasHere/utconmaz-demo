using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [UxmlElement]
    public partial class BrowserLinkButton : Button {
        [UxmlAttribute]
        public string href { get; set; } = string.Empty;

        [UxmlAttribute]
        public bool download { get; set; }
    }
}
