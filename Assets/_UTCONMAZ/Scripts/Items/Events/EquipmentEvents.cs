using UnityEngine;

namespace Utconmaz.Items {
    public readonly struct EquipmentEquippedEvent {
        public readonly Equipment Equipment;
        public readonly GameObject Actor;
        public readonly EquipSlot Slot;
        public readonly ItemStack Stack;
        public readonly ItemStack? PreviousStack;

        public EquipmentEquippedEvent(
            Equipment equipment,
            GameObject actor,
            EquipSlot slot,
            ItemStack stack,
            ItemStack? previousStack
        ) {
            Equipment = equipment;
            Actor = actor;
            Slot = slot;
            Stack = stack;
            PreviousStack = previousStack;
        }
    }

    public readonly struct EquipmentUnequippedEvent {
        public readonly Equipment Equipment;
        public readonly GameObject Actor;
        public readonly EquipSlot Slot;
        public readonly ItemStack PreviousStack;

        public EquipmentUnequippedEvent(
            Equipment equipment,
            GameObject actor,
            EquipSlot slot,
            ItemStack previousStack
        ) {
            Equipment = equipment;
            Actor = actor;
            Slot = slot;
            PreviousStack = previousStack;
        }
    }
}
