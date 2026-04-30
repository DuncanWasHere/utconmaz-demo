using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Utconmaz.Shaders {
    public class MonitorEffectPowerController : MonoBehaviour {
        [Tooltip("Volume containing the monitor effect override.")]
        public Volume volume;

        [Tooltip("How long to wait before starting the power-on animation.")]
        public float startupDelay = 0.15f;

        [Tooltip("How many frames to wait before starting the power-on animation.")]
        public int startupFrames = 3;

        [Tooltip("Duration of the power-on animation.")]
        public float powerOnDuration = 0.55f;

        [Tooltip("Duration of the power-off animation.")]
        public float powerOffDuration = 0.32f;

        [Tooltip("Brightness boost during power-on.")]
        public float powerOnFlash = 2.5f;

        [Tooltip("Brightness boost during power-off.")]
        public float powerOffFlash = 2.5f;

        private Coroutine routine;

        private MonitorEffectSettings settings;

        private void Awake() {
            CacheSettings();
            ForceOverrides();
            SetPoweredOffInstant();
        }

        private void OnEnable() {
            CacheSettings();
            ForceOverrides();
            SetPoweredOffInstant();
        }

        private void CacheSettings() {
            if (volume == null) {
                return;
            }

            volume.profile.TryGet(out settings);
        }

        private void ForceOverrides() {
            if (settings == null) {
                return;
            }

            settings.intensity.overrideState = true;
            settings.brightness.overrideState = true;
            settings.collapseX.overrideState = true;
            settings.collapseY.overrideState = true;
            settings.collapseFeather.overrideState = true;
        }

        public void SetPoweredOffInstant() {
            if (settings == null) {
                return;
            }

            settings.active = true;
            settings.intensity.value = 1f;
            settings.brightness.value = 2f;
            settings.collapseX.value = 1f;
            settings.collapseY.value = 1f;
        }

        public void BeginStartupSequence() {
            if (routine != null) {
                StopCoroutine(routine);
            }

            routine = StartCoroutine(BeginStartupSequenceRoutine());
        }

        public void PowerOn() {
            if (routine != null) {
                StopCoroutine(routine);
            }

            routine = StartCoroutine(PowerOnRoutine());
        }

        public void PowerOff() {
            if (routine != null) {
                StopCoroutine(routine);
            }

            routine = StartCoroutine(PowerOffRoutine());
        }

        private IEnumerator BeginStartupSequenceRoutine() {
            SetPoweredOffInstant();

            for (var i = 0; i < startupFrames; i++) {
                yield return null;
            }

            if (startupDelay > 0f) {
                yield return new WaitForSecondsRealtime(startupDelay);
            }

            yield return PowerOnRoutine();
            routine = null;
        }

        private IEnumerator PowerOnRoutine() {
            if (settings == null) {
                yield break;
            }

            settings.active = true;
            settings.intensity.value = 1f;
            settings.collapseX.value = 1f;
            settings.collapseY.value = 1f;
            settings.brightness.value = powerOnFlash;

            var time = 0f;

            while (time < powerOnDuration) {
                time += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(time / powerOnDuration);

                if (t < 0.18f) {
                    var p = t / 0.18f;

                    // Tiny pinhole grows into a slightly larger flare core.
                    settings.collapseX.value = Mathf.Lerp(1f, 0.78f, p);
                    settings.collapseY.value = 1f;
                    settings.brightness.value = Mathf.Lerp(powerOnFlash, 3.0f, p);
                } else if (t < 0.5f) {
                    var p = Mathf.InverseLerp(0.18f, 0.5f, t);

                    // Horizontal line shoots outward while keeping vertical collapse.
                    settings.collapseX.value = Mathf.Lerp(0.78f, 0f, p);
                    settings.collapseY.value = 1f;
                    settings.brightness.value = Mathf.Lerp(3.0f, 2.2f, p);
                } else {
                    var p = Mathf.InverseLerp(0.5f, 1f, t);

                    // Then the picture opens vertically.
                    settings.collapseX.value = 0f;
                    settings.collapseY.value = Mathf.Lerp(1f, 0f, p);
                    settings.brightness.value = Mathf.Lerp(2.2f, 1f, p);
                }

                yield return null;
            }

            settings.collapseX.value = 0f;
            settings.collapseY.value = 0f;
            settings.brightness.value = 1f;
        }

        private IEnumerator PowerOffRoutine() {
            if (settings == null) {
                yield break;
            }

            settings.active = true;
            settings.intensity.value = 1f;
            settings.collapseX.value = 0f;
            settings.collapseY.value = 0f;
            settings.brightness.value = 1f;

            var time = 0f;

            while (time < powerOffDuration) {
                time += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(time / powerOffDuration);

                if (t < 0.42f) {
                    var p = t / 0.42f;

                    // Full screen collapses vertically into the flare line.
                    settings.collapseX.value = 0f;
                    settings.collapseY.value = Mathf.Lerp(0f, 1f, p);
                    settings.brightness.value = Mathf.Lerp(1f, 2.0f, p);
                } else if (t < 0.78f) {
                    var p = Mathf.InverseLerp(0.42f, 0.78f, t);

                    // Horizontal line pinches inward toward a small center flare.
                    settings.collapseX.value = Mathf.Lerp(0f, 0.78f, p);
                    settings.collapseY.value = 1f;
                    settings.brightness.value = Mathf.Lerp(2.0f, powerOffFlash, p);
                } else {
                    var p = Mathf.InverseLerp(0.78f, 1f, t);

                    // Final flare collapses to the center.
                    settings.collapseX.value = Mathf.Lerp(0.78f, 1f, p);
                    settings.collapseY.value = 1f;
                    settings.brightness.value = Mathf.Lerp(powerOffFlash, 3.2f, p);
                }

                yield return null;
            }

            SetPoweredOffInstant();
            routine = null;
        }
    }
}