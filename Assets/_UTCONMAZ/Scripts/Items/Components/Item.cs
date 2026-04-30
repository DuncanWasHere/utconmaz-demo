using UnityEngine;
using Utconmaz.Core;

namespace Utconmaz.Items {
    [RequireComponent(typeof(Interactable))]
    public abstract class ItemComponent : MonoBehaviour {
        public const string TakeInteractionId = "take";
        public const string EquipInteractionId = "equip";

        [Header("Stack")]
        [Tooltip("Current item condition from 0 to 1, where 1 is pristine and 0 is broken.")]
        [SerializeField, Range(0f, 1f)] private float condition = 1f;

        private Interactable interactable;
        private bool equippedVisual;

        protected abstract Item Asset { get; }

        public float Condition => Mathf.Clamp01(condition);
        public bool IsEquippedVisual => equippedVisual;

        protected virtual void Awake() {
            ResolveInteractable();
            ClampRuntimeValues();
            SyncInteractionState();
        }

        protected virtual void OnEnable() {
            ResolveInteractable();

            if (!equippedVisual) {
                GameplayEvents.Subscribe<InteractionPerformedEvent>(OnInteractionPerformed);
            }

            SyncInteractionState();
        }

        protected virtual void OnDisable() {
            GameplayEvents.Unsubscribe<InteractionPerformedEvent>(OnInteractionPerformed);
        }

        protected virtual void OnValidate() {
            ClampRuntimeValues();
            ResolveInteractable();
            SyncInteractionState();
        }

        public virtual ItemStack CreateStack() {
            return new ItemStack(Asset, 1, Condition);
        }

        public virtual void SetStack(ItemStack stack) {
            if (!stack.IsValid) {
                Debug.LogError($"ItemComponent on '{name}' was given an invalid stack.", this);
                return;
            }

            if (!TryAssignAsset(stack.item)) {
                Debug.LogError($"ItemComponent on '{name}' cannot represent item '{GetItemLabel(stack.item)}'.", this);
                return;
            }

            condition = Mathf.Clamp01(stack.condition);
            SyncInteractionState();
        }

        public void SetEquippedVisual(bool equipped) {
            equippedVisual = equipped;
            SyncInteractionState();
            SetEquippedPhysics(equipped);
        }

        public abstract bool TryAssignAsset(Item item);

        protected virtual EquipSlot GetDirectEquipSlot() {
            if (Asset is ApparelItem apparelItem) {
                return apparelItem.equipSlot;
            }

            return EquipSlot.Item;
        }

        protected virtual bool CanDirectEquip() {
            return Asset is WeaponItem or ApparelItem;
        }

        private void ResolveInteractable() {
            interactable ??= GetComponent<Interactable>();
        }

        private void ClampRuntimeValues() {
            condition = Mathf.Clamp01(condition);
        }

        private void SyncInteractionState() {
            if (interactable == null) {
                return;
            }

            interactable.enabled = !equippedVisual;

            Interaction pickupInteraction = interactable.GetInteraction(TakeInteractionId);

            if (pickupInteraction != null) {
                pickupInteraction.enabled = !equippedVisual;
            }

            Interaction equipInteraction = interactable.GetInteraction(EquipInteractionId);

            if (equipInteraction != null) {
                equipInteraction.enabled = !equippedVisual && CanDirectEquip();
            }
        }

        private void SetEquippedPhysics(bool equipped) {
            Rigidbody[] rigidbodies = GetComponentsInChildren<Rigidbody>(true);

            for (int i = 0; i < rigidbodies.Length; i++) {
                Rigidbody rigidbody = rigidbodies[i];

                if (equipped && !rigidbody.isKinematic) {
                    rigidbody.linearVelocity = Vector3.zero;
                    rigidbody.angularVelocity = Vector3.zero;
                }

                rigidbody.isKinematic = equipped;
            }
        }

        private void OnInteractionPerformed(InteractionPerformedEvent interactionEvent) {
            if (equippedVisual || interactionEvent.Interactable != interactable) {
                return;
            }

            if (interactionEvent.Interaction == null) {
                return;
            }

            if (interactionEvent.Interaction.Id == TakeInteractionId) {
                Pickup(interactionEvent.Interactor);
                return;
            }

            if (interactionEvent.Interaction.Id == EquipInteractionId) {
                EquipDirectly(interactionEvent.Interactor);
            }
        }

        private void Pickup(GameObject interactor) {
            if (!TryGetInventory(interactor, out Inventory inventory)) {
                Debug.LogError($"ItemComponent on '{name}' cannot be picked up because interactor '{GetInteractorLabel(interactor)}' has no Inventory.", this);
                return;
            }

            ItemStack stack = CreateStack();
            int added = inventory.Add(stack);

            if (added < 1) {
                Debug.LogWarning($"ItemComponent on '{name}' could not be picked up because the inventory could not accept '{GetItemLabel(stack.item)}'.", this);
                return;
            }

            Destroy(gameObject);
        }

        private void EquipDirectly(GameObject interactor) {
            if (!CanDirectEquip()) {
                return;
            }

            if (!TryGetEquipment(interactor, out Equipment equipment)) {
                Debug.LogError($"ItemComponent on '{name}' cannot be equipped because interactor '{GetInteractorLabel(interactor)}' has no Equipment.", this);
                return;
            }

            TryGetInventory(interactor, out Inventory inventory);

            ItemStack stack = CreateStack();
            EquipSlot targetSlot = GetDirectEquipSlot();
            ItemStack? displacedStack = equipment.Equip(targetSlot, stack);

            if (displacedStack.HasValue && displacedStack.Value.IsValid) {
                StoreOrDropStack(interactor, inventory, displacedStack.Value);
            }

            Destroy(gameObject);
        }

        private void StoreOrDropStack(GameObject interactor, Inventory inventory, ItemStack stack) {
            if (inventory != null) {
                int added = inventory.Add(stack);

                if (added >= stack.quantity) {
                    return;
                }

                if (added > 0) {
                    stack.quantity -= added;
                }
            }

            DropStack(interactor, stack);
        }

        private void DropStack(GameObject interactor, ItemStack stack) {
            if (!stack.IsValid || stack.item == null) {
                return;
            }

            if (stack.item.model == null) {
                Debug.LogWarning($"ItemComponent on '{name}' cannot drop '{GetItemLabel(stack.item)}' because the item has no model prefab.", this);
                return;
            }

            Transform dropTransform = interactor != null ? interactor.transform : transform;
            Vector3 dropPosition = GetDropPosition(interactor, dropTransform);
            Quaternion dropRotation = Quaternion.Euler(0f, dropTransform.eulerAngles.y, 0f);

            GameObject droppedObject = Instantiate(stack.item.model, dropPosition, dropRotation);
            droppedObject.name = GetItemLabel(stack.item);

            ItemComponent droppedItem = droppedObject.GetComponentInChildren<ItemComponent>(true);

            if (droppedItem == null) {
                Debug.LogWarning($"Dropped item prefab '{droppedObject.name}' has no ItemComponent, so it cannot be picked up again.", droppedObject);
                return;
            }

            droppedItem.enabled = true;
            droppedItem.SetStack(stack);
            droppedItem.SetEquippedVisual(false);
        }

        private static Vector3 GetDropPosition(GameObject interactor, Transform fallbackTransform) {
            if (interactor == null) {
                return fallbackTransform.position;
            }

            Renderer renderer = interactor.GetComponentInChildren<Renderer>();

            if (renderer != null) {
                return renderer.bounds.center;
            }

            return interactor.transform.position;
        }

        private static bool TryGetInventory(GameObject interactor, out Inventory inventory) {
            inventory = null;

            if (interactor == null) {
                return false;
            }

            inventory = interactor.GetComponentInParent<Inventory>();

            if (inventory != null) {
                return true;
            }

            inventory = interactor.GetComponentInChildren<Inventory>();
            return inventory != null;
        }

        private static bool TryGetEquipment(GameObject interactor, out Equipment equipment) {
            equipment = null;

            if (interactor == null) {
                return false;
            }

            equipment = interactor.GetComponentInParent<Equipment>();

            if (equipment != null) {
                return true;
            }

            equipment = interactor.GetComponentInChildren<Equipment>();
            return equipment != null;
        }

        private static string GetInteractorLabel(GameObject interactor) {
            return interactor != null ? interactor.name : "<null>";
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
    }
}
