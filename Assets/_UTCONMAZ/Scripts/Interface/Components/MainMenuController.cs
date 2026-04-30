using System;
using System.Collections;
using PixelCrushers;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Utconmaz.Core;
using Utconmaz.Shaders;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Utconmaz.Interface {
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuController : MonoBehaviour {
        [Header("Scene Navigation")] [Tooltip("Scene loaded when starting a new game.")]
        public string newGameStartScene = "Intro";

        [Header("Menu Prefabs")] [Tooltip("Prefab instantiated when opening the load game menu.")]
        public GameObject loadGameMenuPrefab;

        [Tooltip("Prefab instantiated when opening the options menu.")]
        public GameObject optionsMenuPrefab;

        [Header("Monitor Transition")] [Tooltip("Optional monitor power controller on the same object.")]
        public MonitorEffectPowerController monitorPowerController;

        [Tooltip("Delay before executing actions that should happen after the monitor powers off.")]
        public float powerOffDelay = 0.2f;

        private Button continueButton;

        private UIDocument document;
        private bool isTransitioning;
        private Button loadButton;
        private Button newGameButton;
        private Button optionsButton;
        private Button quitButton;
        private VisualElement root;

        private void Awake() {
            document = GetComponent<UIDocument>();

            if (monitorPowerController == null) {
                monitorPowerController = GetComponent<MonitorEffectPowerController>();
            }
        }

        private void OnEnable() {
            root = document.rootVisualElement;

            continueButton = root.Q<Button>("continueButton");
            newGameButton = root.Q<Button>("newGameButton");
            loadButton = root.Q<Button>("loadButton");
            optionsButton = root.Q<Button>("optionsButton");
            quitButton = root.Q<Button>("quitButton");

            if (continueButton != null) {
                continueButton.clicked += Continue;
            }

            if (newGameButton != null) {
                newGameButton.clicked += NewGame;
            }

            if (loadButton != null) {
                loadButton.clicked += LoadGame;
            }

            if (optionsButton != null) {
                optionsButton.clicked += Options;
            }

            if (quitButton != null) {
                quitButton.clicked += Quit;
            }
        }

        private void OnDisable() {
            if (continueButton != null) {
                continueButton.clicked -= Continue;
            }

            if (newGameButton != null) {
                newGameButton.clicked -= NewGame;
            }

            if (loadButton != null) {
                loadButton.clicked -= LoadGame;
            }

            if (optionsButton != null) {
                optionsButton.clicked -= Options;
            }

            if (quitButton != null) {
                quitButton.clicked -= Quit;
            }
        }

        public void Continue() {
            if (isTransitioning) {
                return;
            }

            if (!ContinueGameTracker.TryGetLastSlot(out var slot)) {
                Debug.Log("No continue slot found.");
                return;
            }

            StartCoroutine(PowerOffThen(() => SaveSystem.LoadFromSlot(slot)));
        }

        public void NewGame() {
            if (isTransitioning) {
                return;
            }

            StartCoroutine(PowerOffThen(() => SceneManager.LoadScene(newGameStartScene)));
        }

        public void LoadGame() {
            if (isTransitioning) {
                return;
            }

            if (loadGameMenuPrefab == null) {
                Debug.LogWarning("Load game menu prefab is not assigned.");
                return;
            }

            Instantiate(loadGameMenuPrefab, transform.parent);
        }

        public void Options() {
            if (isTransitioning) {
                return;
            }

            if (optionsMenuPrefab == null) {
                Debug.LogWarning("Options menu prefab is not assigned.");
                return;
            }

            Instantiate(optionsMenuPrefab, transform.parent);
        }

        public void Quit() {
            if (isTransitioning) {
                return;
            }

            StartCoroutine(PowerOffThen(QuitNow));
        }

        private IEnumerator PowerOffThen(Action action) {
            isTransitioning = true;
            SetButtonsEnabled(false);

            if (monitorPowerController != null) {
                monitorPowerController.PowerOff();
            }

            yield return new WaitForSecondsRealtime(powerOffDelay);

            action?.Invoke();
        }

        private void SetButtonsEnabled(bool enabled) {
            SetButtonEnabled(continueButton, enabled);
            SetButtonEnabled(newGameButton, enabled);
            SetButtonEnabled(loadButton, enabled);
            SetButtonEnabled(optionsButton, enabled);
            SetButtonEnabled(quitButton, enabled);
        }

        private void SetButtonEnabled(Button button, bool enabled) {
            if (button == null) {
                return;
            }

            button.SetEnabled(enabled);
        }

        private void QuitNow() {
            Application.Quit();

#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#endif
        }
    }
}