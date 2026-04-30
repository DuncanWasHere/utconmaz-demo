using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Utconmaz.Characters;
using Utconmaz.Core;
using Utconmaz.Player;

namespace Utconmaz.Interface {
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuManager : MonoBehaviour {
        [Header("Death")]
        [Tooltip("Scene loaded after the player dies.")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Tooltip("Delay before returning to the main menu after player death.")]
        [SerializeField] private float playerDeathMainMenuDelay = 2f;

        private float previousTimeScale = 1f;

        private MenuController activeController;
        private MenuMode activeMenuMode;
        private UIDocument document;
        private Coroutine playerDeathRoutine;

        public static MenuManager Instance { get; private set; }

        private void Awake() {
            Instance = this;
            document = GetComponent<UIDocument>();

            Controls.uiActionMap.Enable();

            ShowHudMenu();
        }

        private void OnEnable() {
            GameplayEvents.Subscribe<DeathEvent>(OnActorDied);
        }

        private void OnDisable() {
            GameplayEvents.Unsubscribe<DeathEvent>(OnActorDied);

            if (playerDeathRoutine != null) {
                StopCoroutine(playerDeathRoutine);
                playerDeathRoutine = null;
            }
        }

        private void Update() {
            if (Controls.pauseAction.WasPressedThisFrame()) {
                if (activeMenuMode == MenuMode.Hud) {
                    ShowPauseMenu();
                } else {
                    ShowHudMenu();
                }
            }

            if (activeMenuMode == MenuMode.Hud && Controls.inventoryAction.WasPressedThisFrame()) {
                ShowInventoryMenu();
            } else if (activeMenuMode == MenuMode.Inventory && Controls.inventoryAction.WasPressedThisFrame()) {
                ShowHudMenu();
            }
        }

        private void OpenMenu(MenuController menuController, bool disablePlayerControls) {
            if (activeController != null) {
                activeController.enabled = false;
            }

            activeController = menuController;
            activeController.enabled = true;

            if (disablePlayerControls) {
                Controls.playerActionMap.Disable();
                Controls.ShowCursor();
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            } else {
                Controls.playerActionMap.Enable();
                Controls.HideCursor();
                Time.timeScale = previousTimeScale;
            }
        }

        public void ShowHudMenu() {
            var menuController = GetComponent<HudMenuController>();
            OpenMenu(menuController, false);
            activeMenuMode = MenuMode.Hud;
        }

        public void ShowPauseMenu() {
            var menuController = GetComponent<PauseMenuController>();
            OpenMenu(menuController, true);
            activeMenuMode = MenuMode.Pause;
        }

        public void ShowInventoryMenu() {
            var menuController = GetComponent<CharacterMenuController>();
            OpenMenu(menuController, true);
            activeMenuMode = MenuMode.Inventory;
        }

        public void ShowComputerMenu() {
            if (activeController != null) {
                activeController.enabled = false;
            }

            activeController = null;
            document.visualTreeAsset = null;

            activeMenuMode = MenuMode.Computer;
        }

        public void ShowDialogueMenu() {
            if (activeController != null) {
                activeController.enabled = false;
                activeController = null;
            }

            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            Controls.playerActionMap.Disable();
            Controls.ShowCursor();

            activeMenuMode = MenuMode.Dialogue;
        }

        public void QuitToMainMenu() {
            if (activeController != null) {
                activeController.enabled = false;
                activeController = null;
            }

            Controls.playerActionMap.Disable();
            Controls.uiActionMap.Disable();
            Controls.ShowCursor();

            document.visualTreeAsset = null;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void OnActorDied(DeathEvent deathEvent) {
            if (deathEvent.actorObject == null || deathEvent.actorObject.GetComponent<PlayerController>() == null) {
                return;
            }

            if (playerDeathRoutine != null) {
                StopCoroutine(playerDeathRoutine);
            }

            playerDeathRoutine = StartCoroutine(QuitToMainMenuAfterPlayerDeath());
        }

        private IEnumerator QuitToMainMenuAfterPlayerDeath() {
            yield return new WaitForSeconds(playerDeathMainMenuDelay);
            QuitToMainMenu();
            playerDeathRoutine = null;
        }
    }
}
