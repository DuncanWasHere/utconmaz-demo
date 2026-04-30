using UnityEngine;
using Utconmaz.Characters;
using Utconmaz.Items;

namespace Utconmaz.Player {
    [DisallowMultipleComponent]
    public class PlayerRenderer : ActorRenderer {
        [Header("First Person Model")]
        [Tooltip("Root object for first-person player arms, body, and weapon visuals.")]
        [SerializeField] private GameObject firstPersonRoot;

        [Tooltip("Attachment point used to spawn the first-person hand item model.")]
        [SerializeField] private Transform firstPersonHandItemBone;

        [Tooltip("If true, first-person visuals are shown.")]
        [SerializeField] private bool firstPersonVisible = true;

        private GameObject firstPersonHandItemInstance;

        protected override void OnDisable() {
            DestroySpawnedObject(ref firstPersonHandItemInstance);
            base.OnDisable();
        }

        public override void RebuildAllVisuals() {
            base.RebuildAllVisuals();
            ApplyFirstPersonVisibility();
            RefreshFirstPersonItemVisual();
        }

        public void SetFirstPersonVisible(bool visible) {
            firstPersonVisible = visible;
            ApplyFirstPersonVisibility();
            RefreshFirstPersonItemVisual();
        }

        protected override void OnEquipmentEquipped(EquipmentEquippedEvent equipmentEvent) {
            base.OnEquipmentEquipped(equipmentEvent);

            if (equipmentEvent.Equipment != Equipment || equipmentEvent.Slot != EquipSlot.Item) {
                return;
            }

            RefreshFirstPersonItemVisual();
        }

        protected override void OnEquipmentUnequipped(EquipmentUnequippedEvent equipmentEvent) {
            base.OnEquipmentUnequipped(equipmentEvent);

            if (equipmentEvent.Equipment != Equipment || equipmentEvent.Slot != EquipSlot.Item) {
                return;
            }

            RefreshFirstPersonItemVisual();
        }

        protected override void OnHolsterChanged(bool holstered) {
            base.OnHolsterChanged(holstered);
            RefreshFirstPersonItemVisual();
        }

        protected override bool ShouldSpawnThirdPersonItemVisual() {
            return false;
        }

        private void RefreshFirstPersonItemVisual() {
            DestroySpawnedObject(ref firstPersonHandItemInstance);

            if (!firstPersonVisible || CombatController != null && CombatController.IsHolstered) {
                return;
            }

            if (Equipment == null || !Equipment.TryGetEquipped(EquipSlot.Item, out ItemStack stack) || !stack.IsValid) {
                return;
            }

            if (stack.item == null || stack.item.model == null) {
                return;
            }

            if (firstPersonHandItemBone == null) {
                Debug.LogError($"PlayerRenderer on '{name}' cannot spawn first-person item '{GetItemLabel(stack.item)}' because no first-person hand item bone is assigned.", this);
                return;
            }

            firstPersonHandItemInstance = Instantiate(stack.item.model, firstPersonHandItemBone);
            firstPersonHandItemInstance.name = GetItemLabel(stack.item) + " (first-person)";
            firstPersonHandItemInstance.transform.localPosition = Vector3.zero;
            firstPersonHandItemInstance.transform.localRotation = Quaternion.identity;
            firstPersonHandItemInstance.transform.localScale = Vector3.one;

            ItemComponent itemComponent = firstPersonHandItemInstance.GetComponentInChildren<ItemComponent>(true);

            if (itemComponent != null) {
                itemComponent.SetStack(stack);
            }

            MarkSpawnedInstanceAsEquippedVisual(firstPersonHandItemInstance);
        }

        private void ApplyFirstPersonVisibility() {
            if (firstPersonRoot != null) {
                firstPersonRoot.SetActive(firstPersonVisible);
            }
        }
    }
}
