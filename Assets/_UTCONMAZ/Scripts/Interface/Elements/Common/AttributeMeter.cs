using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    [UxmlElement]
    public partial class AttributeMeter : VisualElement {
        private const float UnitsPerSegment = 5f;
        private const float SegmentSpacing = 2f;
        private const float SegmentWidth = 12f;
        private const float MinBarWidth = 96f;
        private const float MaxBarWidth = 184f;

        private readonly VisualElement deviceElement;
        private readonly VisualElement bodyElement;
        private readonly VisualElement leftHardwareElement;
        private readonly VisualElement topScrewElement;
        private readonly VisualElement indicatorElement;
        private readonly VisualElement bottomScrewElement;
        private readonly VisualElement barShellElement;
        private readonly VisualElement segmentsElement;
        private readonly VisualElement rightHardwareElement;
        private readonly VisualElement knobElement;
        private readonly VisualElement knobSlotElement;
        private readonly VisualElement rightScrewElement;
        private readonly List<AttributeMeterSegmentElement> segmentPool = new();

        private float currentValue = 100f;
        private float maxValue = 100f;
        private float previewValue = 100f;

        [UxmlAttribute]
        public float Value {
            get => currentValue;
            set {
                currentValue = Mathf.Max(0f, value);
                Refresh();
            }
        }

        [UxmlAttribute]
        public float MaxValue {
            get => maxValue;
            set {
                maxValue = Mathf.Max(1f, value);
                Refresh();
            }
        }

        [UxmlAttribute]
        public float PreviewValue {
            get => previewValue;
            set {
                previewValue = Mathf.Max(0f, value);
                Refresh();
            }
        }

        public AttributeMeter() {
            AddToClassList("attribute-meter");

            deviceElement = new VisualElement();
            deviceElement.AddToClassList("attribute-meter__device");

            bodyElement = new VisualElement();
            bodyElement.AddToClassList("attribute-meter__body");

            leftHardwareElement = new VisualElement();
            leftHardwareElement.AddToClassList("attribute-meter__left-hardware");

            topScrewElement = new VisualElement();
            topScrewElement.AddToClassList("attribute-meter__screw");

            indicatorElement = new VisualElement();
            indicatorElement.AddToClassList("attribute-meter__indicator");

            bottomScrewElement = new VisualElement();
            bottomScrewElement.AddToClassList("attribute-meter__screw");

            barShellElement = new VisualElement();
            barShellElement.AddToClassList("attribute-meter__bar-shell");

            segmentsElement = new VisualElement();
            segmentsElement.AddToClassList("attribute-meter__segments");

            rightHardwareElement = new VisualElement();
            rightHardwareElement.AddToClassList("attribute-meter__right-hardware");

            knobElement = new VisualElement();
            knobElement.AddToClassList("attribute-meter__knob");

            knobSlotElement = new VisualElement();
            knobSlotElement.AddToClassList("attribute-meter__knob-slot");

            rightScrewElement = new VisualElement();
            rightScrewElement.AddToClassList("attribute-meter__screw");

            knobElement.Add(knobSlotElement);

            leftHardwareElement.Add(topScrewElement);
            leftHardwareElement.Add(indicatorElement);
            leftHardwareElement.Add(bottomScrewElement);

            barShellElement.Add(segmentsElement);

            rightHardwareElement.Add(knobElement);
            rightHardwareElement.Add(rightScrewElement);

            bodyElement.Add(leftHardwareElement);
            bodyElement.Add(barShellElement);
            bodyElement.Add(rightHardwareElement);

            deviceElement.Add(bodyElement);
            Add(deviceElement);

            pickingMode = PickingMode.Ignore;

            Refresh();
        }

        public void SetValue(float value, float max, float preview) {
            currentValue = Mathf.Max(0f, value);
            maxValue = Mathf.Max(1f, max);
            previewValue = Mathf.Max(0f, preview);
            Refresh();
        }

        private void Refresh() {
            float clampedValue = Mathf.Clamp(currentValue, 0f, maxValue);
            float clampedPreview = Mathf.Clamp(previewValue, 0f, maxValue);

            int segmentCount = Mathf.Max(1, Mathf.CeilToInt(maxValue / UnitsPerSegment));
            int currentSegments = ValueToSegments(clampedValue);
            int previewSegments = ValueToSegments(clampedPreview);

            EnsureSegmentPool(segmentCount);

            int lowerBound = Mathf.Min(currentSegments, previewSegments);
            int upperBound = Mathf.Max(currentSegments, previewSegments);

            for (int i = 0; i < segmentPool.Count; i++) {
                bool visible = i < segmentCount;
                segmentPool[i].style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

                if (!visible) {
                    continue;
                }

                if (previewSegments == currentSegments) {
                    segmentPool[i].SetState(i < currentSegments ? AttributeMeterSegmentState.Filled : AttributeMeterSegmentState.Empty);
                    continue;
                }

                if (i < lowerBound) {
                    segmentPool[i].SetState(AttributeMeterSegmentState.Filled);
                    continue;
                }

                if (i < upperBound) {
                    segmentPool[i].SetState(AttributeMeterSegmentState.Preview);
                    continue;
                }

                segmentPool[i].SetState(AttributeMeterSegmentState.Empty);
            }

            float rawBarWidth = segmentCount * SegmentWidth + Mathf.Max(0f, segmentCount - 1) * SegmentSpacing;
            float clampedBarWidth = Mathf.Clamp(rawBarWidth, MinBarWidth, MaxBarWidth);

            barShellElement.style.width = clampedBarWidth;
        }

        private int ValueToSegments(float value) {
            if (value <= 0f) {
                return 0;
            }

            return Mathf.CeilToInt(value / UnitsPerSegment);
        }

        private void EnsureSegmentPool(int count) {
            while (segmentPool.Count < count) {
                AttributeMeterSegmentElement segmentElement = new AttributeMeterSegmentElement();
                segmentPool.Add(segmentElement);
                segmentsElement.Add(segmentElement);
            }

            for (int i = 0; i < segmentPool.Count; i++) {
                segmentPool[i].style.marginRight = i < count - 1 ? SegmentSpacing : 0f;
            }
        }
    }

    public enum AttributeMeterSegmentState {
        Empty,
        Filled,
        Preview
    }

    public class AttributeMeterSegmentElement : VisualElement {
        private AttributeMeterSegmentState state;

        public AttributeMeterSegmentState State {
            get => state;
            set {
                state = value;
                EnableInClassList("is-filled", state == AttributeMeterSegmentState.Filled);
                EnableInClassList("is-preview", state == AttributeMeterSegmentState.Preview);
            }
        }

        public AttributeMeterSegmentElement() {
            AddToClassList("attribute-meter__segment");
            pickingMode = PickingMode.Ignore;
            State = AttributeMeterSegmentState.Empty;
        }

        public void SetState(AttributeMeterSegmentState value) {
            State = value;
        }
    }
}
