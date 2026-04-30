using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Utconmaz.Items;

namespace Utconmaz.Interface {
    [UxmlElement]
    public partial class EquipmentDiagram : VisualElement {
        private readonly VisualElement statPanelElement;
        private readonly VisualElement previewFrameElement;
        private readonly PaperDoll paperDollElement;
        private readonly EquipmentConnectorLayer connectorLayerElement;
        private readonly VisualElement slotLayerElement;
        private readonly Dictionary<EquipSlot, EquipmentSlotElement> slotElements = new();

        public event Action<EquipmentSlotPointerEvent> SlotPointerDown;
        public event Action<EquipmentSlotPointerEvent> SlotPointerUp;
        public event Action<EquipmentSlotPointerEvent> SlotPointerEnter;
        public event Action<EquipmentSlotPointerEvent> SlotPointerLeave;

        public PaperDoll PaperDollElement => paperDollElement;

        public EquipmentDiagram() {
            AddToClassList("equipment-diagram");

            statPanelElement = new VisualElement();
            statPanelElement.AddToClassList("equipment-diagram__stats");

            previewFrameElement = new VisualElement();
            previewFrameElement.AddToClassList("equipment-diagram__paper-doll-frame");

            paperDollElement = new PaperDoll();
            paperDollElement.AddToClassList("equipment-diagram__paper-doll");

            connectorLayerElement = new EquipmentConnectorLayer(this);
            connectorLayerElement.AddToClassList("equipment-diagram__connector-layer");

            slotLayerElement = new VisualElement();
            slotLayerElement.AddToClassList("equipment-diagram__slot-layer");

            previewFrameElement.Add(paperDollElement);

            Add(statPanelElement);
            Add(previewFrameElement);
            Add(connectorLayerElement);
            Add(slotLayerElement);

            BuildStatSummary();
            BuildSlots();

            RegisterCallback<GeometryChangedEvent>(_ => connectorLayerElement.MarkDirtyRepaint());
        }

        public void SetPaperDollTexture(Texture texture) {
            paperDollElement.SetTexture(texture);
            connectorLayerElement.MarkDirtyRepaint();
        }

        public void ClearPaperDoll() {
            paperDollElement.ClearPreview();
            connectorLayerElement.MarkDirtyRepaint();
        }

        public void SetEquipment(Equipment equipment) {
            ClearSlots();

            if (equipment == null) {
                SetStatSummary("GEAR --", "LOAD --", "COND --");
                return;
            }

            int equippedCount = 0;

            EquipSlot[] slots = (EquipSlot[])Enum.GetValues(typeof(EquipSlot));

            for (int i = 0; i < slots.Length; i++) {
                EquipSlot slot = slots[i];

                if (!equipment.TryGetEquipped(slot, out ItemStack stack) || !stack.IsValid) {
                    ClearSlot(slot);
                    continue;
                }

                equippedCount++;
                SetSlot(slot, stack.item.icon, GetItemTooltip(stack), true);
            }

            SetStatSummary("GEAR " + equippedCount.ToString("00"), "LOAD --", "COND --");
        }

        public void SetSlots(IReadOnlyList<EquipmentSlotViewData> slots) {
            ClearSlots();

            if (slots == null) {
                connectorLayerElement.MarkDirtyRepaint();
                return;
            }

            for (int i = 0; i < slots.Count; i++) {
                EquipmentSlotViewData slot = slots[i];
                SetSlot(slot.Slot, slot.Icon, slot.Tooltip, slot.Filled);
            }

            connectorLayerElement.MarkDirtyRepaint();
        }

        public void ClearSlots() {
            EquipSlot[] slots = (EquipSlot[])Enum.GetValues(typeof(EquipSlot));

            for (int i = 0; i < slots.Length; i++) {
                ClearSlot(slots[i]);
            }

            ClearAllDropStates();
            connectorLayerElement.MarkDirtyRepaint();
        }

        public void SetStatSummary(string lineA, string lineB, string lineC) {
            statPanelElement.Clear();

            AddStatLine(lineA);
            AddStatLine(lineB);
            AddStatLine(lineC);
        }

        public void SetSlot(EquipSlot slot, Sprite icon, string tooltipText, bool filled) {
            EquipmentSlotElement slotElement = GetSlot(slot);
            slotElement.SetItem(icon, tooltipText, filled);
            connectorLayerElement.MarkDirtyRepaint();
        }

        public void ClearSlot(EquipSlot slot) {
            EquipmentSlotElement slotElement = GetSlot(slot);
            slotElement.ClearItem();
            connectorLayerElement.MarkDirtyRepaint();
        }

        public void SetDropState(EquipSlot slot, bool active, bool valid) {
            EquipmentSlotElement slotElement = GetSlot(slot);
            slotElement.SetDropState(active, valid);
        }

        public void ClearDropState(EquipSlot slot) {
            EquipmentSlotElement slotElement = GetSlot(slot);
            slotElement.ClearDropState();
        }

        public void ClearAllDropStates() {
            foreach (KeyValuePair<EquipSlot, EquipmentSlotElement> pair in slotElements) {
                pair.Value.ClearDropState();
            }
        }

        public EquipmentSlotElement GetSlot(EquipSlot slot) {
            if (slotElements.TryGetValue(slot, out EquipmentSlotElement element)) {
                return element;
            }

            throw new InvalidOperationException("EquipmentDiagram is missing slot '" + slot + "'.");
        }

        private void BuildStatSummary() {
            SetStatSummary("GEAR 00", "LOAD --", "COND --");
        }

        private void AddStatLine(string text) {
            Label label = new Label(string.IsNullOrWhiteSpace(text) ? "--" : text);
            label.AddToClassList("equipment-diagram__stat-line");
            statPanelElement.Add(label);
        }

        private void BuildSlots() {
            AddSlot(EquipSlot.Head, "slot-head");
            AddSlot(EquipSlot.Torso, "slot-torso");
            AddSlot(EquipSlot.Legs, "slot-legs");
            AddSlot(EquipSlot.Hands, "slot-hands");
            AddSlot(EquipSlot.Feet, "slot-feet");
            AddSlot(EquipSlot.Hat, "slot-hat");
            AddSlot(EquipSlot.Backpack, "slot-backpack");
            AddSlot(EquipSlot.Item, "slot-item");
        }

        private void AddSlot(EquipSlot slot, string layoutClass) {
            EquipmentSlotElement element = new EquipmentSlotElement {
                Slot = slot
            };

            element.AddToClassList(layoutClass);

            element.RegisterCallback<PointerDownEvent>(OnSlotPointerDown);
            element.RegisterCallback<PointerUpEvent>(OnSlotPointerUp);
            element.RegisterCallback<PointerEnterEvent>(OnSlotPointerEnter);
            element.RegisterCallback<PointerLeaveEvent>(OnSlotPointerLeave);
            element.RegisterCallback<GeometryChangedEvent>(_ => connectorLayerElement.MarkDirtyRepaint());

            slotElements[slot] = element;
            slotLayerElement.Add(element);
        }

        private void OnSlotPointerDown(PointerDownEvent evt) {
            EquipmentSlotElement slotElement = evt.currentTarget as EquipmentSlotElement;

            if (slotElement == null) {
                Debug.LogError("EquipmentDiagram received PointerDownEvent without an EquipmentSlotElement current target.");
                return;
            }

            SlotPointerDown?.Invoke(new EquipmentSlotPointerEvent(slotElement.Slot, evt.position, evt.button));
        }

        private void OnSlotPointerUp(PointerUpEvent evt) {
            EquipmentSlotElement slotElement = evt.currentTarget as EquipmentSlotElement;

            if (slotElement == null) {
                Debug.LogError("EquipmentDiagram received PointerUpEvent without an EquipmentSlotElement current target.");
                return;
            }

            SlotPointerUp?.Invoke(new EquipmentSlotPointerEvent(slotElement.Slot, evt.position, evt.button));
        }

        private void OnSlotPointerEnter(PointerEnterEvent evt) {
            EquipmentSlotElement slotElement = evt.currentTarget as EquipmentSlotElement;

            if (slotElement == null) {
                Debug.LogError("EquipmentDiagram received PointerEnterEvent without an EquipmentSlotElement current target.");
                return;
            }

            SlotPointerEnter?.Invoke(new EquipmentSlotPointerEvent(slotElement.Slot, evt.position, 0));
        }

        private void OnSlotPointerLeave(PointerLeaveEvent evt) {
            EquipmentSlotElement slotElement = evt.currentTarget as EquipmentSlotElement;

            if (slotElement == null) {
                Debug.LogError("EquipmentDiagram received PointerLeaveEvent without an EquipmentSlotElement current target.");
                return;
            }

            SlotPointerLeave?.Invoke(new EquipmentSlotPointerEvent(slotElement.Slot, evt.position, 0));
        }

        private static string GetItemTooltip(ItemStack stack) {
            if (!stack.IsValid || stack.item == null) {
                return string.Empty;
            }

            string itemLabel = !string.IsNullOrWhiteSpace(stack.item.id) ? stack.item.id : stack.item.name;

            if (stack.quantity <= 1) {
                return itemLabel;
            }

            return itemLabel + " x" + stack.quantity;
        }

        private sealed class EquipmentConnectorLayer : VisualElement {
            private static readonly CustomStyleProperty<Color> ConnectorColorProperty = new("--character-equipment-connector-color");

            private readonly EquipmentDiagram owner;
            private Color connectorColor = new(0.84f, 0.86f, 0.81f, 0.72f);

            public EquipmentConnectorLayer(EquipmentDiagram owner) {
                this.owner = owner;
                pickingMode = PickingMode.Ignore;
                RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyleResolved);
                generateVisualContent += OnGenerateVisualContent;
            }

            private void OnCustomStyleResolved(CustomStyleResolvedEvent evt) {
                if (evt.customStyle.TryGetValue(ConnectorColorProperty, out Color resolvedColor)) {
                    connectorColor = resolvedColor;
                    MarkDirtyRepaint();
                }
            }

            private void OnGenerateVisualContent(MeshGenerationContext context) {
                if (owner.paperDollElement == null || owner.slotElements.Count == 0) {
                    return;
                }

                Painter2D painter = context.painter2D;
                painter.lineWidth = 1f;
                painter.strokeColor = connectorColor;

                DrawConnector(painter, EquipSlot.Hat, new Vector2(0.5f, 0.08f));
                DrawConnector(painter, EquipSlot.Head, new Vector2(0.5f, 0.18f));
                DrawConnector(painter, EquipSlot.Torso, new Vector2(0.5f, 0.42f));
                DrawConnector(painter, EquipSlot.Hands, new Vector2(0.36f, 0.48f));
                DrawConnector(painter, EquipSlot.Legs, new Vector2(0.5f, 0.68f));
                DrawConnector(painter, EquipSlot.Feet, new Vector2(0.5f, 0.88f));
                DrawConnector(painter, EquipSlot.Backpack, new Vector2(0.62f, 0.38f));
                DrawConnector(painter, EquipSlot.Item, new Vector2(0.72f, 0.50f));
            }

            private void DrawConnector(Painter2D painter, EquipSlot slot, Vector2 paperDollAnchor) {
                if (!owner.slotElements.TryGetValue(slot, out EquipmentSlotElement slotElement)) {
                    return;
                }

                Rect paperDollWorld = owner.previewFrameElement.worldBound;
                Rect slotWorld = slotElement.worldBound;

                if (paperDollWorld.width <= 0f || paperDollWorld.height <= 0f || slotWorld.width <= 0f || slotWorld.height <= 0f) {
                    return;
                }

                Vector2 startWorld = new Vector2(
                    paperDollWorld.xMin + paperDollWorld.width * paperDollAnchor.x,
                    paperDollWorld.yMin + paperDollWorld.height * paperDollAnchor.y
                );

                Vector2 endWorld = slotWorld.center;

                Vector2 start = this.WorldToLocal(startWorld);
                Vector2 end = this.WorldToLocal(endWorld);

                float elbowX = start.x + Mathf.Sign(end.x - start.x) * 18f;
                Vector2 elbowA = new Vector2(elbowX, start.y);
                Vector2 elbowB = new Vector2(elbowX, end.y);

                painter.BeginPath();
                painter.MoveTo(start);
                painter.LineTo(elbowA);
                painter.LineTo(elbowB);
                painter.LineTo(end);
                painter.Stroke();
            }
        }
    }

    public readonly struct EquipmentSlotViewData {
        public readonly EquipSlot Slot;
        public readonly Sprite Icon;
        public readonly string Tooltip;
        public readonly bool Filled;

        public EquipmentSlotViewData(EquipSlot slot, Sprite icon, string tooltip, bool filled) {
            Slot = slot;
            Icon = icon;
            Tooltip = tooltip;
            Filled = filled;
        }
    }

    public readonly struct EquipmentSlotPointerEvent {
        public readonly EquipSlot Slot;
        public readonly Vector2 PanelPosition;
        public readonly int Button;

        public EquipmentSlotPointerEvent(EquipSlot slot, Vector2 panelPosition, int button) {
            Slot = slot;
            PanelPosition = panelPosition;
            Button = button;
        }
    }

    [UxmlElement]
    public partial class EquipmentSlotElement : VisualElement {
        private readonly VisualElement iconElement;

        private EquipSlot slot;

        [UxmlAttribute]
        public EquipSlot Slot {
            get => slot;
            set {
                RemoveFromClassList("slot-" + slot.ToString().ToLowerInvariant());
                slot = value;
                AddToClassList("slot-" + slot.ToString().ToLowerInvariant());
                tooltip = slot.ToString();
            }
        }

        public bool Filled { get; private set; }

        public EquipmentSlotElement() {
            AddToClassList("equipment-slot");

            iconElement = new VisualElement();
            iconElement.AddToClassList("equipment-slot__icon");

            Add(iconElement);

            Slot = EquipSlot.Head;
            ClearItem();
        }

        public void SetItem(Sprite icon, string tooltipText, bool filled) {
            Filled = filled;
            EnableInClassList("is-filled", filled);
            tooltip = string.IsNullOrWhiteSpace(tooltipText) ? slot.ToString() : tooltipText;

            if (icon == null) {
                iconElement.style.backgroundImage = StyleKeyword.None;
                return;
            }

            iconElement.style.backgroundImage = new StyleBackground(icon);
        }

        public void ClearItem() {
            Filled = false;
            EnableInClassList("is-filled", false);
            iconElement.style.backgroundImage = StyleKeyword.None;
            tooltip = slot.ToString();
        }

        public void SetDropState(bool active, bool valid) {
            EnableInClassList("is-drop-target", active);
            EnableInClassList("is-drop-valid", active && valid);
            EnableInClassList("is-drop-invalid", active && !valid);
        }

        public void ClearDropState() {
            RemoveFromClassList("is-drop-target");
            RemoveFromClassList("is-drop-valid");
            RemoveFromClassList("is-drop-invalid");
        }
    }
}
