using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Utconmaz.Items;

namespace Utconmaz.Interface {
    public partial class HudMenuController {
        private void OnEquipmentChanged() {
            RefreshEquipmentPanel();
        }

        private void RefreshEquipmentPanel() {
            if (equipmentPanel == null || crosshair == null) {
                return;
            }

            if (equipment == null || !equipment.TryGetHandItem(out ItemStack stack) || !stack.IsValid || stack.item == null) {
                equipmentPanel.ClearReadout();
                crosshair.style.display = DisplayStyle.None;
                return;
            }

            string displayName = GetItemDisplayName(stack.item);
            Texture2D icon = GetItemIcon(stack.item);

            if (stack.item is WeaponItem weaponItem) {
                Item displayedAmmoItem = GetDisplayedAmmoItem(stack, weaponItem);

                equipmentPanel.SetWeapon(
                    displayName,
                    GetLoadedAmmoLabel(displayedAmmoItem, weaponItem),
                    GetLoadedAmmoCount(stack),
                    GetReserveAmmoCount(displayedAmmoItem),
                    weaponItem.UsesAmmo,
                    icon
                );

                crosshair.style.display = DisplayStyle.Flex;
                crosshair.Mode = "crosshair";
                crosshair.SetSpread(placeholderWeaponSpread, placeholderWeaponMaxSpread);
                return;
            }

            equipmentPanel.SetItem(displayName, stack.quantity, icon);
            crosshair.style.display = DisplayStyle.None;
        }

        private int GetLoadedAmmoCount(ItemStack stack) {
            return stack.loadedAmmo != null ? Mathf.Max(0, stack.loadedAmmo.cartridgeCount) : 0;
        }

        private int GetReserveAmmoCount(Item ammoItem) {
            if (ammoItem == null || inventory == null || inventory.InventoryData == null) {
                return 0;
            }

            if (ammoItem is AmmoMagazineItem) {
                return GetReserveMagazineAmmoCount(ammoItem);
            }

            return GetReserveLooseAmmoCount(ammoItem);
        }

        private int GetReserveMagazineAmmoCount(Item ammoItem) {
            int count = 0;
            IReadOnlyList<InventoryEntry> entries = inventory.InventoryData.Entries;

            for (int i = 0; i < entries.Count; i++) {
                InventoryEntry entry = entries[i];

                if (entry == null || !entry.stack.IsValid || entry.stack.item != ammoItem) {
                    continue;
                }

                if (entry.stack.loadedAmmo == null) {
                    continue;
                }

                count += Mathf.Max(0, entry.stack.loadedAmmo.cartridgeCount);
            }

            return count;
        }

        private int GetReserveLooseAmmoCount(Item ammoItem) {
            int count = 0;
            IReadOnlyList<InventoryEntry> entries = inventory.InventoryData.Entries;

            for (int i = 0; i < entries.Count; i++) {
                InventoryEntry entry = entries[i];

                if (entry == null || !entry.stack.IsValid || entry.stack.item != ammoItem) {
                    continue;
                }

                count += Mathf.Max(1, entry.stack.quantity);
            }

            return count;
        }

        private Item GetDisplayedAmmoItem(ItemStack weaponStack, WeaponItem weaponItem) {
            if (weaponStack.loadedAmmo != null && weaponStack.loadedAmmo.ammoItem != null) {
                return weaponStack.loadedAmmo.ammoItem;
            }

            if (weaponItem == null || !weaponItem.UsesAmmo || inventory == null || inventory.InventoryData == null) {
                return null;
            }

            IReadOnlyList<ScriptableObject> compatibleAmmoItems = weaponItem.CompatibleAmmoItems;
            IReadOnlyList<InventoryEntry> entries = inventory.InventoryData.Entries;

            for (int i = 0; i < compatibleAmmoItems.Count; i++) {
                if (compatibleAmmoItems[i] is not Item compatibleAmmoItem) {
                    continue;
                }

                for (int j = 0; j < entries.Count; j++) {
                    InventoryEntry entry = entries[j];

                    if (entry == null || !entry.stack.IsValid || entry.stack.item != compatibleAmmoItem) {
                        continue;
                    }

                    if (compatibleAmmoItem is AmmoMagazineItem && GetLoadedAmmoCount(entry.stack) <= 0) {
                        continue;
                    }

                    return compatibleAmmoItem;
                }
            }

            return null;
        }

        private string GetLoadedAmmoLabel(Item ammoItem, WeaponItem weaponItem) {
            if (weaponItem == null || !weaponItem.UsesAmmo || ammoItem == null) {
                return "EMPTY";
            }

            return GetAssetNameLabel(ammoItem);
        }

        private string GetItemDisplayName(Item item) {
            string localizedName = item.displayName == null ? string.Empty : item.displayName.GetLocalizedString();

            if (!string.IsNullOrWhiteSpace(localizedName)) {
                return localizedName;
            }

            if (!string.IsNullOrWhiteSpace(item.id)) {
                return item.id;
            }

            return item.name;
        }

        private Texture2D GetItemIcon(Item item) {
            if (item.icon != null && item.icon.texture != null) {
                return item.icon.texture;
            }

            return fallbackItemIcon;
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
    }
}
