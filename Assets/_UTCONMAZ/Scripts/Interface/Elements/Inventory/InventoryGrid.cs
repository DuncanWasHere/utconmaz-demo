using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Utconmaz.Items;

namespace Utconmaz.Interface {
    [UxmlElement]
    public partial class InventoryGrid : VisualElement {
        private const float DefaultCellWidth = 48f;
        private const float DefaultCellHeight = 48f;
        private const float DefaultCellGapX = 2f;
        private const float DefaultCellGapY = 2f;

        private readonly VisualElement cellLayerElement;
        private readonly VisualElement itemLayerElement;
        private readonly List<InventoryCellElement> cellElements = new();
        private readonly List<InventoryItemElement> itemElements = new();
        private readonly List<InventoryGridItemViewData> items = new();

        private int capacity = 1;
        private int hoveredCellIndex = -1;
        private float cellWidth = DefaultCellWidth;
        private float cellHeight = DefaultCellHeight;
        private float cellGapX = DefaultCellGapX;
        private float cellGapY = DefaultCellGapY;
        private bool autoFitCells = true;
        private bool layoutRefreshQueued;

        public event Action<InventoryGridItemPointerEvent> ItemPointerDown;
        public event Action<InventoryGridItemPointerEvent> ItemPointerEnter;
        public event Action<InventoryGridItemPointerEvent> ItemPointerLeave;
        public event Action<InventoryGridPointerEvent> GridPointerMove;
        public event Action<InventoryGridPointerEvent> GridPointerUp;
        public event Action<InventoryGridPointerEvent> GridPointerLeave;

        public int Capacity => capacity;
        public IReadOnlyList<InventoryItemElement> ItemElements => itemElements;

        [UxmlAttribute]
        public bool AutoFitCells {
            get => autoFitCells;
            set {
                autoFitCells = value;
                QueueLayoutRefresh();
            }
        }

        public InventoryGrid() {
            AddToClassList("inventory-grid");

            cellLayerElement = new VisualElement();
            cellLayerElement.AddToClassList("inventory-grid__cell-layer");

            itemLayerElement = new VisualElement();
            itemLayerElement.AddToClassList("inventory-grid__item-layer");

            Add(cellLayerElement);
            Add(itemLayerElement);

            RegisterCallback<GeometryChangedEvent>(_ => QueueLayoutRefresh());
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            RegisterCallback<PointerLeaveEvent>(OnPointerLeave);

            SetCapacity(1);
        }

        public void SetInventory(int newCapacity, IReadOnlyList<InventoryGridItemViewData> newItems) {
            SetCapacity(newCapacity);
            SetItems(newItems);
        }

        public void SetCapacity(int newCapacity) {
            capacity = Mathf.Max(1, newCapacity);
            RebuildCells();
            QueueLayoutRefresh();
        }

        public void SetItems(IReadOnlyList<InventoryGridItemViewData> newItems) {
            items.Clear();

            if (newItems != null) {
                for (int i = 0; i < newItems.Count; i++) {
                    items.Add(newItems[i]);
                }
            }

            RebuildItems();
            QueueLayoutRefresh();
        }

        public void SetEntryHeld(int entryIndex, bool held) {
            for (int i = 0; i < itemElements.Count; i++) {
                if (itemElements[i].EntryIndex == entryIndex) {
                    itemElements[i].SetHeld(held);
                    return;
                }
            }
        }

        public void ClearHeldEntries() {
            for (int i = 0; i < itemElements.Count; i++) {
                itemElements[i].SetHeld(false);
            }
        }

        public void SetHeldPreview(int cellIndex, int width, int height, bool valid) {
            ClearHeldPreview();

            if (cellIndex < 0) {
                return;
            }

            Vector2Int origin = CellIndexToPosition(cellIndex);

            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    int targetCell = PositionToCellIndex(new Vector2Int(origin.x + x, origin.y + y));

                    if (targetCell < 0 || targetCell >= cellElements.Count) {
                        continue;
                    }

                    cellElements[targetCell].SetPreview(true, valid);
                }
            }
        }

        public void ClearHeldPreview() {
            for (int i = 0; i < cellElements.Count; i++) {
                cellElements[i].ClearPreview();
            }
        }

        public int GetCellIndexAtPanelPosition(Vector2 panelPosition) {
            VisualElement rootElement = panel != null ? panel.visualTree : null;

            if (rootElement == null) {
                Debug.LogError("InventoryGrid cannot convert panel position because its panel visual tree is null.");
                return -1;
            }

            Vector2 localPosition = rootElement.ChangeCoordinatesTo(this, panelPosition);
            return GetCellIndexAtLocalPosition(localPosition);
        }

        public int GetCellIndexAtLocalPosition(Vector2 localPosition) {
            float pitchX = CellPitchX;
            float pitchY = CellPitchY;

            if (pitchX <= 0f || pitchY <= 0f) {
                return -1;
            }

            int x = Mathf.FloorToInt(localPosition.x / pitchX);
            int y = Mathf.FloorToInt(localPosition.y / pitchY);

            if (x < 0 || x >= InventoryData.RowWidth || y < 0) {
                return -1;
            }

            int cellIndex = PositionToCellIndex(new Vector2Int(x, y));
            return IsValidCell(cellIndex) ? cellIndex : -1;
        }

        public bool CanFootprintFit(int cellIndex, int width, int height) {
            if (!IsValidCell(cellIndex)) {
                return false;
            }

            Vector2Int origin = CellIndexToPosition(cellIndex);

            if (origin.x + width > InventoryData.RowWidth) {
                return false;
            }

            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    int targetCell = PositionToCellIndex(new Vector2Int(origin.x + x, origin.y + y));

                    if (!IsValidCell(targetCell)) {
                        return false;
                    }
                }
            }

            return true;
        }

        public bool IsValidCell(int cellIndex) {
            return cellIndex >= 0 && cellIndex < capacity;
        }

        public Vector2Int CellIndexToPosition(int cellIndex) {
            return new Vector2Int(cellIndex % InventoryData.RowWidth, cellIndex / InventoryData.RowWidth);
        }

        public int PositionToCellIndex(Vector2Int position) {
            return position.y * InventoryData.RowWidth + position.x;
        }

        private int RowCount => Mathf.CeilToInt(capacity / (float)InventoryData.RowWidth);
        private float CellPitchX => cellWidth + cellGapX;
        private float CellPitchY => cellHeight + cellGapY;

        private void RebuildCells() {
            cellLayerElement.Clear();
            cellElements.Clear();
            hoveredCellIndex = -1;

            for (int i = 0; i < capacity; i++) {
                InventoryCellElement cell = new InventoryCellElement {
                    CellIndex = i
                };

                cellLayerElement.Add(cell);
                cellElements.Add(cell);
            }
        }

        private void RebuildItems() {
            itemLayerElement.Clear();
            itemElements.Clear();

            for (int i = 0; i < items.Count; i++) {
                InventoryGridItemViewData item = items[i];

                if (!CanFootprintFit(item.CellIndex, item.Width, item.Height)) {
                    Debug.LogWarning(
                        "InventoryGrid skipped entry " + item.EntryIndex +
                        " because its footprint overflows the inventory grid."
                    );
                    continue;
                }

                InventoryItemElement element = new InventoryItemElement();
                element.SetItem(item);
                element.RegisterCallback<PointerDownEvent>(OnItemPointerDown);
                element.RegisterCallback<PointerEnterEvent>(OnItemPointerEnter);
                element.RegisterCallback<PointerLeaveEvent>(OnItemPointerLeave);

                itemLayerElement.Add(element);
                itemElements.Add(element);
            }
        }

        private void OnItemPointerDown(PointerDownEvent evt) {
            InventoryItemElement itemElement = evt.currentTarget as InventoryItemElement;

            if (itemElement == null) {
                Debug.LogError("InventoryGrid received PointerDownEvent without an InventoryItemElement current target.");
                return;
            }

            ItemPointerDown?.Invoke(new InventoryGridItemPointerEvent(
                itemElement.EntryIndex,
                itemElement.CellIndex,
                evt.position,
                evt.button
            ));
        }

        private void OnItemPointerEnter(PointerEnterEvent evt) {
            InventoryItemElement itemElement = evt.currentTarget as InventoryItemElement;

            if (itemElement == null) {
                Debug.LogError("InventoryGrid received PointerEnterEvent without an InventoryItemElement current target.");
                return;
            }

            itemElement.SetHovered(true);

            ItemPointerEnter?.Invoke(new InventoryGridItemPointerEvent(
                itemElement.EntryIndex,
                itemElement.CellIndex,
                evt.position,
                0
            ));
        }

        private void OnItemPointerLeave(PointerLeaveEvent evt) {
            InventoryItemElement itemElement = evt.currentTarget as InventoryItemElement;

            if (itemElement == null) {
                Debug.LogError("InventoryGrid received PointerLeaveEvent without an InventoryItemElement current target.");
                return;
            }

            itemElement.SetHovered(false);

            ItemPointerLeave?.Invoke(new InventoryGridItemPointerEvent(
                itemElement.EntryIndex,
                itemElement.CellIndex,
                evt.position,
                0
            ));
        }

        private void OnPointerMove(PointerMoveEvent evt) {
            int cellIndex = GetCellIndexAtPanelPosition(evt.position);
            SetHoveredCell(cellIndex);
            GridPointerMove?.Invoke(new InventoryGridPointerEvent(cellIndex, evt.position, 0));
        }

        private void OnPointerUp(PointerUpEvent evt) {
            int cellIndex = GetCellIndexAtPanelPosition(evt.position);
            GridPointerUp?.Invoke(new InventoryGridPointerEvent(cellIndex, evt.position, evt.button));
        }

        private void OnPointerLeave(PointerLeaveEvent evt) {
            SetHoveredCell(-1);
            GridPointerLeave?.Invoke(new InventoryGridPointerEvent(-1, evt.position, 0));
        }

        private void SetHoveredCell(int cellIndex) {
            if (hoveredCellIndex == cellIndex) {
                return;
            }

            if (hoveredCellIndex >= 0 && hoveredCellIndex < cellElements.Count) {
                cellElements[hoveredCellIndex].SetHovered(false);
            }

            hoveredCellIndex = cellIndex;

            if (hoveredCellIndex >= 0 && hoveredCellIndex < cellElements.Count) {
                cellElements[hoveredCellIndex].SetHovered(true);
            }
        }

        private void QueueLayoutRefresh() {
            if (layoutRefreshQueued) {
                return;
            }

            layoutRefreshQueued = true;
            schedule.Execute(RefreshMeasuredLayout);
        }

        private void RefreshMeasuredLayout() {
            layoutRefreshQueued = false;

            MeasureCellStyle();
            ApplyGridSize();
            ApplyCellLayouts();
            ApplyItemLayouts();
        }

        private void MeasureCellStyle() {
            if (cellElements.Count == 0) {
                cellWidth = DefaultCellWidth;
                cellHeight = DefaultCellHeight;
                cellGapX = DefaultCellGapX;
                cellGapY = DefaultCellGapY;
                return;
            }

            InventoryCellElement probe = cellElements[0];

            float measuredGapX = probe.resolvedStyle.marginRight;
            float measuredGapY = probe.resolvedStyle.marginBottom;

            cellGapX = IsUsableMeasurement(measuredGapX) ? measuredGapX : DefaultCellGapX;
            cellGapY = IsUsableMeasurement(measuredGapY) ? measuredGapY : DefaultCellGapY;

            if (autoFitCells && TryMeasureAutoCellSize(out float autoCellSize)) {
                cellWidth = autoCellSize;
                cellHeight = autoCellSize;
                return;
            }

            float measuredWidth = probe.resolvedStyle.width;
            float measuredHeight = probe.resolvedStyle.height;

            cellWidth = IsUsableMeasurement(measuredWidth) && measuredWidth > 0f ? measuredWidth : DefaultCellWidth;
            cellHeight = IsUsableMeasurement(measuredHeight) && measuredHeight > 0f ? measuredHeight : DefaultCellHeight;
        }

        private bool TryMeasureAutoCellSize(out float autoCellSize) {
            autoCellSize = 0f;

            float availableWidth = GetAvailableAutoFitWidth();

            if (!IsUsableMeasurement(availableWidth) || availableWidth <= 0f) {
                return false;
            }

            float horizontalGaps = Mathf.Max(0, InventoryData.RowWidth - 1) * cellGapX;
            float availableCellWidth = availableWidth - horizontalGaps;

            if (availableCellWidth <= 0f) {
                return false;
            }

            autoCellSize = Mathf.Floor(availableCellWidth / InventoryData.RowWidth);
            return autoCellSize > 0f;
        }

        private float GetAvailableAutoFitWidth() {
            ScrollView scrollView = GetFirstAncestorOfType<ScrollView>();

            if (scrollView != null && scrollView.contentViewport != null) {
                float viewportWidth = scrollView.contentViewport.contentRect.width;

                if (IsUsableMeasurement(viewportWidth) && viewportWidth > 0f) {
                    return viewportWidth;
                }
            }

            VisualElement candidate = parent;

            while (candidate != null) {
                float width = candidate.contentRect.width;

                if (IsUsableMeasurement(width) && width > 0f) {
                    return width;
                }

                width = candidate.resolvedStyle.width;

                if (IsUsableMeasurement(width) && width > 0f) {
                    return width;
                }

                candidate = candidate.parent;
            }

            return 0f;
        }

        private static bool IsUsableMeasurement(float value) {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
        }

        private void ApplyGridSize() {
            float width = InventoryData.RowWidth * CellPitchX - cellGapX;
            float height = RowCount * CellPitchY - cellGapY;

            style.width = width;
            style.height = height;

            cellLayerElement.style.width = width;
            cellLayerElement.style.height = height;

            itemLayerElement.style.width = width;
            itemLayerElement.style.height = height;
        }

        private void ApplyCellLayouts() {
            for (int i = 0; i < cellElements.Count; i++) {
                Vector2Int position = CellIndexToPosition(i);

                InventoryCellElement cell = cellElements[i];
                cell.style.position = Position.Absolute;
                cell.style.left = position.x * CellPitchX;
                cell.style.top = position.y * CellPitchY;
                cell.style.width = cellWidth;
                cell.style.height = cellHeight;
            }
        }

        private void ApplyItemLayouts() {
            for (int i = 0; i < itemElements.Count; i++) {
                InventoryItemElement itemElement = itemElements[i];

                Vector2Int position = CellIndexToPosition(itemElement.CellIndex);

                itemElement.style.position = Position.Absolute;
                itemElement.style.left = position.x * CellPitchX;
                itemElement.style.top = position.y * CellPitchY;
                itemElement.style.width = itemElement.WidthInCells * CellPitchX - cellGapX;
                itemElement.style.height = itemElement.HeightInCells * CellPitchY - cellGapY;
            }
        }
    }

    public readonly struct InventoryGridPointerEvent {
        public readonly int CellIndex;
        public readonly Vector2 PanelPosition;
        public readonly int Button;

        public InventoryGridPointerEvent(int cellIndex, Vector2 panelPosition, int button) {
            CellIndex = cellIndex;
            PanelPosition = panelPosition;
            Button = button;
        }
    }

    public readonly struct InventoryGridItemPointerEvent {
        public readonly int EntryIndex;
        public readonly int CellIndex;
        public readonly Vector2 PanelPosition;
        public readonly int Button;

        public InventoryGridItemPointerEvent(int entryIndex, int cellIndex, Vector2 panelPosition, int button) {
            EntryIndex = entryIndex;
            CellIndex = cellIndex;
            PanelPosition = panelPosition;
            Button = button;
        }
    }

    public class InventoryCellElement : VisualElement {
        public int CellIndex { get; set; }

        public InventoryCellElement() {
            AddToClassList("inventory-cell");
        }

        public void SetHovered(bool hovered) {
            EnableInClassList("is-hovered", hovered);
        }

        public void SetPreview(bool active, bool valid) {
            EnableInClassList("is-preview", active);
            EnableInClassList("is-preview-valid", active && valid);
            EnableInClassList("is-preview-invalid", active && !valid);
        }

        public void ClearPreview() {
            RemoveFromClassList("is-preview");
            RemoveFromClassList("is-preview-valid");
            RemoveFromClassList("is-preview-invalid");
        }
    }

    public class InventoryItemElement : VisualElement {
        private readonly VisualElement iconFrameElement;
        private readonly Image iconElement;
        private readonly Label quantityElement;

        public int EntryIndex { get; private set; }
        public int CellIndex { get; private set; }
        public int WidthInCells { get; private set; }
        public int HeightInCells { get; private set; }

        public InventoryItemElement() {
            AddToClassList("inventory-item");

            iconFrameElement = new VisualElement();
            iconFrameElement.AddToClassList("inventory-item__icon-frame");

            iconElement = new Image {
                scaleMode = ScaleMode.ScaleToFit,
                pickingMode = PickingMode.Ignore
            };

            iconElement.AddToClassList("inventory-item__icon");

            quantityElement = new Label();
            quantityElement.AddToClassList("inventory-item__quantity");

            iconFrameElement.Add(iconElement);
            Add(iconFrameElement);
            Add(quantityElement);
        }

        public void SetItem(InventoryGridItemViewData item) {
            EntryIndex = item.EntryIndex;
            CellIndex = item.CellIndex;
            WidthInCells = item.Width;
            HeightInCells = item.Height;

            iconElement.sprite = item.Icon;
            iconElement.style.display = item.Icon != null ? DisplayStyle.Flex : DisplayStyle.None;

            quantityElement.text = item.Quantity > 1 ? item.Quantity.ToString() : string.Empty;
            quantityElement.style.display = item.Quantity > 1 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetHovered(bool hovered) {
            EnableInClassList("is-hovered", hovered);
        }

        public void SetHeld(bool held) {
            EnableInClassList("is-held", held);
        }
    }

    public readonly struct InventoryGridItemViewData {
        public readonly int EntryIndex;
        public readonly int CellIndex;
        public readonly int Width;
        public readonly int Height;
        public readonly int Quantity;
        public readonly Sprite Icon;

        public InventoryGridItemViewData(
            int entryIndex,
            int cellIndex,
            int width,
            int height,
            int quantity,
            Sprite icon
        ) {
            EntryIndex = entryIndex;
            CellIndex = Mathf.Max(0, cellIndex);
            Width = Mathf.Max(1, width);
            Height = Mathf.Max(1, height);
            Quantity = Mathf.Max(1, quantity);
            Icon = icon;
        }
    }
}
