using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    [UxmlElement]
    public partial class Compass : VisualElement {
        private readonly VisualElement bodyElement;
        private readonly VisualElement viewportElement;
        private readonly VisualElement stripElement;
        private readonly VisualElement centerMarkerElement;

        private float heading;
        private float visibleRange = 90f;
        private float tickStep = 15f;
        private float viewportWidth = 260f;

        [UxmlAttribute]
        public float Heading {
            get => heading;
            set {
                heading = WrapDegrees(value);
                Refresh();
            }
        }

        [UxmlAttribute]
        public float VisibleRange {
            get => visibleRange;
            set {
                visibleRange = Mathf.Clamp(value, 15f, 180f);
                Refresh();
            }
        }

        [UxmlAttribute]
        public float TickStep {
            get => tickStep;
            set {
                tickStep = Mathf.Clamp(value, 5f, 90f);
                Refresh();
            }
        }

        [UxmlAttribute]
        public float ViewportWidth {
            get => viewportWidth;
            set {
                viewportWidth = Mathf.Max(120f, value);
                Refresh();
            }
        }

        public Compass() {
            AddToClassList("compass");

            bodyElement = new VisualElement();
            bodyElement.AddToClassList("compass__body");

            viewportElement = new VisualElement();
            viewportElement.AddToClassList("compass__viewport");

            stripElement = new VisualElement();
            stripElement.AddToClassList("compass__strip");

            centerMarkerElement = new VisualElement();
            centerMarkerElement.AddToClassList("compass__center-marker");

            viewportElement.Add(stripElement);
            bodyElement.Add(viewportElement);
            bodyElement.Add(centerMarkerElement);
            Add(bodyElement);

            pickingMode = PickingMode.Ignore;

            Refresh();
        }

        public void SetHeading(float value) {
            Heading = value;
        }

        private void Refresh() {
            float halfWidth = viewportWidth * 0.5f;

            bodyElement.style.width = viewportWidth;
            centerMarkerElement.style.left = halfWidth;

            stripElement.Clear();

            for (float absoluteHeading = 0f; absoluteHeading < 360f; absoluteHeading += tickStep) {
                float delta = Mathf.DeltaAngle(heading, absoluteHeading);

                if (Mathf.Abs(delta) > visibleRange) {
                    continue;
                }

                float x = halfWidth + delta / visibleRange * halfWidth;

                VisualElement tickElement = new VisualElement();
                tickElement.AddToClassList("compass__tick");

                if (IsMajorHeading(absoluteHeading)) {
                    tickElement.AddToClassList("is-major");
                }

                tickElement.style.left = x;
                stripElement.Add(tickElement);

                if (!IsLabeledHeading(absoluteHeading)) {
                    continue;
                }

                Label labelElement = new Label(GetHeadingLabel(absoluteHeading));
                labelElement.AddToClassList("compass__label");

                if (Mathf.Abs(delta) < tickStep * 0.5f) {
                    labelElement.AddToClassList("is-active");
                }

                labelElement.style.left = x - 12f;
                stripElement.Add(labelElement);
            }
        }

        private static bool IsMajorHeading(float value) {
            return IsNearMultiple(value, 45f);
        }

        private static bool IsLabeledHeading(float value) {
            return IsNearMultiple(value, 45f);
        }

        private static bool IsNearMultiple(float value, float step) {
            float remainder = Mathf.Repeat(value, step);
            return remainder < 0.01f || Mathf.Abs(remainder - step) < 0.01f;
        }

        private static string GetHeadingLabel(float value) {
            int index = Mathf.RoundToInt(WrapDegrees(value) / 45f) % 8;

            return index switch {
                0 => "N",
                1 => "NE",
                2 => "E",
                3 => "SE",
                4 => "S",
                5 => "SW",
                6 => "W",
                _ => "NW"
            };
        }

        private static float WrapDegrees(float value) {
            float wrapped = Mathf.Repeat(value, 360f);
            return wrapped < 0f ? wrapped + 360f : wrapped;
        }
    }
}
