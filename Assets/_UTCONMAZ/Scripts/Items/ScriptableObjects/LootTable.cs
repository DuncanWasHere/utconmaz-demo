using UnityEngine;
using Random = System.Random;

namespace Utconmaz.Items {
    [CreateAssetMenu(fileName = "LootTable", menuName = "UTCONMAZ/Items/Loot Table")]
    public sealed class LootTable : ScriptableObject {
        [Header("Table")] [Tooltip("If true, each entry is resolved once. If false, one random entry is selected.")]
        public bool rollEachEntry;

        [Tooltip("Chance for the whole table to produce nothing at all.")] [Range(0f, 1f)]
        public float tableChanceToYieldNothing;

        [Tooltip("Entries that can be selected by this loot table.")]
        public LootTableEntry[] entries;

        public void GenerateInto(InventoryData inventoryData, Random rng = null, int recursionLimit = 16) {
            rng ??= new Random();

            if (recursionLimit <= 0) {
                Debug.LogWarning($"{name}: Loot table recursion limit hit.");
                return;
            }

            if (rng.NextDouble() < tableChanceToYieldNothing) {
                return;
            }

            if (rollEachEntry) {
                foreach (var entry in entries) {
                    ResolveEntry(inventoryData, entry, rng, recursionLimit - 1, name);
                }
            } else {
                var entry = entries[rng.Next(0, entries.Length)];
                ResolveEntry(inventoryData, entry, rng, recursionLimit - 1, name);
            }
        }

        private static void ResolveEntry(InventoryData inventoryData, LootTableEntry entry, Random rng, int recursionLimit,
            string owner) {
            switch (entry.type) {
                case LootTableEntryType.Item:
                    if (entry.item == null) {
                        Debug.LogError("[{owner}]: LootTable entry is Item but has no item assigned.");
                        return;
                    }

                    inventoryData.Add(entry.item, entry.quantity, entry.condition);
                    break;

                case LootTableEntryType.LootTable:
                    if (entry.table == null) {
                        Debug.LogError($"[{owner}]: LootTable entry is LootTable but has no table assigned.");
                        return;
                    }

                    for (var i = 0; i < entry.quantity; i++) {
                        entry.table.GenerateInto(inventoryData, rng, recursionLimit);
                    }

                    break;
            }
        }
    }
}