using UnityEngine;
using UnityEngine.UIElements;
using Utconmaz.Characters;
using Utconmaz.Items;
using Utconmaz.Player;

namespace Utconmaz.Interface {
    public partial class CharacterMenuController : MenuController {
        private const string PlayerTag = "Player";

        private enum CharacterMenuPage {
            Inventory,
            Stats,
            Map,
            Log
        }

        [Header("Preview Render Settings")]
        [Tooltip("Layer assigned to temporary character preview objects.")]
        [SerializeField] private int previewLayer = 31;

        [Tooltip("Render texture width in pixels.")]
        [SerializeField] [Min(16)] private int previewTextureWidth = 256;

        [Tooltip("Render texture height in pixels.")]
        [SerializeField] [Min(16)] private int previewTextureHeight = 320;

        [Tooltip("Camera distance from the preview model, in world units.")]
        [SerializeField] [Min(0.1f)] private float previewCameraDistance = 3.2f;

        [Tooltip("Camera height offset, in world units.")]
        [SerializeField] private float previewCameraHeight = 1.05f;

        [Tooltip("Preview camera field of view, in degrees.")]
        [SerializeField] [Range(10f, 90f)] private float previewFieldOfView = 32f;

        [Tooltip("Target height used when fitting the preview model, in world units.")]
        [SerializeField] [Min(0.1f)] private float previewTargetModelHeight = 1.8f;

        [Tooltip("If true, the character preview rotates slowly.")]
        [SerializeField] private bool rotatePreview;

        [Tooltip("Preview rotation speed, in degrees per second.")]
        [SerializeField] private float previewRotationSpeed = 12f;

        protected VisualElement root;
        protected GameObject playerObject;
        protected Inventory inventory;
        protected Equipment equipment;
        protected ActorStats actorStats;
        protected ActorRenderer actorRenderer;
        protected PlayerRenderer playerRenderer;

        private Button inventoryTabButton;
        private Button statsTabButton;
        private Button mapTabButton;
        private Button logTabButton;
        private Button closeButton;

        private VisualElement inventoryPageElement;
        private VisualElement statsPageElement;
        private VisualElement mapPageElement;
        private VisualElement logPageElement;

        private CharacterMenuPage activePage = CharacterMenuPage.Inventory;

        protected override void Initialize() {
            root = document.rootVisualElement;

            ResolvePlayerComponents();
            InitializeShell();

            InitializeCharacterPreview();
            InitializeInventoryTab();
            InitializeEquipmentTab();
            InitializeStatsTab();
            InitializeMapTab();
            InitializeLogTab();

            SetActivePage(CharacterMenuPage.Inventory);
        }

        protected override void CleanUp() {
            CleanUpLogTab();
            CleanUpMapTab();
            CleanUpStatsTab();
            CleanUpEquipmentTab();
            CleanUpInventoryTab();
            CleanUpCharacterPreview();
            CleanUpShell();

            root = null;
            playerObject = null;
            inventory = null;
            equipment = null;
            actorStats = null;
            actorRenderer = null;
            playerRenderer = null;
        }

        private void Update() {
            UpdateCharacterPreview();
            UpdateInventoryTab();
            UpdateEquipmentTab();
            UpdateStatsTab();
            UpdateMapTab();
            UpdateLogTab();
        }

        private void ResolvePlayerComponents() {
            playerObject = GameObject.FindGameObjectWithTag(PlayerTag);

            if (playerObject == null) {
                Debug.LogError($"CharacterMenuController: No GameObject with tag '{PlayerTag}' was found.", this);
                return;
            }

            inventory = playerObject.GetComponent<Inventory>();
            equipment = playerObject.GetComponent<Equipment>();
            actorStats = playerObject.GetComponent<ActorStats>();
            actorRenderer = playerObject.GetComponentInChildren<ActorRenderer>(true);
            playerRenderer = playerObject.GetComponentInChildren<PlayerRenderer>(true);

            if (inventory == null) {
                Debug.LogError($"CharacterMenuController: Player '{playerObject.name}' has no Inventory component.", playerObject);
            }

            if (equipment == null) {
                Debug.LogError($"CharacterMenuController: Player '{playerObject.name}' has no Equipment component.", playerObject);
            }

            if (actorStats == null) {
                Debug.LogError($"CharacterMenuController: Player '{playerObject.name}' has no ActorStats component.", playerObject);
            }

            if (actorRenderer == null) {
                Debug.LogWarning($"CharacterMenuController: Player '{playerObject.name}' has no ActorRenderer. Character preview will show a placeholder.", playerObject);
            }
        }

        private void InitializeShell() {
            inventoryTabButton = root.Q<Button>("character-tab-inventory");
            statsTabButton = root.Q<Button>("character-tab-stats");
            mapTabButton = root.Q<Button>("character-tab-map");
            logTabButton = root.Q<Button>("character-tab-log");
            closeButton = root.Q<Button>("character-menu-close-button");

            inventoryPageElement = root.Q<VisualElement>("character-page-inventory");
            statsPageElement = root.Q<VisualElement>("character-page-stats");
            mapPageElement = root.Q<VisualElement>("character-page-map");
            logPageElement = root.Q<VisualElement>("character-page-log");

            inventoryTabButton.clicked += OnInventoryTabClicked;
            statsTabButton.clicked += OnStatsTabClicked;
            mapTabButton.clicked += OnMapTabClicked;
            logTabButton.clicked += OnLogTabClicked;
            closeButton.clicked += OnCloseClicked;
        }

        private void CleanUpShell() {
            if (inventoryTabButton != null) {
                inventoryTabButton.clicked -= OnInventoryTabClicked;
            }

            if (statsTabButton != null) {
                statsTabButton.clicked -= OnStatsTabClicked;
            }

            if (mapTabButton != null) {
                mapTabButton.clicked -= OnMapTabClicked;
            }

            if (logTabButton != null) {
                logTabButton.clicked -= OnLogTabClicked;
            }

            if (closeButton != null) {
                closeButton.clicked -= OnCloseClicked;
            }

            inventoryTabButton = null;
            statsTabButton = null;
            mapTabButton = null;
            logTabButton = null;
            closeButton = null;

            inventoryPageElement = null;
            statsPageElement = null;
            mapPageElement = null;
            logPageElement = null;
        }

        private void OnInventoryTabClicked() {
            SetActivePage(CharacterMenuPage.Inventory);
        }

        private void OnStatsTabClicked() {
            SetActivePage(CharacterMenuPage.Stats);
        }

        private void OnMapTabClicked() {
            SetActivePage(CharacterMenuPage.Map);
        }

        private void OnLogTabClicked() {
            SetActivePage(CharacterMenuPage.Log);
        }

        private void OnCloseClicked() {
            MenuManager.Instance.ShowHudMenu();
        }

        private void SetActivePage(CharacterMenuPage page) {
            activePage = page;

            bool inventoryActive = activePage == CharacterMenuPage.Inventory;
            bool statsActive = activePage == CharacterMenuPage.Stats;
            bool mapActive = activePage == CharacterMenuPage.Map;
            bool logActive = activePage == CharacterMenuPage.Log;

            SetPageActive(inventoryPageElement, inventoryActive);
            SetPageActive(statsPageElement, statsActive);
            SetPageActive(mapPageElement, mapActive);
            SetPageActive(logPageElement, logActive);

            SetTabActive(inventoryTabButton, inventoryActive);
            SetTabActive(statsTabButton, statsActive);
            SetTabActive(mapTabButton, mapActive);
            SetTabActive(logTabButton, logActive);
        }

        private static void SetPageActive(VisualElement pageElement, bool active) {
            pageElement.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
            pageElement.EnableInClassList("is-active", active);
        }

        private static void SetTabActive(Button tabButton, bool active) {
            tabButton.EnableInClassList("is-active", active);
        }

        partial void InitializeCharacterPreview();
        partial void UpdateCharacterPreview();
        partial void CleanUpCharacterPreview();

        partial void InitializeInventoryTab();
        partial void UpdateInventoryTab();
        partial void CleanUpInventoryTab();

        partial void InitializeEquipmentTab();
        partial void UpdateEquipmentTab();
        partial void CleanUpEquipmentTab();

        partial void InitializeStatsTab();
        partial void UpdateStatsTab();
        partial void CleanUpStatsTab();

        partial void InitializeMapTab();
        partial void UpdateMapTab();
        partial void CleanUpMapTab();

        partial void InitializeLogTab();
        partial void UpdateLogTab();
        partial void CleanUpLogTab();
    }
}
