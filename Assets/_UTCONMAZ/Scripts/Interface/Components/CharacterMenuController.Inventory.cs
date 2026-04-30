using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Utconmaz.Core;
using Utconmaz.Characters;
using Utconmaz.Items;

namespace Utconmaz.Interface {
    public partial class CharacterMenuController {
        private enum CarrySource {
            None,
            Inventory,
            Equipment
        }

        private InventoryGrid inventoryGrid;
        private EquipmentDiagram equipmentDiagram;
        private VisualElement inventoryHeldLayer;
        private VisualElement inventoryStackSplitPopup;
        private Label inventoryHealthLabel;
        private Label inventoryStaminaLabel;
        private Label inventoryWeightLabel;
        private ItemTooltip itemTooltip;
        private VisualElement carriedGhost;
        private VisualElement characterMenuChrome;
        private int hoveredInventoryEntryIndex = -1;
        private bool hasHoveredEquipmentSlot;
        private EquipSlot hoveredEquipmentSlot;

        private CarrySource carrySource;
        private ItemStack carriedStack;
        private int carriedInventoryEntryIndex = -1;
        private EquipSlot carriedEquipSlot;
        private bool inventoryRefreshQueued;
        private bool suppressDropOnCurrentClick;

        private bool HasCarriedStack => carriedStack.IsValid;

        partial void InitializeInventoryTab() {
            inventoryGrid = root.Q<InventoryGrid>("inventory-grid");
            equipmentDiagram = root.Q<EquipmentDiagram>("equipment-diagram");
            inventoryHeldLayer = root.Q<VisualElement>("inventory-held-layer");
            inventoryStackSplitPopup = root.Q<VisualElement>("inventory-stack-split-popup");
            inventoryHealthLabel = root.Q<Label>("inventory-health-label");
            inventoryStaminaLabel = root.Q<Label>("inventory-stamina-label");
            inventoryWeightLabel = root.Q<Label>("inventory-weight-label");
            itemTooltip = root.Q<ItemTooltip>("inventory-item-info-pane");
            characterMenuChrome = root.Q<VisualElement>(className: "character-menu__chrome");

            inventoryHeldLayer.pickingMode = PickingMode.Ignore;
            inventoryStackSplitPopup.pickingMode = PickingMode.Position;
            itemTooltip.pickingMode = PickingMode.Ignore;
            itemTooltip.Hide();

            carriedGhost = new VisualElement();
            carriedGhost.AddToClassList("inventory-carried-ghost");
            carriedGhost.pickingMode = PickingMode.Ignore;
            carriedGhost.style.position = Position.Absolute;
            carriedGhost.style.display = DisplayStyle.None;
            inventoryHeldLayer.Add(carriedGhost);

            inventoryGrid.ItemPointerDown += OnInventoryItemPointerDown;
            inventoryGrid.ItemPointerEnter += OnInventoryItemPointerEnter;
            inventoryGrid.ItemPointerLeave += OnInventoryItemPointerLeave;
            inventoryGrid.GridPointerMove += OnInventoryGridPointerMove;
            inventoryGrid.GridPointerUp += OnInventoryGridPointerUp;
            inventoryGrid.GridPointerLeave += OnInventoryGridPointerLeave;

            equipmentDiagram.SlotPointerDown += OnEquipmentSlotPointerDown;
            equipmentDiagram.SlotPointerUp += OnEquipmentSlotPointerUp;
            equipmentDiagram.SlotPointerEnter += OnEquipmentSlotPointerEnter;
            equipmentDiagram.SlotPointerLeave += OnEquipmentSlotPointerLeave;

            root.RegisterCallback<PointerMoveEvent>(OnInventoryRootPointerMove);
            root.RegisterCallback<PointerUpEvent>(OnInventoryRootPointerUp);
            root.RegisterCallback<KeyDownEvent>(OnInventoryKeyDown);

            if (inventory != null) {
                inventory.Changed += QueueInventoryRefresh;
            }

            if (equipment != null) {
                equipment.Changed += QueueInventoryRefresh;
            }

            if (actorStats != null) {
                actorStats.StatsChanged += QueueInventoryRefresh;
            }

            RefreshInventoryTab();
            RebuildCharacterPreview();
        }

        partial void UpdateInventoryTab() {
            HandleInventoryDropInput();

            if (!inventoryRefreshQueued) {
                return;
            }

            inventoryRefreshQueued = false;
            RefreshInventoryTab();
        }

        partial void CleanUpInventoryTab() {
            ReturnCarriedStack();

            if (inventoryGrid != null) {
                inventoryGrid.ItemPointerDown -= OnInventoryItemPointerDown;
                inventoryGrid.ItemPointerEnter -= OnInventoryItemPointerEnter;
                inventoryGrid.ItemPointerLeave -= OnInventoryItemPointerLeave;
                inventoryGrid.GridPointerMove -= OnInventoryGridPointerMove;
                inventoryGrid.GridPointerUp -= OnInventoryGridPointerUp;
                inventoryGrid.GridPointerLeave -= OnInventoryGridPointerLeave;
            }

            if (equipmentDiagram != null) {
                equipmentDiagram.SlotPointerDown -= OnEquipmentSlotPointerDown;
                equipmentDiagram.SlotPointerUp -= OnEquipmentSlotPointerUp;
                equipmentDiagram.SlotPointerEnter -= OnEquipmentSlotPointerEnter;
                equipmentDiagram.SlotPointerLeave -= OnEquipmentSlotPointerLeave;
            }

            if (root != null) {
                root.UnregisterCallback<PointerMoveEvent>(OnInventoryRootPointerMove);
                root.UnregisterCallback<PointerUpEvent>(OnInventoryRootPointerUp);
                root.UnregisterCallback<KeyDownEvent>(OnInventoryKeyDown);
            }

            if (inventory != null) {
                inventory.Changed -= QueueInventoryRefresh;
            }

            if (equipment != null) {
                equipment.Changed -= QueueInventoryRefresh;
            }

            if (actorStats != null) {
                actorStats.StatsChanged -= QueueInventoryRefresh;
            }

            if (carriedGhost != null && carriedGhost.parent != null) {
                carriedGhost.RemoveFromHierarchy();
            }

            itemTooltip?.Hide();

            inventoryGrid = null;
            equipmentDiagram = null;
            inventoryHeldLayer = null;
            inventoryStackSplitPopup = null;
            inventoryHealthLabel = null;
            inventoryStaminaLabel = null;
            inventoryWeightLabel = null;
            itemTooltip = null;
            carriedGhost = null;
            characterMenuChrome = null;
            hoveredInventoryEntryIndex = -1;
            hasHoveredEquipmentSlot = false;
            hoveredEquipmentSlot = default;

            carrySource = CarrySource.None;
            carriedStack = default;
            carriedInventoryEntryIndex = -1;
            carriedEquipSlot = default;
            inventoryRefreshQueued = false;
            suppressDropOnCurrentClick = false;
        }

        private void QueueInventoryRefresh() {
            inventoryRefreshQueued = true;
        }

        private void RefreshInventoryTab() {
            RefreshInventoryGrid();
            RefreshEquipmentDiagram();
            RefreshPlayerStatsReadout();
        }

        private void RefreshInventoryGrid() {
            if (inventoryGrid == null || inventory == null || inventory.InventoryData == null) {
                return;
            }

            InventoryData inventoryData = inventory.InventoryData;
            IReadOnlyList<InventoryEntry> entries = inventoryData.Entries;
            List<InventoryGridItemViewData> viewItems = new(entries.Count);

            for (int i = 0; i < entries.Count; i++) {
                InventoryEntry entry = entries[i];

                if (entry == null || !entry.stack.IsValid) {
                    continue;
                }

                ItemStack stack = entry.stack;
                Item item = stack.item;

                viewItems.Add(new InventoryGridItemViewData(
                    i,
                    entry.cellIndex,
                    entry.Width,
                    entry.Height,
                    GetInventoryCounterValue(stack),
                    item.icon
                ));
            }

            inventoryGrid.SetInventory(inventoryData.Capacity, viewItems);
            inventoryGrid.ClearHeldEntries();

            if (carrySource == CarrySource.Inventory && carriedInventoryEntryIndex >= 0) {
                inventoryGrid.SetEntryHeld(carriedInventoryEntryIndex, true);
            }
        }

        private void RefreshEquipmentDiagram() {
            if (equipmentDiagram == null) {
                return;
            }

            equipmentDiagram.ClearSlots();

            if (equipment == null) {
                equipmentDiagram.SetStatSummary(string.Empty, string.Empty, string.Empty);
                return;
            }

            List<EquipmentSlotViewData> slots = new();
            EquipSlot[] equipSlots = (EquipSlot[])Enum.GetValues(typeof(EquipSlot));

            for (int i = 0; i < equipSlots.Length; i++) {
                EquipSlot slot = equipSlots[i];

                if (!equipment.TryGetEquipped(slot, out ItemStack stack) || !stack.IsValid) {
                    slots.Add(new EquipmentSlotViewData(slot, null, string.Empty, false));
                    continue;
                }

                slots.Add(new EquipmentSlotViewData(slot, stack.item.icon, GetEquipmentSlotTooltip(stack), true));
            }

            equipmentDiagram.SetSlots(slots);
            equipmentDiagram.SetStatSummary(string.Empty, string.Empty, string.Empty);
        }

        private void RefreshPlayerStatsReadout() {
            inventoryHealthLabel.text = GetHealthLine();
            inventoryStaminaLabel.text = GetStaminaLine();

            float currentWeight = GetInventoryWeight();
            float maxWeight = GetMaxCarryWeight();
            bool hasMaxWeight = maxWeight > 0f;
            bool overweight = hasMaxWeight && currentWeight > maxWeight;
            bool atCapacity = hasMaxWeight && Mathf.Approximately(currentWeight, maxWeight);

            inventoryWeightLabel.text = GetInventoryWeightLine();
            inventoryWeightLabel.EnableInClassList("is-overweight", overweight);
            inventoryWeightLabel.EnableInClassList("is-at-capacity", atCapacity && !overweight);
        }

        private string GetHealthLine() {
            if (actorStats == null) {
                return "HP -- / --";
            }

            int current = Mathf.RoundToInt(actorStats.GetValue(StatId.Health));
            int max = Mathf.RoundToInt(actorStats.GetValue(StatId.MaxHealth));

            return "HP " + current + " / " + max;
        }

        private string GetStaminaLine() {
            if (actorStats == null) {
                return "ST -- / --";
            }

            int current = Mathf.RoundToInt(actorStats.GetValue(StatId.Stamina));
            int max = Mathf.RoundToInt(actorStats.GetValue(StatId.MaxStamina));

            return "ST " + current + " / " + max;
        }

        private string GetInventoryWeightLine() {
            float currentWeight = GetInventoryWeight();
            float maxWeight = GetMaxCarryWeight();

            if (maxWeight <= 0f) {
                return "WT " + FormatWeight(currentWeight) + " / --";
            }

            return "WT " + FormatWeight(currentWeight) + " / " + FormatWeight(maxWeight);
        }

        private float GetInventoryWeight() {
            float weight = 0f;

            if (inventory != null && inventory.InventoryData != null) {
                IReadOnlyList<InventoryEntry> entries = inventory.InventoryData.Entries;

                for (int i = 0; i < entries.Count; i++) {
                    InventoryEntry entry = entries[i];

                    if (entry == null || !entry.stack.IsValid) {
                        continue;
                    }

                    weight += GetStackWeight(entry.stack);
                }
            }

            if (equipment != null) {
                EquipSlot[] equipSlots = (EquipSlot[])Enum.GetValues(typeof(EquipSlot));

                for (int i = 0; i < equipSlots.Length; i++) {
                    if (!equipment.TryGetEquipped(equipSlots[i], out ItemStack stack) || !stack.IsValid) {
                        continue;
                    }

                    weight += GetStackWeight(stack);
                }
            }

            return weight;
        }

        private float GetMaxCarryWeight() {
            if (actorStats == null) {
                return 0f;
            }

            return actorStats.GetValue(StatId.MaxCarryWeight);
        }

        private void OnInventoryItemPointerDown(InventoryGridItemPointerEvent pointerEvent) {
            if (pointerEvent.Button != 0 || HasCarriedStack) {
                return;
            }

            if (IsShiftHeld()) {
                ShiftEquipInventoryEntry(pointerEvent.EntryIndex);
                return;
            }

            StartCarryingInventoryEntry(pointerEvent.EntryIndex, pointerEvent.PanelPosition);
        }

        private void OnInventoryItemPointerEnter(InventoryGridItemPointerEvent pointerEvent) {
            hoveredInventoryEntryIndex = pointerEvent.EntryIndex;
            hasHoveredEquipmentSlot = false;

            if (itemTooltip == null || HasCarriedStack) {
                return;
            }

            if (!TryGetInventoryStack(pointerEvent.EntryIndex, out ItemStack stack)) {
                itemTooltip.Hide();
                return;
            }

            itemTooltip.SetItem(stack);
            itemTooltip.SetPosition(pointerEvent.PanelPosition);
        }

        private void OnInventoryItemPointerLeave(InventoryGridItemPointerEvent pointerEvent) {
            if (hoveredInventoryEntryIndex == pointerEvent.EntryIndex) {
                hoveredInventoryEntryIndex = -1;
            }

            itemTooltip?.Hide();
        }

        private void OnInventoryGridPointerMove(InventoryGridPointerEvent pointerEvent) {
            if (itemTooltip != null && !HasCarriedStack) {
                itemTooltip.SetPosition(pointerEvent.PanelPosition);
            }

            if (!HasCarriedStack) {
                return;
            }

            itemTooltip?.Hide();
            MoveCarriedGhost(pointerEvent.PanelPosition);
            UpdateInventoryPlacementPreview(pointerEvent.CellIndex);
        }

        private void OnInventoryGridPointerUp(InventoryGridPointerEvent pointerEvent) {
            if (pointerEvent.Button != 0 || !HasCarriedStack) {
                return;
            }

            if (suppressDropOnCurrentClick) {
                suppressDropOnCurrentClick = false;
                return;
            }

            TryDropCarriedStackOnInventory(pointerEvent.CellIndex);
        }

        private void OnInventoryGridPointerLeave(InventoryGridPointerEvent pointerEvent) {
            hoveredInventoryEntryIndex = -1;
            itemTooltip?.Hide();

            if (!HasCarriedStack || inventoryGrid == null) {
                return;
            }

            inventoryGrid.ClearHeldPreview();
        }

        private void OnEquipmentSlotPointerDown(EquipmentSlotPointerEvent pointerEvent) {
            if (pointerEvent.Button != 0 || HasCarriedStack) {
                return;
            }

            if (IsShiftHeld()) {
                ShiftUnequipEquipmentSlot(pointerEvent.Slot);
                return;
            }

            StartCarryingEquipmentSlot(pointerEvent.Slot, pointerEvent.PanelPosition);
        }

        private void OnEquipmentSlotPointerUp(EquipmentSlotPointerEvent pointerEvent) {
            if (pointerEvent.Button != 0 || !HasCarriedStack) {
                return;
            }

            if (suppressDropOnCurrentClick) {
                suppressDropOnCurrentClick = false;
                return;
            }

            TryDropCarriedStackOnEquipment(pointerEvent.Slot);
        }

        private void OnEquipmentSlotPointerEnter(EquipmentSlotPointerEvent pointerEvent) {
            hoveredInventoryEntryIndex = -1;
            hasHoveredEquipmentSlot = true;
            hoveredEquipmentSlot = pointerEvent.Slot;

            if (HasCarriedStack) {
                if (equipmentDiagram != null) {
                    equipmentDiagram.SetDropState(pointerEvent.Slot, true, CanEquipCarriedStack(pointerEvent.Slot));
                }

                return;
            }

            if (itemTooltip == null || equipment == null) {
                return;
            }

            if (!equipment.TryGetEquipped(pointerEvent.Slot, out ItemStack stack) || !stack.IsValid) {
                itemTooltip.Hide();
                return;
            }

            itemTooltip.SetItem(stack);
            itemTooltip.SetPosition(pointerEvent.PanelPosition);
        }

        private void OnEquipmentSlotPointerLeave(EquipmentSlotPointerEvent pointerEvent) {
            if (hasHoveredEquipmentSlot && hoveredEquipmentSlot == pointerEvent.Slot) {
                hasHoveredEquipmentSlot = false;
                hoveredEquipmentSlot = default;
            }

            itemTooltip?.Hide();

            if (equipmentDiagram == null) {
                return;
            }

            equipmentDiagram.ClearDropState(pointerEvent.Slot);
        }

        private void OnInventoryRootPointerMove(PointerMoveEvent evt) {
            if (itemTooltip != null && !HasCarriedStack) {
                itemTooltip.SetPosition(evt.position);
            }

            if (!HasCarriedStack) {
                return;
            }

            itemTooltip?.Hide();
            MoveCarriedGhost(evt.position);
        }

        private void OnInventoryRootPointerUp(PointerUpEvent evt) {
            if (evt.button != 0 || !HasCarriedStack) {
                return;
            }

            if (suppressDropOnCurrentClick) {
                suppressDropOnCurrentClick = false;
                evt.StopPropagation();
                return;
            }

            if (IsPanelPositionInsideElement(inventoryGrid, evt.position) ||
                IsPanelPositionInsideElement(equipmentDiagram, evt.position)) {
                return;
            }

            if (!IsPanelPositionInsideElement(characterMenuChrome, evt.position)) {
                DropCarriedStackToWorld();
                evt.StopPropagation();
                return;
            }

            ReturnCarriedStack();
            evt.StopPropagation();
        }

        private void OnInventoryKeyDown(KeyDownEvent evt) {
            if (evt.keyCode == KeyCode.Escape && HasCarriedStack) {
                ReturnCarriedStack();
                evt.StopPropagation();
                return;
            }

            if (Controls.dropItemAction.WasPressedThisFrame()) {
                HandleInventoryDropInput();
                evt.StopPropagation();
            }
        }

        private void StartCarryingInventoryEntry(int entryIndex, Vector2 panelPosition) {
            if (!TryGetInventoryStack(entryIndex, out ItemStack stack)) {
                Debug.LogError($"CharacterMenuController: Cannot carry inventory entry {entryIndex} because the entry is invalid.", this);
                return;
            }

            carrySource = CarrySource.Inventory;
            carriedStack = stack;
            carriedInventoryEntryIndex = entryIndex;
            carriedEquipSlot = default;
            suppressDropOnCurrentClick = true;

            inventoryGrid.SetEntryHeld(entryIndex, true);
            itemTooltip?.Hide();
            ShowCarriedGhost(carriedStack, panelPosition);
            UpdateInventoryPlacementPreview(GetInventoryEntryCellIndex(entryIndex));
            RefreshPlayerStatsReadout();
        }

        private void StartCarryingEquipmentSlot(EquipSlot slot, Vector2 panelPosition) {
            if (equipment == null) {
                Debug.LogError("CharacterMenuController: Cannot carry equipment slot because Equipment is missing.", this);
                return;
            }

            if (!equipment.TryGetEquipped(slot, out ItemStack stack) || !stack.IsValid) {
                return;
            }

            ItemStack? removedStack = equipment.Unequip(slot);

            if (!removedStack.HasValue || !removedStack.Value.IsValid) {
                Debug.LogError($"CharacterMenuController: Equipment slot '{slot}' reported an item but Unequip returned nothing.", this);
                return;
            }

            carrySource = CarrySource.Equipment;
            carriedStack = removedStack.Value;
            carriedInventoryEntryIndex = -1;
            carriedEquipSlot = slot;
            suppressDropOnCurrentClick = true;

            itemTooltip?.Hide();
            ShowCarriedGhost(carriedStack, panelPosition);
            RefreshInventoryTab();
            RebuildCharacterPreview();
        }

        private void TryDropCarriedStackOnInventory(int cellIndex) {
            if (cellIndex < 0) {
                ReturnCarriedStack();
                return;
            }

            if (carrySource == CarrySource.Inventory) {
                if (!CanPlaceCarriedInventoryEntry(cellIndex)) {
                    ReturnCarriedStack();
                    return;
                }

                bool placed = inventory.InventoryData.TryPlaceEntry(carriedInventoryEntryIndex, cellIndex, false);

                if (!placed) {
                    Debug.LogWarning($"CharacterMenuController: Inventory entry {carriedInventoryEntryIndex} failed placement at cell {cellIndex}.", this);
                    ReturnCarriedStack();
                    return;
                }

                MarkInventoryChangedWithoutRepacking();
                ClearCarriedStack();
                RefreshInventoryTab();
                return;
            }

            if (carrySource == CarrySource.Equipment) {
                if (!inventory.TryAddAt(carriedStack, cellIndex)) {
                    Debug.LogWarning(
                        $"CharacterMenuController: Could not place equipped item '{carriedStack.item.name}' at inventory cell {cellIndex}. Returning it to slot '{carriedEquipSlot}'.",
                        this);
                    ReturnCarriedStack();
                    return;
                }

                ClearCarriedStack();
                RefreshInventoryTab();
                RebuildCharacterPreview();
                return;
            }

            ReturnCarriedStack();
        }

        private void TryDropCarriedStackOnEquipment(EquipSlot slot) {
            if (!CanEquipCarriedStack(slot)) {
                ReturnCarriedStack();
                return;
            }

            ItemStack? displacedStack = equipment.Equip(slot, carriedStack);

            if (displacedStack.HasValue && displacedStack.Value.IsValid) {
                if (carrySource == CarrySource.Inventory) {
                    int added = inventory.Add(displacedStack.Value);

                    if (added < displacedStack.Value.quantity) {
                        Debug.LogWarning($"CharacterMenuController: Inventory only accepted {added} of {displacedStack.Value.quantity} displaced item(s).", this);
                    }
                } else if (carrySource == CarrySource.Equipment) {
                    equipment.Equip(carriedEquipSlot, displacedStack.Value);
                }
            }

            if (carrySource == CarrySource.Inventory) {
                inventory.RemoveAt(carriedInventoryEntryIndex);
            }

            ClearCarriedStack();
            RefreshInventoryTab();
            RebuildCharacterPreview();
        }

        private void ShiftEquipInventoryEntry(int entryIndex) {
            if (!TryGetInventoryStack(entryIndex, out ItemStack stack)) {
                Debug.LogError($"CharacterMenuController: Cannot shift-equip inventory entry {entryIndex} because it is invalid.", this);
                return;
            }

            EquipSlot targetSlot = GetDesignatedEquipSlot(stack);

            if (!CanEquipStackToSlot(stack, targetSlot)) {
                return;
            }

            ItemStack? displacedStack = equipment.Equip(targetSlot, stack);

            if (displacedStack.HasValue && displacedStack.Value.IsValid) {
                int added = inventory.Add(displacedStack.Value);

                if (added < displacedStack.Value.quantity) {
                    Debug.LogWarning($"CharacterMenuController: Inventory only accepted {added} of {displacedStack.Value.quantity} displaced item(s).", this);
                }
            }

            inventory.RemoveAt(entryIndex);
            itemTooltip?.Hide();

            RefreshInventoryTab();
            RebuildCharacterPreview();
        }

        private void ShiftUnequipEquipmentSlot(EquipSlot slot) {
            if (equipment == null || inventory == null) {
                Debug.LogError("CharacterMenuController: Cannot shift-unequip because Equipment or Inventory is missing.", this);
                return;
            }

            if (!equipment.TryGetEquipped(slot, out ItemStack stack) || !stack.IsValid) {
                return;
            }

            ItemStack? removedStack = equipment.Unequip(slot);

            if (!removedStack.HasValue || !removedStack.Value.IsValid) {
                Debug.LogError($"CharacterMenuController: Equipment slot '{slot}' reported an item but Unequip returned nothing.", this);
                return;
            }

            if (!inventory.TryAddToFirstAvailable(removedStack.Value)) {
                equipment.Equip(slot, removedStack.Value);
                Debug.LogWarning(
                    $"CharacterMenuController: Could not shift-unequip '{removedStack.Value.item.name}' because the inventory has no available space.",
                    this);
                RefreshInventoryTab();
                return;
            }

            itemTooltip?.Hide();

            RefreshInventoryTab();
            RebuildCharacterPreview();
        }

        private void ReturnCarriedStack() {
            if (!HasCarriedStack) {
                ClearCarriedStack();
                RefreshInventoryTab();
                return;
            }

            if (carrySource == CarrySource.Inventory) {
                ClearCarriedStack();
                RefreshInventoryTab();
                return;
            }

            if (carrySource == CarrySource.Equipment) {
                equipment.Equip(carriedEquipSlot, carriedStack);
                ClearCarriedStack();
                RefreshInventoryTab();
                RebuildCharacterPreview();
                return;
            }

            ClearCarriedStack();
            RefreshInventoryTab();
        }

        private void ClearCarriedStack() {
            carrySource = CarrySource.None;
            carriedStack = default;
            carriedInventoryEntryIndex = -1;
            carriedEquipSlot = default;
            suppressDropOnCurrentClick = false;

            itemTooltip?.Hide();
            HideCarriedGhost();

            if (inventoryGrid != null) {
                inventoryGrid.ClearHeldEntries();
                inventoryGrid.ClearHeldPreview();
            }

            if (equipmentDiagram != null) {
                equipmentDiagram.ClearAllDropStates();
            }
        }

        private void ShowCarriedGhost(ItemStack stack, Vector2 panelPosition) {
            if (carriedGhost == null || stack.item == null) {
                return;
            }

            carriedGhost.style.backgroundImage = StyleKeyword.None;

            if (stack.item.icon != null) {
                carriedGhost.style.backgroundImage = new StyleBackground(stack.item.icon);
            }

            carriedGhost.style.display = DisplayStyle.Flex;
            MoveCarriedGhost(panelPosition);
        }

        private void MoveCarriedGhost(Vector2 panelPosition) {
            if (carriedGhost == null || !HasCarriedStack || inventoryHeldLayer == null) {
                return;
            }

            VisualElement rootElement = root != null ? root : inventoryHeldLayer.panel?.visualTree;

            if (rootElement == null) {
                Debug.LogError("CharacterMenuController: Cannot move carried inventory ghost because the panel visual tree is null.", this);
                return;
            }

            Vector2 localPosition = rootElement.ChangeCoordinatesTo(inventoryHeldLayer, panelPosition);
            carriedGhost.style.left = localPosition.x - 24f;
            carriedGhost.style.top = localPosition.y - 24f;
        }

        private void HideCarriedGhost() {
            if (carriedGhost == null) {
                return;
            }

            carriedGhost.style.display = DisplayStyle.None;
            carriedGhost.style.backgroundImage = StyleKeyword.None;
        }

        private void UpdateInventoryPlacementPreview(int cellIndex) {
            if (inventoryGrid == null || !HasCarriedStack || carriedStack.item == null) {
                return;
            }

            if (cellIndex < 0) {
                inventoryGrid.ClearHeldPreview();
                return;
            }

            int width = Mathf.Max(1, carriedStack.item.inventoryWidth);
            int height = Mathf.Max(1, carriedStack.item.inventoryHeight);
            bool valid = CanPlaceCarriedInventoryEntry(cellIndex);

            inventoryGrid.SetHeldPreview(cellIndex, width, height, valid);
        }

        private bool CanPlaceCarriedInventoryEntry(int cellIndex) {
            if (inventory == null || inventory.InventoryData == null || !HasCarriedStack || carriedStack.item == null) {
                return false;
            }

            if (!inventory.InventoryData.IsValidCell(cellIndex)) {
                return false;
            }

            int width = Mathf.Max(1, carriedStack.item.inventoryWidth);
            int height = Mathf.Max(1, carriedStack.item.inventoryHeight);
            Vector2Int origin = inventory.InventoryData.CellIndexToPosition(cellIndex);

            if (origin.x + width > InventoryData.RowWidth) {
                return false;
            }

            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    int targetCell = inventory.InventoryData.PositionToCellIndex(new Vector2Int(origin.x + x, origin.y + y));

                    if (!inventory.InventoryData.IsValidCell(targetCell)) {
                        return false;
                    }
                }
            }

            RectInt carriedRect = new(origin.x, origin.y, width, height);
            IReadOnlyList<InventoryEntry> entries = inventory.InventoryData.Entries;

            for (int i = 0; i < entries.Count; i++) {
                if (i == carriedInventoryEntryIndex) {
                    continue;
                }

                InventoryEntry entry = entries[i];

                if (entry == null || !entry.stack.IsValid) {
                    continue;
                }

                if (carriedRect.Overlaps(entry.GetRect())) {
                    return false;
                }
            }

            return true;
        }

        private bool CanEquipCarriedStack(EquipSlot slot) {
            return CanEquipStackToSlot(carriedStack, slot);
        }

        private bool CanEquipStackToSlot(ItemStack stack, EquipSlot slot) {
            if (equipment == null || !stack.IsValid || stack.item == null) {
                return false;
            }

            if (slot == EquipSlot.Item) {
                return true;
            }

            return stack.item is ApparelItem apparelItem && apparelItem.equipSlot == slot;
        }

        private EquipSlot GetDesignatedEquipSlot(ItemStack stack) {
            if (!stack.IsValid || stack.item == null) {
                return EquipSlot.Item;
            }

            if (stack.item is ApparelItem apparelItem) {
                return apparelItem.equipSlot;
            }

            return EquipSlot.Item;
        }

        private bool TryGetInventoryStack(int entryIndex, out ItemStack stack) {
            stack = default;

            if (inventory == null || inventory.InventoryData == null) {
                return false;
            }

            IReadOnlyList<InventoryEntry> entries = inventory.InventoryData.Entries;

            if (entryIndex < 0 || entryIndex >= entries.Count) {
                return false;
            }

            InventoryEntry entry = entries[entryIndex];

            if (entry == null || !entry.stack.IsValid) {
                return false;
            }

            stack = entry.stack;
            return true;
        }

        private int GetInventoryEntryCellIndex(int entryIndex) {
            if (inventory == null || inventory.InventoryData == null) {
                return -1;
            }

            IReadOnlyList<InventoryEntry> entries = inventory.InventoryData.Entries;

            if (entryIndex < 0 || entryIndex >= entries.Count) {
                return -1;
            }

            InventoryEntry entry = entries[entryIndex];
            return entry != null ? entry.cellIndex : -1;
        }

        private bool IsPanelPositionInsideElement(VisualElement element, Vector2 panelPosition) {
            if (element == null || root == null) {
                return false;
            }

            Vector2 localPosition = root.ChangeCoordinatesTo(element, panelPosition);
            return element.contentRect.Contains(localPosition);
        }

        private void MarkInventoryChangedWithoutRepacking() {
            inventory.SetCapacity(inventory.InventoryData.Capacity, false);
        }

        private static float GetStackWeight(ItemStack stack) {
            if (!stack.IsValid || stack.item == null) {
                return 0f;
            }

            return stack.item.weight * Mathf.Max(1, stack.quantity);
        }

        private static string FormatWeight(float value) {
            if (value >= 100f) {
                return Mathf.RoundToInt(value).ToString();
            }

            return value.ToString("0.0");
        }

        private static bool IsShiftHeld() {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        }

        private void HandleInventoryDropInput() {
            if (Controls.dropItemAction == null || !Controls.dropItemAction.WasPressedThisFrame()) {
                return;
            }

            if (HasCarriedStack) {
                DropOneFromCarriedStack();
                return;
            }

            if (hoveredInventoryEntryIndex >= 0) {
                DropOneFromInventoryEntry(hoveredInventoryEntryIndex);
                return;
            }

            if (hasHoveredEquipmentSlot) {
                DropEquipmentSlotToWorld(hoveredEquipmentSlot);
            }
        }

        private void DropCarriedStackToWorld() {
            if (!HasCarriedStack) {
                return;
            }

            ItemStack stackToDrop = carriedStack;

            if (carrySource == CarrySource.Inventory) {
                inventory.RemoveAt(carriedInventoryEntryIndex);
            }

            for (int i = 0; i < stackToDrop.quantity; i++) {
                ItemStack singleStack = stackToDrop;
                singleStack.quantity = 1;
                DropStackToWorld(singleStack);
            }

            ClearCarriedStack();
            RefreshInventoryTab();
            RebuildCharacterPreview();
        }

        private void DropOneFromCarriedStack() {
            if (!HasCarriedStack) {
                return;
            }

            ItemStack singleStack = carriedStack;
            singleStack.quantity = 1;
            DropStackToWorld(singleStack);

            if (carrySource == CarrySource.Inventory) {
                DecrementInventoryEntry(carriedInventoryEntryIndex);
            }

            if (carrySource == CarrySource.Equipment) {
                ClearCarriedStack();
                RefreshInventoryTab();
                RebuildCharacterPreview();
                return;
            }

            carriedStack.quantity--;

            if (carriedStack.quantity <= 0) {
                ClearCarriedStack();
            }

            RefreshInventoryTab();
        }

        private void DropOneFromInventoryEntry(int entryIndex) {
            if (!TryGetInventoryStack(entryIndex, out ItemStack stack)) {
                return;
            }

            ItemStack singleStack = stack;
            singleStack.quantity = 1;
            DropStackToWorld(singleStack);

            DecrementInventoryEntry(entryIndex);
            itemTooltip?.Hide();

            RefreshInventoryTab();
        }

        private void DropEquipmentSlotToWorld(EquipSlot slot) {
            if (equipment == null) {
                return;
            }

            if (!equipment.TryGetEquipped(slot, out ItemStack stack) || !stack.IsValid) {
                return;
            }

            ItemStack? removedStack = equipment.Unequip(slot);

            if (!removedStack.HasValue || !removedStack.Value.IsValid) {
                Debug.LogError($"CharacterMenuController: Equipment slot '{slot}' reported an item but Unequip returned nothing.", this);
                return;
            }

            DropStackToWorld(removedStack.Value);
            itemTooltip?.Hide();

            RefreshInventoryTab();
            RebuildCharacterPreview();
        }

        private void DecrementInventoryEntry(int entryIndex) {
            if (inventory == null || inventory.InventoryData == null) {
                return;
            }

            IReadOnlyList<InventoryEntry> entries = inventory.InventoryData.Entries;

            if (entryIndex < 0 || entryIndex >= entries.Count) {
                return;
            }

            InventoryEntry entry = entries[entryIndex];

            if (entry == null || !entry.stack.IsValid) {
                return;
            }

            if (entry.stack.quantity <= 1) {
                inventory.RemoveAt(entryIndex);
                return;
            }

            ItemStack stack = entry.stack;
            stack.quantity--;
            entry.stack = stack;

            MarkInventoryChangedWithoutRepacking();
        }

        private void DropStackToWorld(ItemStack stack) {
            if (!stack.IsValid || stack.item == null) {
                return;
            }

            if (stack.item.model == null) {
                Debug.LogWarning($"CharacterMenuController: Cannot drop '{stack.item.name}' because the item has no model prefab.", this);
                return;
            }

            Transform dropTransform = GetDropSourceTransform();
            GameObject droppedObject = Instantiate(stack.item.model, GetDropPosition(dropTransform), dropTransform.rotation);
            droppedObject.name = GetItemLabel(stack.item);

            ItemComponent droppedItem = droppedObject.GetComponentInChildren<ItemComponent>(true);

            if (droppedItem == null) {
                Debug.LogWarning($"CharacterMenuController: Dropped item prefab '{droppedObject.name}' has no ItemComponent, so it cannot be picked up again.", droppedObject);
                return;
            }

            droppedItem.enabled = true;
            droppedItem.SetStack(stack);
            droppedItem.SetEquippedVisual(false);
        }

        private Transform GetDropSourceTransform() {
            if (equipment != null) {
                return equipment.transform;
            }

            if (inventory != null) {
                return inventory.transform;
            }

            return transform;
        }

        private Vector3 GetDropPosition(Transform dropTransform) {
            Renderer renderer = dropTransform.GetComponentInChildren<Renderer>();

            if (renderer != null) {
                return renderer.bounds.center;
            }

            return dropTransform.position;
        }

        private static int GetInventoryCounterValue(ItemStack stack) {
            if (!stack.IsValid || stack.item == null) {
                return 1;
            }

            if (stack.item is AmmoMagazineItem) {
                return stack.loadedAmmo != null ? Mathf.Max(0, stack.loadedAmmo.cartridgeCount) : 0;
            }

            if (stack.item is WeaponItem weaponItem && weaponItem.UsesAmmo) {
                return stack.loadedAmmo != null ? Mathf.Max(0, stack.loadedAmmo.cartridgeCount) : 0;
            }

            return Mathf.Max(1, stack.quantity);
        }

        private static string GetEquipmentSlotTooltip(ItemStack stack) {
            if (!stack.IsValid || stack.item == null) {
                return string.Empty;
            }

            string text = GetItemLabel(stack.item);

            if (stack.item is WeaponItem weaponItem && weaponItem.UsesAmmo) {
                return text + "\n" + GetLoadedAmmoCount(stack) + " " + GetLoadedAmmoLabel(stack);
            }

            if (stack.item is AmmoMagazineItem magazineItem) {
                return text + "\n" + GetLoadedAmmoCount(stack) + " / " + magazineItem.capacity;
            }

            if (stack.quantity > 1) {
                return text + " x" + stack.quantity;
            }

            return text;
        }

        private static int GetLoadedAmmoCount(ItemStack stack) {
            return stack.loadedAmmo != null ? Mathf.Max(0, stack.loadedAmmo.cartridgeCount) : 0;
        }

        private static string GetLoadedAmmoLabel(ItemStack stack) {
            if (stack.loadedAmmo == null || stack.loadedAmmo.ammoItem == null) {
                return "EMPTY";
            }

            return GetAssetNameLabel(stack.loadedAmmo.ammoItem);
        }

        private static string GetAssetNameLabel(Item item) {
            if (item == null) {
                return "EMPTY";
            }

            return FormatReadableName(item.name).ToUpperInvariant();
        }

        private static string FormatReadableName(string value) {
            if (string.IsNullOrWhiteSpace(value)) {
                return string.Empty;
            }

            string normalized = value.Trim().Replace('-', ' ').Replace('_', ' ');
            List<char> characters = new();

            for (int i = 0; i < normalized.Length; i++) {
                char character = normalized[i];

                if (i > 0 && char.IsUpper(character) && !char.IsWhiteSpace(normalized[i - 1])) {
                    characters.Add(' ');
                }

                characters.Add(character);
            }

            string result = new string(characters.ToArray()).ToLowerInvariant();
            return char.ToUpperInvariant(result[0]) + result[1..];
        }

        private static string GetItemLabel(Item item) {
            if (item == null) {
                return "<null>";
            }

            if (!string.IsNullOrWhiteSpace(item.id)) {
                return item.id;
            }

            return item.name;
        }
    }
}
