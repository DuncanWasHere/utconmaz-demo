using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    [UxmlElement]
    public partial class InteractionPromptStack : VisualElement {
        private readonly VisualElement frameLayer;
        private readonly VisualElement lineLayer;
        private readonly VisualElement frameLabelShellElement;
        private readonly Label frameLabelElement;
        private readonly VisualElement container;
        private readonly List<InteractionPromptRowElement> pooledRows = new();

        private Vector2 panelPosition;
        private Vector2 frameLabelPosition;

        [UxmlAttribute]
        public Vector2 PanelPosition {
            get => panelPosition;
            set {
                panelPosition = value;
                container.style.left = panelPosition.x;
                container.style.top = panelPosition.y;
            }
        }

        [UxmlAttribute]
        public Vector2 FrameLabelPosition {
            get => frameLabelPosition;
            set {
                frameLabelPosition = value;
                frameLabelShellElement.style.left = frameLabelPosition.x;
                frameLabelShellElement.style.top = frameLabelPosition.y;
            }
        }

        public VisualElement FrameLayer => frameLayer;
        public VisualElement LineLayer => lineLayer;
        public VisualElement Container => container;
        public VisualElement FrameLabelShellElement => frameLabelShellElement;
        public Label FrameLabelElement => frameLabelElement;

        public InteractionPromptStack() {
            AddToClassList("prompt-stack");

            frameLayer = new VisualElement();
            frameLayer.AddToClassList("prompt-stack__frame-layer");

            lineLayer = new VisualElement();
            lineLayer.AddToClassList("prompt-stack__line-layer");

            frameLabelShellElement = new VisualElement();
            frameLabelShellElement.AddToClassList("prompt-stack__frame-label-shell");

            frameLabelElement = new Label();
            frameLabelElement.AddToClassList("prompt-stack__frame-label");

            container = new VisualElement();
            container.AddToClassList("prompt-stack__container");

            frameLabelShellElement.Add(frameLabelElement);
            frameLayer.Add(frameLabelShellElement);

            Add(frameLayer);
            Add(lineLayer);
            Add(container);

            pickingMode = PickingMode.Ignore;
            style.display = DisplayStyle.None;

            PanelPosition = Vector2.zero;
            FrameLabelPosition = Vector2.zero;
            ClearFrameLabel();
        }

        public void SetPosition(Vector2 position) {
            PanelPosition = position;
        }

        public void SetFrameLabelPosition(Vector2 position) {
            FrameLabelPosition = position;
        }

        public void SetPrompts(IReadOnlyList<InteractionPromptViewData> prompts) {
            EnsurePool(prompts.Count);

            string targetName = string.Empty;

            for (int i = 0; i < pooledRows.Count; i++) {
                bool visible = i < prompts.Count;
                pooledRows[i].Visible = visible;

                if (!visible) {
                    continue;
                }

                InteractionPromptViewData prompt = prompts[i];
                pooledRows[i].SetPrompt(prompt);

                if (string.IsNullOrWhiteSpace(targetName) && !string.IsNullOrWhiteSpace(prompt.TargetName)) {
                    targetName = prompt.TargetName;
                }
            }

            SetFrameLabel(targetName);
            style.display = prompts.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void ClearPrompts() {
            for (int i = 0; i < pooledRows.Count; i++) {
                pooledRows[i].Visible = false;
            }

            ClearFrameLabel();
            style.display = DisplayStyle.None;
        }

        public void SetFrameLabel(string targetName) {
            bool hasTargetName = !string.IsNullOrWhiteSpace(targetName);

            frameLabelElement.text = hasTargetName ? targetName.Trim().ToUpperInvariant() : string.Empty;
            frameLabelShellElement.style.display = hasTargetName ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void ClearFrameLabel() {
            frameLabelElement.text = string.Empty;
            frameLabelShellElement.style.display = DisplayStyle.None;
        }

        private void EnsurePool(int requiredCount) {
            while (pooledRows.Count < requiredCount) {
                InteractionPromptRowElement row = new InteractionPromptRowElement();
                pooledRows.Add(row);
                container.Add(row);
            }
        }
    }

    public class InteractionPromptRowElement : VisualElement {
        private readonly VisualElement keycapElement;
        private readonly PromptProgressElement progressElement;
        private readonly Label bindingElement;
        private readonly VisualElement labelShellElement;
        private readonly Label labelElement;

        public bool Visible {
            get => visible;
            set {
                visible = value;
                style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        public InteractionPromptRowElement() {
            AddToClassList("prompt-row");

            keycapElement = new VisualElement();
            keycapElement.AddToClassList("prompt-row__keycap");

            progressElement = new PromptProgressElement();
            progressElement.AddToClassList("prompt-row__progress");

            bindingElement = new Label();
            bindingElement.AddToClassList("prompt-row__binding");

            labelShellElement = new VisualElement();
            labelShellElement.AddToClassList("prompt-row__label-shell");

            labelElement = new Label();
            labelElement.AddToClassList("prompt-row__label");

            keycapElement.Add(bindingElement);
            keycapElement.Add(progressElement);
            labelShellElement.Add(labelElement);

            Add(keycapElement);
            Add(labelShellElement);

            pickingMode = PickingMode.Ignore;

            Visible = false;
        }

        public void SetPrompt(InteractionPromptViewData prompt) {
            bindingElement.text = prompt.Binding;
            labelElement.text = prompt.Label;

            progressElement.style.display = prompt.ShowProgress ? DisplayStyle.Flex : DisplayStyle.None;
            progressElement.Progress = prompt.Progress;
        }
    }

    public class PromptProgressElement : VisualElement {
        private static readonly CustomStyleProperty<Color> StrokeColorProperty = new("--prompt-progress-stroke-color");
        private static readonly CustomStyleProperty<Color> FillColorProperty = new("--prompt-progress-fill-color");

        private float progress;
        private Color strokeColor = new(0.9f, 0.9f, 0.9f, 0.8f);
        private Color fillColor = new(0.9f, 0.9f, 0.9f, 0.8f);

        public float Progress {
            get => progress;
            set {
                progress = Mathf.Clamp01(value);
                MarkDirtyRepaint();
            }
        }

        public PromptProgressElement() {
            pickingMode = PickingMode.Ignore;
            RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyleResolved);
            generateVisualContent += OnGenerateVisualContent;
        }

        private void OnCustomStyleResolved(CustomStyleResolvedEvent evt) {
            bool changed = false;

            if (evt.customStyle.TryGetValue(StrokeColorProperty, out Color resolvedStrokeColor)) {
                strokeColor = resolvedStrokeColor;
                changed = true;
            }

            if (evt.customStyle.TryGetValue(FillColorProperty, out Color resolvedFillColor)) {
                fillColor = resolvedFillColor;
                changed = true;
            }

            if (changed) {
                MarkDirtyRepaint();
            }
        }

        private void OnGenerateVisualContent(MeshGenerationContext context) {
            if (progress <= 0f) {
                return;
            }

            Rect rect = contentRect;
            Vector2 center = rect.center;
            float outerRadius = Mathf.Min(rect.width, rect.height) * 0.5f - 1f;
            float fillRadius = Mathf.Max(1f, outerRadius - 2f);

            var painter = context.painter2D;

            painter.fillColor = fillColor;
            painter.BeginPath();
            painter.MoveTo(center);
            painter.Arc(center, fillRadius, -90f, -90f + progress * 360f);
            painter.ClosePath();
            painter.Fill();

            painter.strokeColor = strokeColor;
            painter.lineWidth = 1f;
            painter.BeginPath();
            painter.Arc(center, outerRadius, 0f, 360f);
            painter.Stroke();
        }
    }

    public readonly struct InteractionPromptViewData {
        public readonly string Binding;
        public readonly string Label;
        public readonly string TargetName;
        public readonly float Progress;
        public readonly bool ShowProgress;

        public InteractionPromptViewData(string binding, string label, string targetName, float progress,
            bool showProgress) {
            Binding = binding;
            Label = label;
            TargetName = targetName;
            Progress = Mathf.Clamp01(progress);
            ShowProgress = showProgress;
        }
    }
}
