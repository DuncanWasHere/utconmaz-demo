using UnityEngine;
using UnityEngine.Rendering;

namespace Utconmaz.Shaders {
    public class MonitorEffectAudioReactivity : MonoBehaviour {
        [Tooltip("Volume containing the monitor effect override.")]
        public Volume volume;

        [Tooltip("Audio source used to drive the monitor response.")]
        public AudioSource audioSource;

        [Tooltip("Minimum audio level required before the effect starts reacting.")] [Range(0f, 1f)]
        public float threshold = 0.08f;

        [Tooltip("Multiplier applied to the sampled audio level before thresholding.")]
        public float sensitivity = 18f;

        [Tooltip("How quickly the response rises when the audio gets louder.")]
        public float attack = 30f;

        [Tooltip("How quickly the response falls when the audio gets quieter.")]
        public float release = 10f;

        [Tooltip("Extra base row wobble added at full response.")]
        public float lineJitterAmount = 0.004f;

        [Tooltip("Extra bright-area wobble added at full response.")]
        public float brightJitterAmount = 0.02f;

        [Tooltip("Extra glow added at full response.")]
        public float glowAmount = 0.6f;

        [Tooltip("Extra RGB separation added at full response.")]
        public float chromaAmount = 0.08f;

        [Tooltip("Extra row shimmer strength added at full response.")]
        public float rowStrengthAmount = 0.2f;

        private readonly float[] samples = new float[256];
        private float baseBrightJitter;
        private float baseChroma;
        private float baseGlow;
        private float baseLineJitter;
        private float baseRowStrength;
        private float response;

        private MonitorEffectSettings settings;

        private void Awake() {
            CacheSettings();
            CacheBaseValues();
        }

        private void Update() {
            if (audioSource == null || settings == null) {
                return;
            }

            audioSource.GetOutputData(samples, 0);

            var sum = 0f;

            for (var i = 0; i < samples.Length; i++) {
                var sample = samples[i];
                sum += sample * sample;
            }

            var rms = Mathf.Sqrt(sum / samples.Length);
            var level = Mathf.Clamp01(rms * sensitivity);

            var gated = level <= threshold ? 0f : Mathf.InverseLerp(threshold, 1f, level);
            var sharpness = gated > response ? attack : release;
            response = Mathf.Lerp(response, gated, 1f - Mathf.Exp(-sharpness * Time.unscaledDeltaTime));

            settings.lineJitter.value = baseLineJitter + lineJitterAmount * response;
            settings.brightJitter.value = baseBrightJitter + brightJitterAmount * response;
            settings.glow.value = baseGlow + glowAmount * response;
            settings.chroma.value = baseChroma + chromaAmount * response;
            settings.rowStrength.value = baseRowStrength + rowStrengthAmount * response;
        }

        private void OnEnable() {
            CacheSettings();
            CacheBaseValues();
        }

        private void OnDisable() {
            RestoreBaseValues();
        }

        private void CacheSettings() {
            if (volume == null) {
                return;
            }

            volume.profile.TryGet(out settings);
        }

        private void CacheBaseValues() {
            if (settings == null) {
                return;
            }

            baseLineJitter = settings.lineJitter.value;
            baseBrightJitter = settings.brightJitter.value;
            baseGlow = settings.glow.value;
            baseChroma = settings.chroma.value;
            baseRowStrength = settings.rowStrength.value;
        }

        private void RestoreBaseValues() {
            if (settings == null) {
                return;
            }

            settings.lineJitter.value = baseLineJitter;
            settings.brightJitter.value = baseBrightJitter;
            settings.glow.value = baseGlow;
            settings.chroma.value = baseChroma;
            settings.rowStrength.value = baseRowStrength;
        }
    }
}