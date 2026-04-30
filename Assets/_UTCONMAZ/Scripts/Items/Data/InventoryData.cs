using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Items {
    [Serializable]
    public class InventoryData {
        public const int RowWidth = 12;

        [Header("Grid")]
        [Tooltip("Number of valid inventory grid cells.")]
        [SerializeField] private int capacity = 32;

        [Header("Entries")]
        [Tooltip("Placed item stacks in this inventory.")]
        [SerializeField] private List<InventoryEntry> entries = new();

        [NonSerialized] private readonly List<ItemStack> stackCache = new();
        [NonSerialized] private readonly List<InventoryEntry> packingCandidates = new();
        [NonSerialized] private readonly List<InventoryEntry> bestPackedEntries = new();

        public int Capacity => capacity;
        public int RowCount => Mathf.CeilToInt(capacity / (float)RowWidth);
        public IReadOnlyList<InventoryEntry> Entries => entries;

        public IReadOnlyList<ItemStack> Stacks {
            get {
                RefreshStackCache();
                return stackCache;
            }
        }

        public void SetCapacity(int value, bool repack = true) {
            capacity = Mathf.Max(1, value);

            if (repack) {
                AutoPlaceEntriesInOrder();
                return;
            }

            RemoveEntriesOutsideGrid();
        }

        public void Clear() {
            entries.Clear();
            stackCache.Clear();
        }

        public bool CanAdd(ItemStack stack) {
            return AddInternal(stack, false, false) == Mathf.Max(0, stack.quantity);
        }

        public bool CanAdd(Item item, int amount, float condition) {
            return CanAdd(new ItemStack(item, amount, condition));
        }

        public bool CanAddAt(ItemStack stack, int cellIndex) {
            if (!stack.IsValid) {
                return false;
            }

            return CanPlace(stack.item, cellIndex, -1, entries);
        }

        public bool TryAddAt(ItemStack stack, int cellIndex) {
            if (!stack.IsValid) {
                Debug.LogError("Inventory was given an invalid item stack.");
                return false;
            }

            if (!CanAddAt(stack, cellIndex)) {
                Debug.LogWarning($"Inventory could not place '{GetItemLabel(stack.item)}' at cell {cellIndex}.");
                return false;
            }

            entries.Add(new InventoryEntry(stack, cellIndex));
            return true;
        }

        public bool TryAddToFirstAvailable(ItemStack stack) {
            if (!stack.IsValid) {
                Debug.LogError("Inventory was given an invalid item stack.");
                return false;
            }

            if (!TryFindFirstSpace(stack.item, entries, -1, out int cellIndex)) {
                Debug.LogWarning($"Inventory could not fit '{GetItemLabel(stack.item)}'.");
                return false;
            }

            entries.Add(new InventoryEntry(stack, cellIndex));
            return true;
        }

        public int Add(ItemStack stack) {
            return AddInternal(stack, true, true);
        }

        public int Add(Item item, int amount, float condition) {
            return Add(new ItemStack(item, amount, condition));
        }

        public int Remove(Item item, int amount) {
            return Remove(item, amount, -1f);
        }

        public int Remove(Item item, int amount, float condition) {
            if (item == null || amount <= 0) {
                return 0;
            }

            int remaining = amount;
            int removed = 0;

            for (int i = entries.Count - 1; i >= 0 && remaining > 0; i--) {
                InventoryEntry entry = entries[i];

                if (entry == null || !entry.stack.IsValid || entry.stack.item != item) {
                    continue;
                }

                if (condition >= 0f && !Mathf.Approximately(entry.stack.NormalizedCondition, Mathf.Clamp01(condition))) {
                    continue;
                }

                int taken = Mathf.Min(entry.stack.quantity, remaining);
                ItemStack updatedStack = entry.stack.Clone();
                updatedStack.quantity -= taken;
                entry.stack = updatedStack;

                remaining -= taken;
                removed += taken;

                if (entry.stack.quantity <= 0) {
                    entries.RemoveAt(i);
                }
            }

            return removed;
        }

        public bool RemoveAt(int index) {
            if (index < 0 || index >= entries.Count) {
                return false;
            }

            entries.RemoveAt(index);
            return true;
        }

        public bool IsValidCell(int cellIndex) {
            return cellIndex >= 0 && cellIndex < capacity;
        }

        public Vector2Int CellIndexToPosition(int cellIndex) {
            return new Vector2Int(cellIndex % RowWidth, cellIndex / RowWidth);
        }

        public int PositionToCellIndex(Vector2Int position) {
            return position.y * RowWidth + position.x;
        }

        public bool TryGetEntryAt(int cellIndex, out int entryIndex, out InventoryEntry entry) {
            for (int i = 0; i < entries.Count; i++) {
                if (!EntryContainsCell(entries[i], cellIndex)) {
                    continue;
                }

                entryIndex = i;
                entry = entries[i];
                return true;
            }

            entryIndex = -1;
            entry = null;
            return false;
        }

        public bool TryMoveEntry(int entryIndex, int cellIndex) {
            if (entryIndex < 0 || entryIndex >= entries.Count) {
                return false;
            }

            InventoryEntry entry = entries[entryIndex];

            if (!CanPlace(entry, cellIndex, entryIndex, entries)) {
                return false;
            }

            entry.cellIndex = cellIndex;
            return true;
        }

        public bool TryPlaceEntry(int entryIndex, int cellIndex, bool allowBestFitFallback) {
            if (TryMoveEntry(entryIndex, cellIndex)) {
                return true;
            }

            if (!allowBestFitFallback || entryIndex < 0 || entryIndex >= entries.Count) {
                return false;
            }

            InventoryEntry entry = entries[entryIndex];

            if (entry == null || entry.stack.item == null) {
                return false;
            }

            if (!TryFindFirstSpace(entry.stack.item, entries, entryIndex, out int fallbackCellIndex)) {
                return false;
            }

            entry.cellIndex = fallbackCellIndex;
            return true;
        }

        public void AutoPlaceEntriesInOrder() {
            capacity = Mathf.Max(1, capacity);

            List<InventoryEntry> placedEntries = new(entries.Count);

            for (int i = 0; i < entries.Count; i++) {
                InventoryEntry entry = entries[i];

                if (entry == null) {
                    placedEntries.Add(new InventoryEntry());
                    continue;
                }

                if (!entry.stack.IsValid) {
                    placedEntries.Add(new InventoryEntry(entry.stack, Mathf.Max(0, entry.cellIndex)));
                    continue;
                }

                if (!TryFindFirstSpace(entry.stack.item, placedEntries, -1, out int cellIndex)) {
                    Debug.LogWarning($"Inventory dropped '{GetItemLabel(entry.stack.item)}' because there was no room while auto-placing authored entries.");
                    continue;
                }

                placedEntries.Add(new InventoryEntry(entry.stack, cellIndex));
            }

            entries = placedEntries;
        }

        public void SortAndPackForRuntime() {
            BuildPackingCandidates(entries, packingCandidates);

            packingCandidates.Sort(CompareEntriesForPacking);

            List<InventoryEntry> best = PackCandidatesWithBestHeuristic(packingCandidates);
            entries = best;
        }

        private int AddInternal(ItemStack stack, bool apply, bool logFailure) {
            if (!stack.IsValid) {
                Debug.LogError("Inventory was given an invalid item stack.");
                return 0;
            }

            int remaining = Mathf.Max(0, stack.quantity);
            int added = 0;
            List<InventoryEntry> targetEntries = apply ? entries : CloneEntries(entries);

            remaining -= MergeIntoExistingStacks(stack, remaining, targetEntries, ref added);

            while (remaining > 0) {
                int stackAmount = Mathf.Min(stack.MaxStack, remaining);
                ItemStack placedStack = stack.Clone();
                placedStack.quantity = stackAmount;

                if (!TryFindFirstSpace(stack.item, targetEntries, -1, out int cellIndex)) {
                    if (logFailure) {
                        Debug.LogWarning($"Inventory could not fit {remaining}x '{GetItemLabel(stack.item)}'. Excess items were dropped.");
                    }

                    break;
                }

                targetEntries.Add(new InventoryEntry(placedStack, cellIndex));
                remaining -= stackAmount;
                added += stackAmount;
            }

            if (apply) {
                entries = targetEntries;
            }

            return added;
        }

        private static int MergeIntoExistingStacks(ItemStack stack, int amount, List<InventoryEntry> targetEntries, ref int added) {
            int remaining = amount;

            for (int i = 0; i < targetEntries.Count && remaining > 0; i++) {
                InventoryEntry entry = targetEntries[i];

                if (entry == null || !entry.stack.IsValid || !entry.stack.CanMergeWith(stack)) {
                    continue;
                }

                int maxStack = GetMaxStack(stack.item);
                int available = maxStack - entry.stack.quantity;

                if (available <= 0) {
                    continue;
                }

                int merged = Mathf.Min(available, remaining);
                ItemStack updatedStack = entry.stack.Clone();
                updatedStack.quantity += merged;
                entry.stack = updatedStack;

                remaining -= merged;
                added += merged;
            }

            return amount - remaining;
        }

        private List<InventoryEntry> PackCandidatesWithBestHeuristic(List<InventoryEntry> candidates) {
            bestPackedEntries.Clear();

            int bestScore = int.MaxValue;
            InventoryPackingHeuristic[] heuristics = {
                InventoryPackingHeuristic.TopLeft,
                InventoryPackingHeuristic.BottomLeft,
                InventoryPackingHeuristic.LeftWall,
                InventoryPackingHeuristic.Compact
            };

            for (int i = 0; i < heuristics.Length; i++) {
                List<InventoryEntry> packed = PackCandidates(candidates, heuristics[i], out int score);

                if (score >= bestScore) {
                    continue;
                }

                bestScore = score;
                bestPackedEntries.Clear();

                for (int j = 0; j < packed.Count; j++) {
                    bestPackedEntries.Add(new InventoryEntry(packed[j].stack, packed[j].cellIndex));
                }
            }

            return CloneEntries(bestPackedEntries);
        }

        private List<InventoryEntry> PackCandidates(List<InventoryEntry> candidates, InventoryPackingHeuristic heuristic, out int score) {
            List<InventoryEntry> packed = new(candidates.Count);

            for (int i = 0; i < candidates.Count; i++) {
                InventoryEntry candidate = candidates[i];

                if (candidate == null || !candidate.stack.IsValid) {
                    continue;
                }

                if (!TryFindSpaceByHeuristic(candidate.stack.item, packed, heuristic, out int cellIndex)) {
                    Debug.LogWarning($"Inventory dropped '{GetItemLabel(candidate.stack.item)}' because there was no room while packing.");
                    continue;
                }

                packed.Add(new InventoryEntry(candidate.stack, cellIndex));
            }

            score = ScorePacking(packed);
            return packed;
        }

        private bool TryFindFirstSpace(Item item, List<InventoryEntry> targetEntries, int ignoredIndex, out int cellIndex) {
            for (int candidate = 0; candidate < capacity; candidate++) {
                if (!CanPlace(item, candidate, ignoredIndex, targetEntries)) {
                    continue;
                }

                cellIndex = candidate;
                return true;
            }

            cellIndex = -1;
            return false;
        }

        private bool TryFindSpaceByHeuristic(Item item, List<InventoryEntry> targetEntries, InventoryPackingHeuristic heuristic, out int cellIndex) {
            int bestScore = int.MaxValue;
            int bestCellIndex = -1;

            for (int candidate = 0; candidate < capacity; candidate++) {
                if (!CanPlace(item, candidate, -1, targetEntries)) {
                    continue;
                }

                int score = heuristic switch {
                    InventoryPackingHeuristic.TopLeft => candidate,
                    InventoryPackingHeuristic.BottomLeft => -CellIndexToPosition(candidate).y * 100 + CellIndexToPosition(candidate).x,
                    InventoryPackingHeuristic.LeftWall => CellIndexToPosition(candidate).x * 100 + CellIndexToPosition(candidate).y,
                    InventoryPackingHeuristic.Compact => ScorePlacement(item, candidate, targetEntries),
                    _ => candidate
                };

                if (score >= bestScore) {
                    continue;
                }

                bestScore = score;
                bestCellIndex = candidate;
            }

            cellIndex = bestCellIndex;
            return bestCellIndex >= 0;
        }

        private bool CanPlace(InventoryEntry entry, int cellIndex, int ignoredIndex, List<InventoryEntry> targetEntries) {
            if (entry == null || !entry.stack.IsValid) {
                return false;
            }

            return CanPlace(entry.stack.item, cellIndex, ignoredIndex, targetEntries);
        }

        private bool CanPlace(Item item, int cellIndex, int ignoredIndex, List<InventoryEntry> targetEntries) {
            if (item == null || !IsValidCell(cellIndex)) {
                return false;
            }

            int width = Mathf.Max(1, item.inventoryWidth);
            int height = Mathf.Max(1, item.inventoryHeight);
            Vector2Int origin = CellIndexToPosition(cellIndex);

            if (origin.x + width > RowWidth) {
                return false;
            }

            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    int occupiedCell = PositionToCellIndex(new Vector2Int(origin.x + x, origin.y + y));

                    if (!IsValidCell(occupiedCell)) {
                        return false;
                    }
                }
            }

            RectInt candidateRect = new(origin.x, origin.y, width, height);

            for (int i = 0; i < targetEntries.Count; i++) {
                if (i == ignoredIndex) {
                    continue;
                }

                InventoryEntry other = targetEntries[i];

                if (other == null || !other.stack.IsValid) {
                    continue;
                }

                if (candidateRect.Overlaps(other.GetRect())) {
                    return false;
                }
            }

            return true;
        }

        private bool EntryContainsCell(InventoryEntry entry, int cellIndex) {
            if (entry == null || !entry.stack.IsValid || !IsValidCell(cellIndex)) {
                return false;
            }

            Vector2Int position = CellIndexToPosition(cellIndex);
            return entry.GetRect().Contains(position);
        }

        private void RemoveEntriesOutsideGrid() {
            for (int i = entries.Count - 1; i >= 0; i--) {
                InventoryEntry entry = entries[i];

                if (entry == null) {
                    entries[i] = new InventoryEntry();
                    continue;
                }

                if (!entry.stack.IsValid) {
                    entry.cellIndex = Mathf.Clamp(entry.cellIndex, 0, capacity - 1);
                    continue;
                }

                if (!CanPlace(entry, entry.cellIndex, i, entries)) {
                    Debug.LogWarning($"Inventory dropped '{GetItemLabel(entry.stack.item)}' because it was outside the grid after resizing.");
                    entries.RemoveAt(i);
                }
            }
        }

        private int ScorePlacement(Item item, int cellIndex, List<InventoryEntry> targetEntries) {
            List<InventoryEntry> simulated = CloneEntries(targetEntries);
            simulated.Add(new InventoryEntry(new ItemStack(item, 1), cellIndex));
            return ScorePacking(simulated);
        }

        private int ScorePacking(List<InventoryEntry> packed) {
            bool[] occupied = BuildOccupancy(packed);

            int holes = CountInteriorHoles(occupied);
            int boundingArea = CalculateOccupiedBoundingArea(occupied);
            int edgePenalty = CountFragmentedEdges(occupied);

            return holes * 1000 + boundingArea * 4 + edgePenalty;
        }

        private bool[] BuildOccupancy(List<InventoryEntry> packed) {
            bool[] occupied = new bool[capacity];

            for (int i = 0; i < packed.Count; i++) {
                InventoryEntry entry = packed[i];

                if (entry == null || !entry.stack.IsValid) {
                    continue;
                }

                Vector2Int origin = CellIndexToPosition(entry.cellIndex);

                for (int y = 0; y < entry.Height; y++) {
                    for (int x = 0; x < entry.Width; x++) {
                        int cell = PositionToCellIndex(new Vector2Int(origin.x + x, origin.y + y));

                        if (IsValidCell(cell)) {
                            occupied[cell] = true;
                        }
                    }
                }
            }

            return occupied;
        }

        private int CountInteriorHoles(bool[] occupied) {
            int holes = 0;

            for (int i = 0; i < capacity; i++) {
                if (occupied[i]) {
                    continue;
                }

                Vector2Int position = CellIndexToPosition(i);

                bool leftBlocked = position.x == 0 || occupied[PositionToCellIndex(new Vector2Int(position.x - 1, position.y))];
                bool rightBlocked = position.x == RowWidth - 1 || !IsValidCell(PositionToCellIndex(new Vector2Int(position.x + 1, position.y))) || occupied[PositionToCellIndex(new Vector2Int(position.x + 1, position.y))];
                bool upBlocked = position.y == 0 || occupied[PositionToCellIndex(new Vector2Int(position.x, position.y - 1))];
                bool downBlocked = !IsValidCell(PositionToCellIndex(new Vector2Int(position.x, position.y + 1))) || occupied[PositionToCellIndex(new Vector2Int(position.x, position.y + 1))];

                if (leftBlocked && rightBlocked && upBlocked && downBlocked) {
                    holes++;
                }
            }

            return holes;
        }

        private int CalculateOccupiedBoundingArea(bool[] occupied) {
            int minX = RowWidth;
            int maxX = -1;
            int minY = RowCount;
            int maxY = -1;

            for (int i = 0; i < capacity; i++) {
                if (!occupied[i]) {
                    continue;
                }

                Vector2Int position = CellIndexToPosition(i);
                minX = Mathf.Min(minX, position.x);
                maxX = Mathf.Max(maxX, position.x);
                minY = Mathf.Min(minY, position.y);
                maxY = Mathf.Max(maxY, position.y);
            }

            if (maxX < minX || maxY < minY) {
                return 0;
            }

            return (maxX - minX + 1) * (maxY - minY + 1);
        }

        private int CountFragmentedEdges(bool[] occupied) {
            int penalty = 0;

            for (int i = 0; i < capacity; i++) {
                if (!occupied[i]) {
                    continue;
                }

                Vector2Int position = CellIndexToPosition(i);

                if (position.x + 1 < RowWidth) {
                    int right = PositionToCellIndex(new Vector2Int(position.x + 1, position.y));

                    if (IsValidCell(right) && !occupied[right]) {
                        penalty++;
                    }
                }

                int down = PositionToCellIndex(new Vector2Int(position.x, position.y + 1));

                if (IsValidCell(down) && !occupied[down]) {
                    penalty++;
                }
            }

            return penalty;
        }

        private void RefreshStackCache() {
            stackCache.Clear();

            for (int i = 0; i < entries.Count; i++) {
                if (entries[i] == null || !entries[i].stack.IsValid) {
                    continue;
                }

                stackCache.Add(entries[i].stack.Clone());
            }
        }

        private static void BuildPackingCandidates(List<InventoryEntry> source, List<InventoryEntry> results) {
            results.Clear();

            for (int i = 0; i < source.Count; i++) {
                InventoryEntry entry = source[i];

                if (entry == null || !entry.stack.IsValid) {
                    continue;
                }

                results.Add(new InventoryEntry(entry.stack, 0));
            }
        }

        private static List<InventoryEntry> CloneEntries(List<InventoryEntry> source) {
            List<InventoryEntry> clone = new(source.Count);

            for (int i = 0; i < source.Count; i++) {
                InventoryEntry entry = source[i];

                if (entry == null) {
                    clone.Add(new InventoryEntry());
                    continue;
                }

                clone.Add(new InventoryEntry(entry.stack, entry.cellIndex));
            }

            return clone;
        }

        private static int CompareEntriesForPacking(InventoryEntry left, InventoryEntry right) {
            if (left == null && right == null) {
                return 0;
            }

            if (left == null || !left.stack.IsValid) {
                return 1;
            }

            if (right == null || !right.stack.IsValid) {
                return -1;
            }

            int leftArea = left.Width * left.Height;
            int rightArea = right.Width * right.Height;

            int areaCompare = rightArea.CompareTo(leftArea);
            if (areaCompare != 0) {
                return areaCompare;
            }

            int leftLargestSide = Mathf.Max(left.Width, left.Height);
            int rightLargestSide = Mathf.Max(right.Width, right.Height);

            int sideCompare = rightLargestSide.CompareTo(leftLargestSide);
            if (sideCompare != 0) {
                return sideCompare;
            }

            string leftLabel = GetItemLabel(left.stack.item);
            string rightLabel = GetItemLabel(right.stack.item);

            return string.Compare(leftLabel, rightLabel, StringComparison.Ordinal);
        }

        private static int GetMaxStack(Item item) {
            if (item is IStackableItem stackableItem) {
                return Mathf.Max(1, stackableItem.MaxStack);
            }

            return 1;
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

        private enum InventoryPackingHeuristic {
            TopLeft,
            BottomLeft,
            LeftWall,
            Compact
        }
    }
}
