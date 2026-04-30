using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

namespace Utconmaz.Items {
    public abstract class Item : ScriptableObject {
        [Header("Info")]
        [Tooltip("Unique string identifier for this item.")]
        public string id;

        [Tooltip("Localized display name.")]
        public LocalizedString displayName;

        [Tooltip("Localized description text.")]
        public LocalizedString description;

        [Tooltip("Whether this item is protected from being dropped, sold, or accidentally destroyed.")]
        public bool questItem;

        [Tooltip("Custom author-defined tags used for filtering, loot rules, dialogue checks, crafting, and scripting.")]
        public List<string> customTags = new();

        [Header("Art")]
        [Tooltip("Icon used in UI.")]
        public Sprite icon;

        [Tooltip("World model prefab for this item.")]
        public GameObject model;

        [Header("Inventory")]
        [Tooltip("Width of this item in inventory grid cells.")]
        [Min(1)] public int inventoryWidth = 1;

        [Tooltip("Height of this item in inventory grid cells.")]
        [Min(1)] public int inventoryHeight = 1;

        [Header("Stats")]
        [Tooltip("Weight of a single item.")]
        [Min(0)] public float weight;

        [Tooltip("Base value of a single item.")]
        [Min(0)] public float value;

        public bool HasTag(string tag) {
            if (string.IsNullOrWhiteSpace(tag)) {
                return false;
            }

            string normalizedTag = NormalizeTag(tag);

            List<string> tags = new();
            GetTags(tags);

            for (int i = 0; i < tags.Count; i++) {
                if (tags[i] == normalizedTag) {
                    return true;
                }
            }

            return false;
        }

        public void GetTags(List<string> results) {
            results.Clear();

            AddTag(results, "item");

            if (questItem) {
                AddTag(results, "quest");
            }

            if (this is IStackableItem) {
                AddTag(results, "stackable");
            }

            if (this is IDegradableItem) {
                AddTag(results, "degradable");
            }

            AddDefaultTags(results);

            for (int i = 0; i < customTags.Count; i++) {
                AddTag(results, customTags[i]);
            }
        }

        protected virtual void AddDefaultTags(List<string> results) { }

        protected static void AddTag(List<string> results, string tag) {
            if (string.IsNullOrWhiteSpace(tag)) {
                return;
            }

            string normalizedTag = NormalizeTag(tag);

            for (int i = 0; i < results.Count; i++) {
                if (results[i] == normalizedTag) {
                    return;
                }
            }

            results.Add(normalizedTag);
        }

        private static string NormalizeTag(string tag) {
            return tag.Trim().ToLowerInvariant();
        }
    }
}
