using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using Utconmaz.Shaders;

namespace Utconmaz.Interface {
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuBootSequence : MonoBehaviour {
        [Header("Audio Sources")] [Tooltip("Audio source used for the initial boot sound.")]
        public AudioSource bootSoundSource;

        [Tooltip("Ambient loop that starts after the boot sequence finishes.")]
        public AudioSource ambientLoopSource;

        [Tooltip("Music loop that starts after the boot sequence finishes.")]
        public AudioSource musicLoopSource;

        [Tooltip("Audio source played when the logo splash appears.")]
        public AudioSource logoStingSource;

        [Header("Monitor Transition")] [Tooltip("Optional monitor power controller on the same object.")]
        public MonitorEffectPowerController monitorPowerController;

        [Header("Logo Splash Timings")] [Tooltip("Time taken to fade the logo in.")]
        public float logoFadeInTime = 0.4f;

        [Tooltip("How long the logo remains visible.")]
        public float logoHoldTime = 1.6f;

        [Tooltip("Time taken to fade the logo out.")]
        public float logoFadeOutTime = 0.5f;

        private readonly string[] bootLines = {
            "POWER ON...",
            "CPU: OK",
            "MEMORY: 1024MB OK",
            "GRAPHICS INIT...",
            "NODE FIRMWARE: LOADING",
            "SATELLITE RELAYS: ONLINE",
            "NETWORK INTERFACE: INITIALIZING",
            "HANDSHAKE PROTOCOL: START",
            "AUTHENTICATING USER...",
            "FIREWALL: ACTIVE",
            "UPLINK STATUS: DEGRADED",
            "PING: 2400ms",
            "ROUTING THROUGH CONTINENTAL MESH...",
            "SYSTEM CHECKSUM: VALID",
            "BOOT SEQUENCE COMPLETE",
            "STATUS: ONLINE"
        };

        private VisualElement bootScreen;
        private Label bootText;
        private UIDocument doc;
        private VisualElement logoSplash;
        private VisualElement menuLayer;

        private void Awake() {
            if (monitorPowerController == null) {
                monitorPowerController = GetComponent<MonitorEffectPowerController>();
            }
        }

        private void OnEnable() {
            doc = GetComponent<UIDocument>();
            bootText = doc.rootVisualElement.Q<Label>("bootText");
            bootScreen = doc.rootVisualElement.Q("bootScreen");
            menuLayer = doc.rootVisualElement.Q("menuLayer");
            logoSplash = doc.rootVisualElement.Q("logoSplash");

            if (menuLayer != null) {
                menuLayer.style.display = DisplayStyle.None;
            }

            if (bootText != null) {
                bootText.text = "";
                bootText.style.display = DisplayStyle.Flex;
            }

            if (logoSplash != null) {
                logoSplash.style.display = DisplayStyle.None;
                logoSplash.style.opacity = 0f;
            }

            if (monitorPowerController != null) {
                monitorPowerController.BeginStartupSequence();
            }

            StartCoroutine(BootSequence());
        }

        private IEnumerator BootSequence() {
            if (monitorPowerController != null) {
                yield return null;
                yield return null;
                yield return new WaitForSeconds(monitorPowerController.startupDelay +
                                                monitorPowerController.powerOnDuration);
            }

            if (bootSoundSource != null) {
                bootSoundSource.Play();
            }

            foreach (var line in bootLines) {
                yield return StartCoroutine(TypeLineWithEffects(line));
                yield return new WaitForSeconds(Random.Range(0.15f, 0.35f));
            }

            for (var i = 0; i < 3; i++) {
                yield return new WaitForSeconds(0.25f);
            }

            yield return new WaitForSeconds(0.35f);

            yield return StartCoroutine(ShowLogoSplash());

            if (bootScreen != null) {
                bootScreen.style.display = DisplayStyle.None;
            }

            if (menuLayer != null) {
                menuLayer.style.display = DisplayStyle.Flex;
            }

            if (ambientLoopSource != null) {
                ambientLoopSource.Play();
            }

            if (musicLoopSource != null) {
                musicLoopSource.Play();
            }
        }

        private IEnumerator ShowLogoSplash() {
            if (logoSplash == null) {
                yield break;
            }

            if (bootText != null) {
                bootText.style.display = DisplayStyle.None;
            }

            logoSplash.style.display = DisplayStyle.Flex;
            logoSplash.style.opacity = 0f;

            if (logoStingSource != null) {
                logoStingSource.Play();
            }

            yield return StartCoroutine(FadeElement(logoSplash, 0f, 1f, logoFadeInTime));
            yield return new WaitForSeconds(logoHoldTime);
            yield return StartCoroutine(FadeElement(logoSplash, 1f, 0f, logoFadeOutTime));

            logoSplash.style.display = DisplayStyle.None;
        }

        private IEnumerator FadeElement(VisualElement element, float from, float to, float duration) {
            if (duration <= 0f) {
                element.style.opacity = to;
                yield break;
            }

            var time = 0f;

            while (time < duration) {
                time += Time.deltaTime;

                var t = Mathf.Clamp01(time / duration);
                t = EaseInOutQuad(t);

                element.style.opacity = Mathf.Lerp(from, to, t);

                yield return null;
            }

            element.style.opacity = to;
        }

        private float EaseInOutQuad(float t) {
            return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
        }

        private IEnumerator TypeLineWithEffects(string line) {
            if (bootText == null) {
                yield break;
            }

            bootText.text += "\n";

            for (var i = 0; i < line.Length; i++) {
                var c = line[i];

                if (Random.value < 0.05f) {
                    bootText.text += RandomGlitchChar();
                }

                bootText.text += c;

                if (Random.value < 0.02f) {
                    bootText.text += "_";
                    yield return new WaitForSeconds(0.02f);
                    bootText.text = bootText.text.Substring(0, bootText.text.Length - 1);
                }

                yield return new WaitForSeconds(0.02f);
            }
        }

        private char RandomGlitchChar() {
            const string chars = "@#$%&*!?<>+-=[]";
            return chars[Random.Range(0, chars.Length)];
        }
    }
}