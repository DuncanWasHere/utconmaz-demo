using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [UxmlElement]
    public partial class BrowserBlinkLabel : Label {
        private IVisualElementScheduledItem ticker;
        private bool visibleState = true;

        public BrowserBlinkLabel() {
            AddToClassList("browser-blink-label");
            RegisterCallback<AttachToPanelEvent>(OnAttachedToPanel);
            RegisterCallback<DetachFromPanelEvent>(OnDetachedFromPanel);
        }

        [UxmlAttribute]
        public float interval {
            get => intervalValue;
            set => intervalValue = Mathf.Max(0.05f, value);
        }

        private float intervalValue = 0.35f;

        private void OnAttachedToPanel(AttachToPanelEvent evt) {
            visibleState = true;
            style.visibility = Visibility.Visible;

            if (ticker != null) {
                ticker.Pause();
            }

            ticker = schedule.Execute(ToggleBlink).Every(Mathf.RoundToInt(interval * 1000f));
        }

        private void OnDetachedFromPanel(DetachFromPanelEvent evt) {
            if (ticker == null) {
                return;
            }

            ticker.Pause();
            ticker = null;
        }

        private void ToggleBlink() {
            visibleState = !visibleState;
            style.visibility = visibleState ? Visibility.Visible : Visibility.Hidden;
        }
    }
}
