using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Utconmaz.Items;

namespace Utconmaz.Interface {
    [UxmlElement]
    public partial class ItemTooltip : VisualElement {
        private readonly Label titleElement;
        private readonly Label subtitleElement;
        private readonly Label descriptionElement;
        private readonly VisualElement statGridElement;
        private readonly List<VisualElement> statRows = new();

        public ItemTooltip() {
            AddToClassList("item-tooltip");

            titleElement = new Label();
            titleElement.AddToClassList("item-tooltip__title");

            subtitleElement = new Label();
            subtitleElement.AddToClassList("item-tooltip__subtitle");

            descriptionElement = new Label();
            descriptionElement.AddToClassList("item-tooltip__description");

            statGridElement = new VisualElement();
            statGridElement.AddToClassList("item-tooltip__stat-grid");

            Add(titleElement);
            Add(subtitleElement);
            Add(descriptionElement);
            Add(statGridElement);

            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            Hide();
        }

        public void SetItem(ItemStack stack) {
            if (!stack.IsValid || stack.item == null) {
                Hide();
                return;
            }

            Item item = stack.item;

            titleElement.text = GetDisplayName(item).ToUpperInvariant();
            subtitleElement.text = GetSubtitle(item);
            descriptionElement.text = GetDescription(item);

            descriptionElement.style.display = string.IsNullOrWhiteSpace(descriptionElement.text)
                ? DisplayStyle.None
                : DisplayStyle.Flex;

            SetStats(stack);

            style.display = DisplayStyle.Flex;
        }

        public void SetPosition(Vector2 panelPosition) {
            style.left = panelPosition.x + 14f;
            style.top = panelPosition.y + 14f;
        }

        public void Hide() {
            titleElement.text = string.Empty;
            subtitleElement.text = string.Empty;
            descriptionElement.text = string.Empty;
            ClearStats();
            style.display = DisplayStyle.None;
        }

        private void SetStats(ItemStack stack) {
            ClearStats();

            Item item = stack.item;

            AddStat("WEIGHT", FormatDecimal(item.weight * Mathf.Max(1, stack.quantity)));
            AddStat("VALUE", FormatWhole(item.value * Mathf.Max(1, stack.quantity)));

            if (item.questItem) {
                AddStat("QUEST ITEM", "YES");
            }

            if (item is WeaponItem weaponItem) {
                AddSeparator();
                AddStat("DAMAGE", FormatDecimal(weaponItem.damage));
                AddStat("RATE", FormatDecimal(weaponItem.attackSpeed));
                AddStat("RECOIL", FormatDecimal(weaponItem.recoil));

                if (weaponItem.UsesAmmo) {
                    AddSeparator();
                    AddStat("LOADED", GetLoadedAmmoLine(stack));
                }

                return;
            }

            if (item is AmmoMagazineItem) {
                AddSeparator();
                AddStat("LOADED", GetLoadedAmmoLine(stack));
                return;
            }

            if (item is AmmoItem ammoItem) {
                AddSeparator();
                AddStat("DAMAGE", FormatDecimal(ammoItem.Damage));
                return;
            }

            if (item is ApparelItem apparelItem) {
                AddSeparator();
                AddStat("SLOT", FormatReadableName(apparelItem.equipSlot.ToString()));
                AddStat("ARMOR", FormatDecimal(apparelItem.armorRating));
                return;
            }

            if (item is ConsumableItem consumableItem) {
                AddSeparator();
                AddStat("STACK", consumableItem.MaxStack.ToString());
                return;
            }

            if (item is MiscItem miscItem) {
                AddSeparator();
                AddStat("STACK", miscItem.MaxStack.ToString());
            }
        }

        private string GetLoadedAmmoLine(ItemStack stack) {
            int loadedCount = stack.loadedAmmo != null ? Mathf.Max(0, stack.loadedAmmo.cartridgeCount) : 0;

            if (stack.item is AmmoMagazineItem magazineItem) {
                return loadedCount + " / " + magazineItem.capacity + " " + GetAssetNameLabel(magazineItem);
            }

            if (stack.item is WeaponItem weaponItem) {
                Item loadedAmmoItem = stack.loadedAmmo != null ? stack.loadedAmmo.ammoItem : null;

                if (loadedAmmoItem == null) {
                    return "EMPTY";
                }

                if (loadedAmmoItem is AmmoMagazineItem loadedMagazineItem) {
                    return loadedCount + " / " + loadedMagazineItem.capacity + " " + GetAssetNameLabel(loadedMagazineItem);
                }

                return loadedCount + " / " + weaponItem.Capacity + " " + GetAssetNameLabel(loadedAmmoItem);
            }

            return loadedCount.ToString();
        }

        private void AddStat(string label, string value) {
            VisualElement row = new VisualElement();
            row.AddToClassList("item-tooltip__stat");

            Label labelElement = new Label(label);
            labelElement.AddToClassList("item-tooltip__stat-label");

            Label valueElement = new Label(value);
            valueElement.AddToClassList("item-tooltip__stat-value");

            row.Add(labelElement);
            row.Add(valueElement);

            statGridElement.Add(row);
            statRows.Add(row);
        }

        private void AddSeparator() {
            VisualElement separator = new VisualElement();
            separator.AddToClassList("item-tooltip__separator");
            statGridElement.Add(separator);
            statRows.Add(separator);
        }

        private void ClearStats() {
            statGridElement.Clear();
            statRows.Clear();
        }

        private static string GetDisplayName(Item item) {
            if (item.displayName != null && !item.displayName.IsEmpty) {
                string localizedName = item.displayName.GetLocalizedString();

                if (!string.IsNullOrWhiteSpace(localizedName)) {
                    return localizedName;
                }
            }

            if (!string.IsNullOrWhiteSpace(item.id)) {
                return item.id;
            }

            return item.name;
        }

        private static string GetDescription(Item item) {
            if (item.description == null || item.description.IsEmpty) {
                return string.Empty;
            }

            string localizedDescription = item.description.GetLocalizedString();
            return string.IsNullOrWhiteSpace(localizedDescription) ? string.Empty : localizedDescription;
        }

        private static string GetSubtitle(Item item) {
            if (item is WeaponItem weaponItem) {
                return FormatReadableName(weaponItem.weaponType.ToString());
            }

            if (item is AmmoMagazineItem) {
                return "Magazine";
            }

            if (item is AmmoCartridgeItem) {
                return "Ammunition";
            }

            if (item is ApparelItem apparelItem) {
                return FormatReadableName(apparelItem.equipSlot.ToString()) + " Apparel";
            }

            if (item is ConsumableItem) {
                return "Consumable";
            }

            if (item is MiscItem) {
                return "Misc";
            }

            if (item is KeyItem) {
                return "Key";
            }

            return "Item";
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

        private static string FormatDecimal(float value) {
            if (value >= 100f) {
                return Mathf.RoundToInt(value).ToString();
            }

            return value.ToString("0.0");
        }

        private static string FormatWhole(float value) {
            return Mathf.RoundToInt(value).ToString();
        }
    }
}
