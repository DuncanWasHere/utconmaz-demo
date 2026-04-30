using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [UxmlElement]
    public partial class BrowserAutoSound : VisualElement {
        public BrowserAutoSound() {
            AddToClassList("browser-auto-sound");
            style.display = DisplayStyle.None;
            pickingMode = PickingMode.Ignore;
        }

        [UxmlAttribute]
        public string src { get; set; } = string.Empty;

        [UxmlAttribute]
        public bool autoplay { get; set; } = true;

        [UxmlAttribute]
        public bool loop { get; set; }

        [UxmlAttribute]
        public float volume {
            get => volumeValue;
            set => volumeValue = Mathf.Clamp01(value);
        }

        private float volumeValue = 1f;
    }
}
