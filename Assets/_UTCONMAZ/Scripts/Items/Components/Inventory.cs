using System;
using UnityEngine;
using Random = System.Random;

namespace Utconmaz.Items {
    public class Inventory : MonoBehaviour {
        [Header("Loot")]
        [Tooltip("Optional loot table used to generate this inventory when it is first initialized.")]
        [SerializeField] private LootTable lootTable;

        [Header("Inventory")]
        [Tooltip("Inventory data owned by this object. Used only when no loot table is assigned.")]
        [SerializeField] private InventoryData inventoryData = new();

        [NonSerialized] private bool generated;

        public InventoryData InventoryData => inventoryData;
        public LootTable LootTable => lootTable;

        public event Action Changed;

        private void Awake() {
            EnsureInventoryExists();
        }

        private void Start() {
            InitializeIfNeeded();
        }

        private void OnValidate() {
            EnsureInventoryExists();

            if (lootTable == null) {
                inventoryData.AutoPlaceEntriesInOrder();
            }
        }

        public void InitializeIfNeeded() {
            EnsureInventoryExists();

            if (generated) {
                return;
            }

            if (lootTable == null) {
                inventoryData.AutoPlaceEntriesInOrder();
                generated = true;
                return;
            }

            GenerateFromLootTable();
        }

        public void ResetInventory(int? seed = null) {
            generated = false;

            if (lootTable != null) {
                GenerateFromLootTable(seed);
                return;
            }

            EnsureInventoryExists();
            inventoryData.Clear();
            generated = true;
            RaiseChanged();
        }

        public void Clear() {
            EnsureInventoryExists();

            if (inventoryData.Stacks.Count == 0) {
                return;
            }

            inventoryData.Clear();
            generated = true;
            RaiseChanged();
        }

        public bool CanAdd(ItemStack stack) {
            EnsureInventoryExists();
            return inventoryData.CanAdd(stack);
        }

        public bool CanAdd(Item item, int amount, float condition) {
            EnsureInventoryExists();
            return inventoryData.CanAdd(item, amount, condition);
        }

        public bool CanAddAt(ItemStack stack, int cellIndex) {
            EnsureInventoryExists();
            return inventoryData.CanAddAt(stack, cellIndex);
        }

        public int Add(ItemStack stack) {
            EnsureInventoryExists();

            int added = inventoryData.Add(stack);

            if (added > 0) {
                MarkChanged();
            }

            return added;
        }

        public int Add(Item item, int amount, float condition) {
            EnsureInventoryExists();

            int added = inventoryData.Add(item, amount, condition);

            if (added > 0) {
                MarkChanged();
            }

            return added;
        }

        public bool TryAddAt(ItemStack stack, int cellIndex) {
            EnsureInventoryExists();

            bool added = inventoryData.TryAddAt(stack, cellIndex);

            if (added) {
                MarkChanged();
            }

            return added;
        }

        public bool TryAddToFirstAvailable(ItemStack stack) {
            EnsureInventoryExists();

            bool added = inventoryData.TryAddToFirstAvailable(stack);

            if (added) {
                MarkChanged();
            }

            return added;
        }

        public int Remove(Item item, int amount) {
            EnsureInventoryExists();

            int removed = inventoryData.Remove(item, amount);

            if (removed > 0) {
                MarkChanged();
            }

            return removed;
        }

        public int Remove(Item item, int amount, float condition) {
            EnsureInventoryExists();

            int removed = inventoryData.Remove(item, amount, condition);

            if (removed > 0) {
                MarkChanged();
            }

            return removed;
        }

        public bool RemoveAt(int index) {
            EnsureInventoryExists();

            bool removed = inventoryData.RemoveAt(index);

            if (removed) {
                MarkChanged();
            }

            return removed;
        }

        public void SetLoadedInventory(InventoryData loadedInventoryData) {
            if (loadedInventoryData == null) {
                Debug.LogError($"Inventory on '{name}' was given a null loaded inventory.", this);
                return;
            }

            inventoryData = loadedInventoryData;
            generated = true;
            RaiseChanged();
        }

        public void SetCapacity(int capacity, bool repack = true) {
            EnsureInventoryExists();
            inventoryData.SetCapacity(capacity, repack);
            MarkChanged();
        }

        private void GenerateFromLootTable(int? seed = null) {
            EnsureInventoryExists();

            if (lootTable == null) {
                Debug.LogError($"Inventory on '{name}' tried to generate from a missing loot table.", this);
                return;
            }

            inventoryData.Clear();

            Random rng = seed.HasValue ? new Random(seed.Value) : null;
            lootTable.GenerateInto(inventoryData, rng);
            inventoryData.SortAndPackForRuntime();

            generated = true;
            RaiseChanged();
        }

        private void MarkChanged() {
            generated = true;
            RaiseChanged();
        }

        private void RaiseChanged() {
            Changed?.Invoke();
        }

        private void EnsureInventoryExists() {
            inventoryData ??= new InventoryData();
        }
    }
}
