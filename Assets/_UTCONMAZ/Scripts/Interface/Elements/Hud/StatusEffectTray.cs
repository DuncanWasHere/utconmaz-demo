using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    [UxmlElement]
    public partial class StatusEffectTray : VisualElement {
        private readonly List<StatusEffectElement> pooledElements = new();
        private int iconSize = 20;

        [UxmlAttribute]
        public int IconSize {
            get => iconSize;
            set {
                iconSize = Mathf.Max(8, value);
                RefreshSizes();
            }
        }

        public StatusEffectTray() {
            AddToClassList("status-effect-tray");
            style.display = DisplayStyle.None;
            pickingMode = PickingMode.Ignore;
        }

        public void SetEffects(IReadOnlyList<StatusEffectViewData> effects) {
            EnsurePool(effects.Count);

            for (int i = 0; i < pooledElements.Count; i++) {
                bool visible = i < effects.Count;
                pooledElements[i].Visible = visible;

                if (visible) {
                    pooledElements[i].SetEffect(effects[i]);
                }
            }

            style.display = effects.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void ClearEffects() {
            for (int i = 0; i < pooledElements.Count; i++) {
                pooledElements[i].Visible = false;
            }

            style.display = DisplayStyle.None;
        }

        private void EnsurePool(int requiredCount) {
            while (pooledElements.Count < requiredCount) {
                StatusEffectElement element = new StatusEffectElement();
                element.IconSize = iconSize;
                pooledElements.Add(element);
                Add(element);
            }
        }

        private void RefreshSizes() {
            for (int i = 0; i < pooledElements.Count; i++) {
                pooledElements[i].IconSize = iconSize;
            }
        }
    }

    public class StatusEffectElement : VisualElement {
        private readonly VisualElement iconElement;
        private readonly RadialOverlayElement timerElement;

        private int iconSize = 20;

        public int IconSize {
            get => iconSize;
            set {
                iconSize = Mathf.Max(8, value);
                style.width = iconSize;
                style.height = iconSize;
            }
        }

        public bool Visible {
            get => visible;
            set {
                visible = value;
                style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        public StatusEffectElement() {
            AddToClassList("status-effect");

            iconElement = new VisualElement();
            iconElement.AddToClassList("status-effect__icon");

            timerElement = new RadialOverlayElement(new Color(0.03f, 0.02f, 0.06f, 0.55f));
            timerElement.AddToClassList("status-effect__timer");

            Add(iconElement);
            Add(timerElement);

            pickingMode = PickingMode.Ignore;

            IconSize = 20;
            Visible = false;
        }

        public void SetEffect(StatusEffectViewData effect) {
            tooltip = effect.Tooltip;

            if (effect.Icon != null) {
                iconElement.style.backgroundImage = new StyleBackground(effect.Icon);
            }

            timerElement.Value = 1f - effect.NormalizedTimeRemaining;
        }
    }

    public readonly struct StatusEffectViewData {
        public readonly string Id;
        public readonly string Tooltip;
        public readonly Texture2D Icon;
        public readonly float NormalizedTimeRemaining;

        public StatusEffectViewData(string id, string tooltip, Texture2D icon, float normalizedTimeRemaining) {
            Id = id;
            Tooltip = tooltip;
            Icon = icon;
            NormalizedTimeRemaining = Mathf.Clamp01(normalizedTimeRemaining);
        }
    }

    public class RadialOverlayElement : VisualElement {
        private static readonly CustomStyleProperty<Color> OverlayColorProperty = new("--radial-overlay-color");

        private float value;
        private Color overlayColor;

        public float Value {
            get => value;
            set {
                this.value = Mathf.Clamp01(value);
                MarkDirtyRepaint();
            }
        }

        public RadialOverlayElement(Color overlayColor) {
            this.overlayColor = overlayColor;
            pickingMode = PickingMode.Ignore;
            RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyleResolved);
            generateVisualContent += OnGenerateVisualContent;
        }

        private void OnCustomStyleResolved(CustomStyleResolvedEvent evt) {
            if (!evt.customStyle.TryGetValue(OverlayColorProperty, out Color resolvedOverlayColor)) {
                return;
            }

            overlayColor = resolvedOverlayColor;
            MarkDirtyRepaint();
        }

        private void OnGenerateVisualContent(MeshGenerationContext context) {
            if (value <= 0f) {
                return;
            }

            Rect rect = contentRect;
            Vector2 center = rect.center;
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f;

            var painter = context.painter2D;
            painter.fillColor = overlayColor;
            painter.BeginPath();
            painter.MoveTo(center);
            painter.Arc(center, radius, -90f, -90f + value * 360f);
            painter.ClosePath();
            painter.Fill();
        }
    }
}
