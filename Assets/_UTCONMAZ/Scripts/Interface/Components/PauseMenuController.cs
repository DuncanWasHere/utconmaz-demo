using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    public sealed class PauseMenuController : MenuController {
        [Tooltip("Scene loaded when quitting back to the main menu.")] [SerializeField]
        private string mainMenuScene = "MainMenu";

        private Button loadButton;
        private Button optionsButton;
        private Button quitButton;

        private Button resumeButton;
        private Button saveButton;

        protected override void Initialize() {
            var root = document.rootVisualElement;

            resumeButton = root.Q<Button>("resumeButton");
            saveButton = root.Q<Button>("saveButton");
            loadButton = root.Q<Button>("loadButton");
            optionsButton = root.Q<Button>("optionsButton");
            quitButton = root.Q<Button>("quitButton");

            resumeButton.clicked += Resume;
            saveButton.clicked += SaveGame;
            loadButton.clicked += LoadGame;
            optionsButton.clicked += Options;
            quitButton.clicked += Quit;
        }

        protected override void CleanUp() {
            resumeButton.clicked -= Resume;
            saveButton.clicked -= SaveGame;
            loadButton.clicked -= LoadGame;
            optionsButton.clicked -= Options;
            quitButton.clicked -= Quit;

            resumeButton = null;
            saveButton = null;
            loadButton = null;
            optionsButton = null;
            quitButton = null;
        }

        public void Resume() {
            MenuManager.Instance.ShowHudMenu();
        }

        public void SaveGame() {
            Debug.Log("PauseMenuController: Save game menu is not implemented yet.", this);
        }

        public void LoadGame() {
            Debug.Log("PauseMenuController: Load game menu is not implemented yet.", this);
        }

        public void Options() {
            Debug.Log("PauseMenuController: Options menu is not implemented yet.", this);
        }

        public void Quit() {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuScene);
        }
    }
}