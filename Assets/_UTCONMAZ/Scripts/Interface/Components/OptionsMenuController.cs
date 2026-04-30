using System.Collections.Generic;
using Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    public sealed class OptionsMenuController : MonoBehaviour {
        private Button applyButton;
        private Button backButton;
        private DropdownField displayModeDropdown;
        private UIDocument document;
        private SliderInt masterVolumeSlider;
        private SliderInt musicVolumeSlider;
        private SliderInt sfxVolumeSlider;

        private void OnEnable() {
            document = GetComponent<UIDocument>();

            if (document == null) {
                Debug.LogWarning("OptionsMenuController requires a UIDocument.");
                return;
            }

            var root = document.rootVisualElement;

            if (root == null) {
                Debug.LogWarning("Options menu root visual element is not available.");
                return;
            }

            applyButton = root.Q<Button>("applyOptionsButton");
            backButton = root.Q<Button>("backOptionsButton");
            masterVolumeSlider = root.Q<SliderInt>("masterVolumeSlider");
            musicVolumeSlider = root.Q<SliderInt>("musicVolumeSlider");
            sfxVolumeSlider = root.Q<SliderInt>("sfxVolumeSlider");
            displayModeDropdown = root.Q<DropdownField>("displayModeDropdown");

            SetupDisplayModeDropdown();
            LoadCurrentValues();

            if (applyButton != null) {
                applyButton.clicked += Apply;
            }

            if (backButton != null) {
                // backButton.clicked += Back;
            }
        }

        private void OnDisable() {
            if (applyButton != null) {
                applyButton.clicked -= Apply;
            }

            if (backButton != null) {
                // backButton.clicked -= Back;
            }

            applyButton = null;
            backButton = null;
            masterVolumeSlider = null;
            musicVolumeSlider = null;
            sfxVolumeSlider = null;
            displayModeDropdown = null;
            document = null;
        }

        private void SetupDisplayModeDropdown() {
            if (displayModeDropdown == null) {
                return;
            }

            displayModeDropdown.choices = new List<string> {
                "FULLSCREEN",
                "BORDERLESS",
                "WINDOWED"
            };
        }

        private void LoadCurrentValues() {
            if (GameSettingsManager.Instance == null) {
                Debug.LogWarning("GameSettingsManager instance not found.");
                return;
            }

            var settings = GameSettingsManager.Instance.CurrentSettings;

            if (masterVolumeSlider != null) {
                masterVolumeSlider.value = settings.masterVolume;
            }

            if (musicVolumeSlider != null) {
                musicVolumeSlider.value = settings.musicVolume;
            }

            if (sfxVolumeSlider != null) {
                sfxVolumeSlider.value = settings.sfxVolume;
            }

            if (displayModeDropdown != null) {
                displayModeDropdown.value = settings.displayMode;
            }
        }

        private void Apply() {
            if (GameSettingsManager.Instance == null) {
                Debug.LogWarning("GameSettingsManager instance not found.");
                return;
            }

            var newSettings = new GameSettingsData();

            if (masterVolumeSlider != null) {
                newSettings.masterVolume = masterVolumeSlider.value;
            }

            if (musicVolumeSlider != null) {
                newSettings.musicVolume = musicVolumeSlider.value;
            }

            if (sfxVolumeSlider != null) {
                newSettings.sfxVolume = sfxVolumeSlider.value;
            }

            if (displayModeDropdown != null && !string.IsNullOrEmpty(displayModeDropdown.value)) {
                newSettings.displayMode = displayModeDropdown.value;
            }

            GameSettingsManager.Instance.SetSettings(newSettings);
            Debug.Log("Options applied and saved.");
        }
    }
}