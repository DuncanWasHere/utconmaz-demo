using System;
using System.Collections.Generic;
using UnityEngine;
using Utconmaz.Core;

namespace Utconmaz.Items {
    public class Equipment : MonoBehaviour {
        [Header("Equipped Items")]
        [Tooltip("Equipped item stacks, indexed by EquipSlot.")]
        [SerializeField] private List<EquippedSlot> equippedSlots = new();

        public IReadOnlyList<EquippedSlot> EquippedSlots => equippedSlots;

        public event Action Changed;
        public event Action<EquipmentEquippedEvent> Equipped;
        public event Action<EquipmentUnequippedEvent> Unequipped;

        private void Awake() {
            EnsureSlotList();
        }

        private void OnValidate() {
            EnsureSlotList();
            SyncSlotNames();
        }

        public bool TryGetEquipped(EquipSlot slot, out ItemStack stack) {
            EnsureSlotList();

            int index = (int)slot;

            if (!equippedSlots[index].hasItem) {
                stack = default;
                return false;
            }

            stack = equippedSlots[index].stack;
            return true;
        }

        public bool TryGetEquippedApparel(EquipSlot slot, out ItemStack stack) {
            if (slot == EquipSlot.Item) {
                stack = default;
                return false;
            }

            if (!TryGetEquipped(slot, out stack)) {
                return false;
            }

            return stack.item is ApparelItem;
        }

        public bool TryGetHandItem(out ItemStack stack) {
            return TryGetEquipped(EquipSlot.Item, out stack);
        }

        public bool TrySetEquippedStack(EquipSlot slot, ItemStack stack) {
            EnsureSlotList();

            int index = (int)slot;

            if (!equippedSlots[index].hasItem || !stack.IsValid) {
                return false;
            }

            if (!CanEquipInSlot(slot, stack)) {
                return false;
            }

            equippedSlots[index].stack = ForceSingleItem(stack);
            Changed?.Invoke();
            return true;
        }

        public bool TrySetHandItem(ItemStack stack) {
            return TrySetEquippedStack(EquipSlot.Item, stack);
        }

        public ItemStack? Equip(EquipSlot slot, ItemStack stack) {
            EnsureSlotList();

            if (!stack.IsValid) {
                Debug.LogError($"EquipmentComponent on '{name}' was given an invalid stack for slot '{slot}'.", this);
                return stack;
            }

            if (!CanEquipInSlot(slot, stack)) {
                return stack;
            }

            int index = (int)slot;
            ItemStack? previousStack = equippedSlots[index].hasItem ? equippedSlots[index].stack : null;

            equippedSlots[index].stack = ForceSingleItem(stack);
            equippedSlots[index].hasItem = true;

            RaiseEquipped(slot, equippedSlots[index].stack, previousStack);
            Changed?.Invoke();

            return previousStack;
        }

        public ItemStack? Unequip(EquipSlot slot) {
            EnsureSlotList();
            return UnequipInternal(slot, true);
        }

        public ItemStack? EquipApparel(ItemStack stack, EquipSlot slot) {
            return Equip(slot, stack);
        }

        public ItemStack? UnequipApparel(EquipSlot slot) {
            if (slot == EquipSlot.Item) {
                return null;
            }

            return Unequip(slot);
        }

        public ItemStack? EquipHand(ItemStack stack) {
            return Equip(EquipSlot.Item, stack);
        }

        public ItemStack? UnequipHand() {
            return Unequip(EquipSlot.Item);
        }

        private bool CanEquipInSlot(EquipSlot slot, ItemStack stack) {
            if (slot == EquipSlot.Item) {
                return true;
            }

            if (stack.item is not ApparelItem apparelItem) {
                Debug.LogError($"EquipmentComponent on '{name}' cannot equip '{GetItemLabel(stack.item)}' in slot '{slot}' because it is not an ApparelItem.", this);
                return false;
            }

            if (apparelItem.equipSlot != slot) {
                Debug.LogError($"EquipmentComponent on '{name}' cannot equip '{GetItemLabel(stack.item)}' in slot '{slot}' because it belongs in slot '{apparelItem.equipSlot}'.", this);
                return false;
            }

            return true;
        }

        private ItemStack? UnequipInternal(EquipSlot slot, bool invokeChanged) {
            int index = (int)slot;

            if (!equippedSlots[index].hasItem) {
                return null;
            }

            ItemStack previousStack = equippedSlots[index].stack;
            equippedSlots[index].stack = default;
            equippedSlots[index].hasItem = false;

            RaiseUnequipped(slot, previousStack);

            if (invokeChanged) {
                Changed?.Invoke();
            }

            return previousStack;
        }

        private void RaiseEquipped(EquipSlot slot, ItemStack stack, ItemStack? previousStack) {
            EquipmentEquippedEvent equipmentEvent = new(this, gameObject, slot, stack, previousStack);
            Equipped?.Invoke(equipmentEvent);
            GameplayEvents.Raise(equipmentEvent);
        }

        private void RaiseUnequipped(EquipSlot slot, ItemStack previousStack) {
            EquipmentUnequippedEvent equipmentEvent = new(this, gameObject, slot, previousStack);
            Unequipped?.Invoke(equipmentEvent);
            GameplayEvents.Raise(equipmentEvent);
        }

        private static ItemStack ForceSingleItem(ItemStack stack) {
            stack.quantity = 1;
            return stack;
        }

        private void EnsureSlotList() {
            int slotCount = Enum.GetValues(typeof(EquipSlot)).Length;

            equippedSlots ??= new List<EquippedSlot>(slotCount);

            while (equippedSlots.Count < slotCount) {
                equippedSlots.Add(new EquippedSlot());
            }

            while (equippedSlots.Count > slotCount) {
                equippedSlots.RemoveAt(equippedSlots.Count - 1);
            }
        }

        private void SyncSlotNames() {
            for (int i = 0; i < equippedSlots.Count; i++) {
                equippedSlots[i].slot = (EquipSlot)i;
            }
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
