using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [UxmlElement]
    public partial class BrowserMarqueeLabel : Label {
        private float accumulator;
        private int characterOffset;
        private string paddedText = string.Empty;
        private string sourceText = string.Empty;

        private IVisualElementScheduledItem ticker;

        public BrowserMarqueeLabel() {
            AddToClassList("browser-marquee-label");
            RegisterCallback<AttachToPanelEvent>(OnAttachedToPanel);
            RegisterCallback<DetachFromPanelEvent>(OnDetachedFromPanel);
        }

        [UxmlAttribute]
        public float speed {
            get => speedValue;
            set => speedValue = Mathf.Max(1f, value);
        }

        [UxmlAttribute]
        public int gap {
            get => gapValue;
            set => gapValue = Mathf.Max(1, value);
        }

        private float speedValue = 18f;
        private int gapValue = 8;

        public void SetSourceText(string value) {
            sourceText = value ?? string.Empty;
            paddedText = sourceText + new string(' ', Mathf.Max(1, gap));
            accumulator = 0f;
            characterOffset = 0;
            text = sourceText;
        }

        private void OnAttachedToPanel(AttachToPanelEvent evt) {
            SetSourceText(text);

            if (ticker != null) {
                ticker.Pause();
            }

            ticker = schedule.Execute(UpdateMarquee).Every(16);
        }

        private void OnDetachedFromPanel(DetachFromPanelEvent evt) {
            if (ticker == null) {
                return;
            }

            ticker.Pause();
            ticker = null;
        }

        private void UpdateMarquee() {
            if (string.IsNullOrEmpty(sourceText)) {
                text = string.Empty;
                return;
            }

            accumulator += 16f / 1000f * Mathf.Max(1f, speed);

            while (accumulator >= 1f) {
                accumulator -= 1f;
                characterOffset++;

                if (characterOffset >= paddedText.Length) {
                    characterOffset = 0;
                }
            }

            if (characterOffset == 0) {
                text = paddedText;
                return;
            }

            text = paddedText.Substring(characterOffset) + paddedText.Substring(0, characterOffset);
        }
    }
}
