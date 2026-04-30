using System.IO;
using UnityEngine;
using UnityEngine.Audio;

namespace Settings {
    [ExecuteAlways]
    public class GameSettingsManager : MonoBehaviour {
        private static readonly int RetroGlobalAffineTextureStrength =
            Shader.PropertyToID("_RetroGlobalAffineTextureStrength");

        [Header("Audio Mixer")] [Tooltip("Audio mixer that receives the saved volume settings.")]
        public AudioMixer audioMixer;

        [Tooltip("Exposed mixer parameter used for master volume.")]
        public string masterVolumeParameter = "MasterVolume";

        [Tooltip("Exposed mixer parameter used for music volume.")]
        public string musicVolumeParameter = "MusicVolume";

        [Tooltip("Exposed mixer parameter used for sound effect volume.")]
        public string sfxVolumeParameter = "SfxVolume";

        public static GameSettingsManager Instance { get; private set; }

        public GameSettingsData CurrentSettings { get; private set; }

        private string SettingsPath => Path.Combine(Application.persistentDataPath, "settings.json");

        private void Awake() {
            if (Application.isPlaying) {
                if (Instance != null && Instance != this) {
                    Destroy(gameObject);
                    return;
                }

                Instance = this;
                DontDestroyOnLoad(gameObject);

                LoadSettings();
                ApplySettings();
            }
        }

        private void OnEnable() {
#if UNITY_EDITOR
            if (!Application.isPlaying) {
                ApplyRetroShaderSettings();
            }
#endif
        }

        private void OnValidate() {
            ApplyRetroShaderSettings();

            if (Application.isPlaying) {
                ApplyAudioVolumes();
            }
        }

        public void LoadSettings() {
            if (File.Exists(SettingsPath)) {
                var json = File.ReadAllText(SettingsPath);
                CurrentSettings = JsonUtility.FromJson<GameSettingsData>(json);
            }

            if (CurrentSettings == null) {
                CurrentSettings = new GameSettingsData();
            }
        }

        public void SaveSettings() {
            if (CurrentSettings == null) {
                CurrentSettings = new GameSettingsData();
            }

            var json = JsonUtility.ToJson(CurrentSettings, true);
            File.WriteAllText(SettingsPath, json);
        }

        public void ApplySettings() {
            if (CurrentSettings == null) {
                CurrentSettings = new GameSettingsData();
            }

            ApplyDisplayMode(CurrentSettings.displayMode);
            ApplyAudioVolumes();
            ApplyRetroShaderSettings();
        }

        public void SetSettings(GameSettingsData newSettings) {
            CurrentSettings = newSettings;
            SaveSettings();
            ApplySettings();
        }

        public void ApplyDisplayMode(string displayMode) {
            // switch (displayMode) {
            //     case "FULLSCREEN":
            //         Screen.fullScreenMode = FullScreenMode.ExclusiveFullScreen;
            //         Screen.fullScreen = true;
            //         break;
            //
            //     case "BORDERLESS":
            //         Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            //         Screen.fullScreen = true;
            //         break;
            //
            //     case "WINDOWED":
            //         Screen.fullScreenMode = FullScreenMode.Windowed;
            //         Screen.fullScreen = false;
            //         break;
            //
            //     default:
            //         Screen.fullScreenMode = FullScreenMode.ExclusiveFullScreen;
            //         Screen.fullScreen = true;
            //         break;
            // }
        }

        public void ApplyAudioVolumes() {
            if (audioMixer == null || CurrentSettings == null) {
                return;
            }

            audioMixer.SetFloat(masterVolumeParameter, SliderToDecibels(CurrentSettings.masterVolume));
            audioMixer.SetFloat(musicVolumeParameter, SliderToDecibels(CurrentSettings.musicVolume));
            audioMixer.SetFloat(sfxVolumeParameter, SliderToDecibels(CurrentSettings.sfxVolume));
        }

        public void ApplyRetroShaderSettings() {
            var affineStrength = GetAffineStrengthToApply();
            Shader.SetGlobalFloat(RetroGlobalAffineTextureStrength, Mathf.Clamp01(affineStrength));
        }

        private float GetAffineStrengthToApply() {
#if UNITY_EDITOR
            if (!Application.isPlaying && useEditorAffinePreview) {
                return editorAffineStrength;
            }
#endif

            if (CurrentSettings == null) {
                CurrentSettings = new GameSettingsData();
            }

            return CurrentSettings.affineStrength;
        }

        private float SliderToDecibels(int value) {
            if (value <= 0) {
                return -80f;
            }

            var normalized = value / 100f;
            return Mathf.Log10(normalized) * 20f;
        }

#if UNITY_EDITOR
        [Header("Editor Preview")]
        [Tooltip(
            "When enabled in the editor, the preview affine strength overrides the saved setting while not in play mode.")]
        public bool useEditorAffinePreview;

        [Tooltip("Editor-only affine strength preview value.")] [Range(0f, 1f)]
        public float editorAffineStrength;
#endif
    }
}