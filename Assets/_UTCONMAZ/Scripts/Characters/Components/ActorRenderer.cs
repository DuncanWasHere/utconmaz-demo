using System;
using System.Collections.Generic;
using UnityEngine;
using Utconmaz.Items;

namespace Utconmaz.Characters {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Equipment))]
    public class ActorRenderer : MonoBehaviour {
        [Header("Body Parts")]
        [Tooltip("Base naked character mesh renderers hidden by equipped apparel.")]
        [SerializeField] private List<ActorBodyPartBinding> bodyPartBindings = new();

        [Header("Accessories")]
        [Tooltip("Attachment points used by spawned equipped visuals like hats, backpacks, and held items.")]
        [SerializeField] private List<ActorAccessoryBinding> accessoryBindings = new();

        private Equipment equipment;
        private ActorCombatController combatController;
        private bool thirdPersonVisible = true;

        protected Equipment Equipment => equipment;
        protected ActorCombatController CombatController => combatController;
        protected bool ThirdPersonVisible => thirdPersonVisible;

        private void Awake() {
            ResolveComponents();
            EnsureBindings();
            CacheDefaultRendererStates();
        }

        protected virtual void OnEnable() {
            ResolveComponents();

            equipment.Equipped += OnEquipmentEquipped;
            equipment.Unequipped += OnEquipmentUnequipped;

            if (combatController != null) {
                combatController.HolsterChanged += OnHolsterChanged;
            }

            RebuildAllVisuals();
        }

        protected virtual void OnDisable() {
            if (combatController != null) {
                combatController.HolsterChanged -= OnHolsterChanged;
            }

            if (equipment != null) {
                equipment.Equipped -= OnEquipmentEquipped;
                equipment.Unequipped -= OnEquipmentUnequipped;
            }

            ClearAllSpawnedVisuals();
            RestoreAllBaseRenderers();
        }

        private void OnValidate() {
            EnsureBindings();
            SyncBindingNames();
        }

        public virtual void RebuildAllVisuals() {
            for (int i = 0; i < accessoryBindings.Count; i++) {
                RefreshAccessoryVisual(accessoryBindings[i].slot);
            }

            RefreshBaseRendererVisibility();
            ApplySpawnedInstanceVisibility();
        }

        protected void SetThirdPersonVisible(bool visible) {
            thirdPersonVisible = visible;
            RefreshBaseRendererVisibility();
            ApplySpawnedInstanceVisibility();
        }

        protected virtual void OnEquipmentEquipped(EquipmentEquippedEvent equipmentEvent) {
            if (equipmentEvent.Equipment != equipment) {
                return;
            }

            RefreshSlotVisual(equipmentEvent.Slot);
        }

        protected virtual void OnEquipmentUnequipped(EquipmentUnequippedEvent equipmentEvent) {
            if (equipmentEvent.Equipment != equipment) {
                return;
            }

            RefreshSlotVisual(equipmentEvent.Slot);
        }

        protected virtual void OnHolsterChanged(bool holstered) {
            RefreshAccessoryVisual(EquipSlot.Item);
            ApplySpawnedInstanceVisibility();
        }

        protected virtual bool ShouldSpawnThirdPersonItemVisual() {
            return true;
        }

        private void ResolveComponents() {
            if (equipment == null) {
                equipment = GetComponent<Equipment>();
            }

            if (combatController == null) {
                combatController = GetComponent<ActorCombatController>();
            }
        }

        private void RefreshSlotVisual(EquipSlot slot) {
            if (IsBodyPartSlot(slot)) {
                RefreshBaseRendererVisibility();
                return;
            }

            RefreshAccessoryVisual(slot);
            ApplySpawnedInstanceVisibility();
        }

        private void RefreshAccessoryVisual(EquipSlot slot) {
            ActorAccessoryBinding binding = GetAccessoryBinding(slot);

            if (binding == null) {
                return;
            }

            DestroySpawnedObject(ref binding.spawnedInstance);

            if (equipment == null || !equipment.TryGetEquipped(slot, out ItemStack stack) || !stack.IsValid) {
                return;
            }

            if (slot == EquipSlot.Item) {
                if (ShouldSpawnThirdPersonItemVisual()) {
                    SpawnItemVisual(binding, stack);
                }

                return;
            }

            if (stack.item is ApparelItem apparelItem) {
                SpawnAccessoryVisual(binding, apparelItem);
            }
        }

        private void SpawnItemVisual(ActorAccessoryBinding binding, ItemStack stack) {
            if (stack.item == null || stack.item.model == null) {
                return;
            }

            if (binding.attachmentPoint == null) {
                Debug.LogError($"ActorRenderer on '{name}' cannot spawn item '{GetItemLabel(stack.item)}' because slot '{binding.slot}' has no attachment point.", this);
                return;
            }

            binding.spawnedInstance = Instantiate(stack.item.model, binding.attachmentPoint);
            binding.spawnedInstance.transform.localPosition = Vector3.zero;
            binding.spawnedInstance.transform.localRotation = Quaternion.identity;
            binding.spawnedInstance.transform.localScale = Vector3.one;

            ItemComponent itemComponent = binding.spawnedInstance.GetComponentInChildren<ItemComponent>(true);

            if (itemComponent != null) {
                itemComponent.SetStack(stack);
            }

            MarkSpawnedInstanceAsEquippedVisual(binding.spawnedInstance);
            binding.spawnedInstance.SetActive(ShouldShowItemVisual());
        }

        private void SpawnAccessoryVisual(ActorAccessoryBinding binding, ApparelItem apparelItem) {
            if (apparelItem.equipModel == null) {
                return;
            }

            if (binding.attachmentPoint == null) {
                Debug.LogError($"ActorRenderer on '{name}' cannot spawn accessory '{GetItemLabel(apparelItem)}' because slot '{binding.slot}' has no attachment point.", this);
                return;
            }

            binding.spawnedInstance = Instantiate(apparelItem.equipModel, binding.attachmentPoint);
            binding.spawnedInstance.transform.localPosition = Vector3.zero;
            binding.spawnedInstance.transform.localRotation = Quaternion.identity;
            binding.spawnedInstance.transform.localScale = Vector3.one;

            ItemComponent itemComponent = binding.spawnedInstance.GetComponentInChildren<ItemComponent>(true);

            if (itemComponent != null) {
                itemComponent.TryAssignAsset(apparelItem);
            }

            MarkSpawnedInstanceAsEquippedVisual(binding.spawnedInstance);
            binding.spawnedInstance.SetActive(thirdPersonVisible);
        }

        private void RefreshBaseRendererVisibility() {
            for (int i = 0; i < bodyPartBindings.Count; i++) {
                ActorBodyPartBinding binding = bodyPartBindings[i];

                if (binding.baseRenderer == null) {
                    continue;
                }

                bool visible = thirdPersonVisible && !ShouldHideBaseRenderer(binding.slot);
                binding.baseRenderer.enabled = visible && binding.baseRendererDefaultEnabled;
            }
        }

        private bool ShouldHideBaseRenderer(EquipSlot slot) {
            return equipment != null &&
                   equipment.TryGetEquipped(slot, out ItemStack stack) &&
                   stack.IsValid &&
                   stack.item is ApparelItem;
        }

        private void ApplySpawnedInstanceVisibility() {
            for (int i = 0; i < accessoryBindings.Count; i++) {
                ActorAccessoryBinding binding = accessoryBindings[i];

                if (binding.spawnedInstance == null) {
                    continue;
                }

                bool visible = binding.slot == EquipSlot.Item
                    ? ShouldShowItemVisual()
                    : thirdPersonVisible;

                binding.spawnedInstance.SetActive(visible);
            }
        }

        private void ClearAllSpawnedVisuals() {
            for (int i = 0; i < accessoryBindings.Count; i++) {
                ActorAccessoryBinding binding = accessoryBindings[i];
                DestroySpawnedObject(ref binding.spawnedInstance);
            }
        }

        private void RestoreAllBaseRenderers() {
            for (int i = 0; i < bodyPartBindings.Count; i++) {
                ActorBodyPartBinding binding = bodyPartBindings[i];

                if (binding.baseRenderer != null) {
                    binding.baseRenderer.enabled = binding.baseRendererDefaultEnabled;
                }
            }
        }

        private void CacheDefaultRendererStates() {
            for (int i = 0; i < bodyPartBindings.Count; i++) {
                ActorBodyPartBinding binding = bodyPartBindings[i];
                binding.baseRendererDefaultEnabled = binding.baseRenderer == null || binding.baseRenderer.enabled;
            }
        }

        protected static void DestroySpawnedObject(ref GameObject instance) {
            if (instance == null) {
                return;
            }

            if (Application.isPlaying) {
                Destroy(instance);
            } else {
                DestroyImmediate(instance);
            }

            instance = null;
        }

        private ActorAccessoryBinding GetAccessoryBinding(EquipSlot slot) {
            for (int i = 0; i < accessoryBindings.Count; i++) {
                if (accessoryBindings[i].slot == slot) {
                    return accessoryBindings[i];
                }
            }

            return null;
        }

        private void EnsureBindings() {
            bodyPartBindings ??= new List<ActorBodyPartBinding>();
            accessoryBindings ??= new List<ActorAccessoryBinding>();

            EnsureBodyPartBinding(EquipSlot.Head);
            EnsureBodyPartBinding(EquipSlot.Torso);
            EnsureBodyPartBinding(EquipSlot.Legs);
            EnsureBodyPartBinding(EquipSlot.Hands);
            EnsureBodyPartBinding(EquipSlot.Feet);

            EnsureAccessoryBinding(EquipSlot.Hat);
            EnsureAccessoryBinding(EquipSlot.Backpack);
            EnsureAccessoryBinding(EquipSlot.Item);

            RemoveInvalidBodyPartBindings();
            RemoveInvalidAccessoryBindings();
        }

        private void EnsureBodyPartBinding(EquipSlot slot) {
            for (int i = 0; i < bodyPartBindings.Count; i++) {
                if (bodyPartBindings[i].slot == slot) {
                    return;
                }
            }

            bodyPartBindings.Add(new ActorBodyPartBinding {
                slot = slot,
                editorName = slot.ToString()
            });
        }

        private void EnsureAccessoryBinding(EquipSlot slot) {
            for (int i = 0; i < accessoryBindings.Count; i++) {
                if (accessoryBindings[i].slot == slot) {
                    return;
                }
            }

            accessoryBindings.Add(new ActorAccessoryBinding {
                slot = slot,
                editorName = slot.ToString()
            });
        }

        private void RemoveInvalidBodyPartBindings() {
            for (int i = bodyPartBindings.Count - 1; i >= 0; i--) {
                if (IsBodyPartSlot(bodyPartBindings[i].slot)) {
                    continue;
                }

                bodyPartBindings.RemoveAt(i);
            }
        }

        private void RemoveInvalidAccessoryBindings() {
            for (int i = accessoryBindings.Count - 1; i >= 0; i--) {
                if (IsAccessorySlot(accessoryBindings[i].slot)) {
                    continue;
                }

                accessoryBindings.RemoveAt(i);
            }
        }

        private void SyncBindingNames() {
            for (int i = 0; i < bodyPartBindings.Count; i++) {
                bodyPartBindings[i].editorName = bodyPartBindings[i].slot.ToString();
            }

            for (int i = 0; i < accessoryBindings.Count; i++) {
                accessoryBindings[i].editorName = accessoryBindings[i].slot.ToString();
            }
        }

        private static bool IsBodyPartSlot(EquipSlot slot) {
            switch (slot) {
                case EquipSlot.Head:
                case EquipSlot.Torso:
                case EquipSlot.Legs:
                case EquipSlot.Hands:
                case EquipSlot.Feet:
                    return true;

                default:
                    return false;
            }
        }

        private static bool IsAccessorySlot(EquipSlot slot) {
            switch (slot) {
                case EquipSlot.Hat:
                case EquipSlot.Backpack:
                case EquipSlot.Item:
                    return true;

                default:
                    return false;
            }
        }

        protected static string GetItemLabel(Item item) {
            if (item == null) {
                return "<null>";
            }

            if (!string.IsNullOrWhiteSpace(item.id)) {
                return item.id;
            }

            return item.name;
        }

        protected static void MarkSpawnedInstanceAsEquippedVisual(GameObject spawnedInstance) {
            ItemComponent[] itemComponents = spawnedInstance.GetComponentsInChildren<ItemComponent>(true);

            for (int i = 0; i < itemComponents.Length; i++) {
                itemComponents[i].SetEquippedVisual(true);
            }
        }

        protected bool ShouldShowItemVisual() {
            return thirdPersonVisible && (combatController == null || !combatController.IsHolstered);
        }
    }

    [Serializable]
    public sealed class ActorBodyPartBinding {
        [HideInInspector] public string editorName;

        public EquipSlot slot;
        public Renderer baseRenderer;

        [NonSerialized] public bool baseRendererDefaultEnabled = true;
    }

    [Serializable]
    public sealed class ActorAccessoryBinding {
        [HideInInspector] public string editorName;

        public EquipSlot slot;
        public Transform attachmentPoint;

        [NonSerialized] public GameObject spawnedInstance;
    }
}
