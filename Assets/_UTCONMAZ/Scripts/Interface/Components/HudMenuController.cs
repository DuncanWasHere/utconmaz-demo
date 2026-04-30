using UnityEngine;
using UnityEngine.UIElements;
using Utconmaz.Items;

namespace Utconmaz.Interface {
    [RequireComponent(typeof(UIDocument))]
    public partial class HudMenuController : MenuController {
        [Header("Player Lookup")]
        [Tooltip("Tag used to find the player GameObject.")]
        public string playerTag = "Player";

        [Tooltip("Fallback icon used when the equipped item has no icon assigned.")]
        public Texture2D fallbackItemIcon;

        [Header("Placeholder Attributes")]
        [Tooltip("Placeholder health value until the player health system exists.")]
        public float placeholderHealth = 100f;

        [Tooltip("Placeholder maximum health value until the player health system exists.")]
        public float placeholderMaxHealth = 100f;

        [Tooltip("Placeholder stamina value until the player stamina system exists.")]
        public float placeholderStamina = 100f;

        [Tooltip("Placeholder maximum stamina value until the player stamina system exists.")]
        public float placeholderMaxStamina = 100f;

        [Header("Placeholder Equipment")]
        [Tooltip("Placeholder crosshair spread in panel pixels until weapon accuracy is implemented.")]
        public float placeholderWeaponSpread;

        [Tooltip("Placeholder maximum crosshair spread in panel pixels until weapon accuracy is implemented.")]
        public float placeholderWeaponMaxSpread = 24f;

        private VisualElement root;
        private AttributeMeter healthMeter;
        private AttributeMeter staminaMeter;
        private Compass compass;
        private Crosshair crosshair;
        private EquipmentPanel equipmentPanel;
        private StatusEffectTray statusEffectTray;
        private InteractionPromptStack promptStack;

        private GameObject playerObject;
        private Inventory inventory;
        private Equipment equipment;
        private Camera viewCamera;

        private void Update() {
            if (root == null) {
                return;
            }

            ResolveRuntimeReferences();
            UpdateHudAttributes();
            UpdateHudCrosshair();
            UpdateCompass();
            UpdatePromptController();
        }

        protected override void Initialize() {
            root = document.rootVisualElement;

            healthMeter = root.Q<AttributeMeter>("health-meter");
            staminaMeter = root.Q<AttributeMeter>("stamina-meter");
            compass = root.Q<Compass>("hud-compass");
            crosshair = root.Q<Crosshair>("hud-crosshair");
            equipmentPanel = root.Q<EquipmentPanel>("weapon-readout");
            statusEffectTray = root.Q<StatusEffectTray>("status-effects");
            promptStack = root.Q<InteractionPromptStack>("interaction-prompts");

            if (root == null || healthMeter == null || staminaMeter == null || compass == null || crosshair == null ||
                equipmentPanel == null || statusEffectTray == null || promptStack == null) {
                Debug.LogError("HudMenuController: HUD UXML is missing one or more required named elements.", this);
                return;
            }

            ResolveRuntimeReferences();
            InitializeHudAttributes();
            InitializeHudCrosshair();
            UpdateHudAttributes();
            UpdateHudCrosshair();
            RefreshEquipmentPanel();
            ClearStatusEffects();

            InitializePromptController();
        }

        protected override void CleanUp() {
            CleanUpPromptController();
            CleanUpHudCrosshair();
            CleanUpHudAttributes();

            if (inventory != null) {
                inventory.Changed -= OnInventoryChanged;
            }

            if (equipment != null) {
                equipment.Changed -= OnEquipmentChanged;
            }

            root = null;
            healthMeter = null;
            staminaMeter = null;
            compass = null;
            crosshair = null;
            equipmentPanel = null;
            statusEffectTray = null;
            promptStack = null;

            playerObject = null;
            inventory = null;
            equipment = null;
            viewCamera = null;
        }

        private void ResolveRuntimeReferences() {
            if (viewCamera == null) {
                viewCamera = Camera.main;
            }

            if (playerObject == null) {
                playerObject = GameObject.FindGameObjectWithTag(playerTag);

                if (playerObject == null) {
                    Debug.LogError($"HudMenuController: No GameObject with tag '{playerTag}' was found.", this);
                    return;
                }
            }

            ResolveHudAttributeReferences();
            ResolveInventoryReference();
            ResolveEquipmentReference();
        }

        private void ResolveInventoryReference() {
            Inventory resolvedInventory = playerObject.GetComponentInChildren<Inventory>();

            if (resolvedInventory == inventory) {
                return;
            }

            if (inventory != null) {
                inventory.Changed -= OnInventoryChanged;
            }

            inventory = resolvedInventory;

            if (inventory == null) {
                Debug.LogError($"HudMenuController: Player '{playerObject.name}' has no Inventory component.", playerObject);
                RefreshEquipmentPanel();
                return;
            }

            inventory.Changed += OnInventoryChanged;
            RefreshEquipmentPanel();
        }

        private void ResolveEquipmentReference() {
            Equipment resolvedEquipment = playerObject.GetComponentInChildren<Equipment>();

            if (resolvedEquipment == equipment) {
                return;
            }

            if (equipment != null) {
                equipment.Changed -= OnEquipmentChanged;
            }

            equipment = resolvedEquipment;

            if (equipment == null) {
                Debug.LogError($"HudMenuController: Player '{playerObject.name}' has no Equipment component.", playerObject);
                equipmentPanel.ClearReadout();
                crosshair.style.display = DisplayStyle.None;
                return;
            }

            equipment.Changed += OnEquipmentChanged;
            RefreshEquipmentPanel();
            UpdateHudCrosshair();
        }

        private void OnInventoryChanged() {
            RefreshEquipmentPanel();
        }

        private void UpdateCompass() {
            if (compass == null) {
                return;
            }

            if (viewCamera != null) {
                compass.SetHeading(viewCamera.transform.eulerAngles.y);
                return;
            }

            if (playerObject != null) {
                compass.SetHeading(playerObject.transform.eulerAngles.y);
            }
        }

        private void ClearStatusEffects() {
            statusEffectTray.ClearEffects();
        }

        partial void InitializeHudAttributes();
        partial void UpdateHudAttributes();
        partial void CleanUpHudAttributes();
        partial void ResolveHudAttributeReferences();

        partial void InitializeHudCrosshair();
        partial void UpdateHudCrosshair();
        partial void CleanUpHudCrosshair();

        partial void InitializePromptController();
        partial void UpdatePromptController();
        partial void CleanUpPromptController();
    }
}
