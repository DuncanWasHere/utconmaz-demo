using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    [UxmlElement]
    public partial class Crosshair : VisualElement {
        private readonly VisualElement leftArm;
        private readonly VisualElement rightArm;
        private readonly VisualElement topArm;
        private readonly VisualElement bottomArm;
        private readonly VisualElement dotElement;

        private string mode = "dot";
        private float spread;
        private float maxSpread = 24f;
        private float lineLength = 7f;
        private float lineThickness = 1f;
        private float dotSize = 2f;

        [UxmlAttribute]
        public string Mode {
            get => mode;
            set {
                mode = string.IsNullOrWhiteSpace(value) ? "dot" : value.Trim().ToLowerInvariant();
                Refresh();
            }
        }

        [UxmlAttribute]
        public float Spread {
            get => spread;
            set {
                spread = Mathf.Clamp(value, 0f, maxSpread);
                Refresh();
            }
        }

        [UxmlAttribute]
        public float MaxSpread {
            get => maxSpread;
            set {
                maxSpread = Mathf.Max(0f, value);
                spread = Mathf.Clamp(spread, 0f, maxSpread);
                Refresh();
            }
        }

        [UxmlAttribute]
        public float LineLength {
            get => lineLength;
            set {
                lineLength = Mathf.Max(1f, value);
                Refresh();
            }
        }

        [UxmlAttribute]
        public float LineThickness {
            get => lineThickness;
            set {
                lineThickness = Mathf.Max(1f, value);
                Refresh();
            }
        }

        [UxmlAttribute]
        public float DotSize {
            get => dotSize;
            set {
                dotSize = Mathf.Max(1f, value);
                Refresh();
            }
        }

        public Crosshair() {
            AddToClassList("crosshair");

            style.position = Position.Absolute;
            style.left = new Length(50f, LengthUnit.Percent);
            style.top = new Length(50f, LengthUnit.Percent);

            leftArm = CreateArm();
            rightArm = CreateArm();
            topArm = CreateArm();
            bottomArm = CreateArm();

            dotElement = new VisualElement();
            dotElement.AddToClassList("crosshair__dot");
            dotElement.style.position = Position.Absolute;

            Add(leftArm);
            Add(rightArm);
            Add(topArm);
            Add(bottomArm);
            Add(dotElement);

            pickingMode = PickingMode.Ignore;

            Refresh();
        }

        public void SetMode(string displayMode) {
            mode = string.IsNullOrWhiteSpace(displayMode) ? "dot" : displayMode.Trim().ToLowerInvariant();
            Refresh();
        }

        public void SetSpread(float value, float max) {
            maxSpread = Mathf.Max(0f, max);
            spread = Mathf.Clamp(value, 0f, maxSpread);
            Refresh();
        }

        private static VisualElement CreateArm() {
            VisualElement arm = new VisualElement();
            arm.AddToClassList("crosshair__arm");
            arm.style.position = Position.Absolute;
            return arm;
        }

        private static float Snap(float value) {
            return Mathf.Round(value);
        }

        private static float AlignCenter(float center, float size) {
            return Snap(center - size * 0.5f);
        }

        private void Refresh() {
            float snappedMaxSpread = Mathf.Max(0f, Snap(maxSpread));
            float snappedSpread = Mathf.Clamp(Snap(spread), 0f, snappedMaxSpread);
            float snappedLineLength = Mathf.Max(1f, Snap(lineLength));
            float snappedLineThickness = Mathf.Max(1f, Snap(lineThickness));
            float snappedDotSize = Mathf.Max(1f, Snap(dotSize));

            bool showDot = mode == "dot" || mode == "both";
            bool showCrosshair = mode == "crosshair" || mode == "both";

            float centerGap = showDot && showCrosshair
                ? Mathf.Ceil(snappedDotSize * 0.5f) + snappedSpread
                : snappedSpread;

            float radius = Mathf.Max(centerGap + snappedLineLength, snappedDotSize * 0.5f);
            float size = Snap(radius * 2f);
            float center = size * 0.5f;

            style.width = size;
            style.height = size;
            style.marginLeft = -size * 0.5f;
            style.marginTop = -size * 0.5f;

            dotElement.style.display = showDot ? DisplayStyle.Flex : DisplayStyle.None;
            leftArm.style.display = showCrosshair ? DisplayStyle.Flex : DisplayStyle.None;
            rightArm.style.display = showCrosshair ? DisplayStyle.Flex : DisplayStyle.None;
            topArm.style.display = showCrosshair ? DisplayStyle.Flex : DisplayStyle.None;
            bottomArm.style.display = showCrosshair ? DisplayStyle.Flex : DisplayStyle.None;

            dotElement.style.width = snappedDotSize;
            dotElement.style.height = snappedDotSize;
            dotElement.style.left = AlignCenter(center, snappedDotSize);
            dotElement.style.top = AlignCenter(center, snappedDotSize);

            float horizontalTop = AlignCenter(center, snappedLineThickness);
            float verticalLeft = AlignCenter(center, snappedLineThickness);

            leftArm.style.width = snappedLineLength;
            leftArm.style.height = snappedLineThickness;
            leftArm.style.left = Snap(center - centerGap - snappedLineLength);
            leftArm.style.top = horizontalTop;

            rightArm.style.width = snappedLineLength;
            rightArm.style.height = snappedLineThickness;
            rightArm.style.left = Snap(center + centerGap);
            rightArm.style.top = horizontalTop;

            topArm.style.width = snappedLineThickness;
            topArm.style.height = snappedLineLength;
            topArm.style.left = verticalLeft;
            topArm.style.top = Snap(center - centerGap - snappedLineLength);

            bottomArm.style.width = snappedLineThickness;
            bottomArm.style.height = snappedLineLength;
            bottomArm.style.left = verticalLeft;
            bottomArm.style.top = Snap(center + centerGap);
        }
    }
}
