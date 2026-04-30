using UnityEngine;

namespace Utconmaz.Lighting {
    [CreateAssetMenu(menuName = "UTCONMAZ/Lighting/Weather")]
    public class Weather : ScriptableObject {
        [Header("Lighting Profiles")] [Tooltip("General daytime lighting profile.")]
        public LightingProfile day;

        [Tooltip("General nighttime lighting profile.")]
        public LightingProfile night;

        [Tooltip("Lighting profile used before sunrise.")]
        public LightingProfile dawn;

        [Tooltip("Lighting profile used during sunrise.")]
        public LightingProfile sunrise;

        [Tooltip("Lighting profile used around midday.")]
        public LightingProfile noon;

        [Tooltip("Lighting profile used during sunset.")]
        public LightingProfile sunset;

        [Tooltip("Lighting profile used after sunset.")]
        public LightingProfile dusk;

        [Tooltip("Lighting profile used around midnight.")]
        public LightingProfile midnight;

        [Header("Clouds")] [Tooltip("Whether this weather renders procedural clouds.")]
        public bool useClouds = true;

        [Tooltip("Vertical range where clouds are allowed to appear.")]
        public Vector2 cloudHeightThresholds = new(0.1f, 0.6f);

        [Tooltip("Noise threshold range controlling how much cloud coverage appears.")]
        public Vector2 cloudDensityThresholds = new(0.35f, 0.75f);

        [Tooltip("Primary and secondary cloud noise scales.")]
        public Vector2 cloudSizes = new(5f, 25f);

        [Tooltip("Cloud scrolling speed across the sky.")]
        public Vector2 cloudVelocity = new(0.1f, 0.25f);

        [Header("Sun")] [Tooltip("Apparent angular diameter of the sun in degrees. Real-world value is about 0.53.")]
        public float sunSize = 3.5f;

        [Tooltip("Brightness multiplier for the procedural sun disc and glow.")]
        public float sunIntensity = 1f;

        [Header("Moon")] [Tooltip("Apparent angular diameter of the moon in degrees. Real-world value is about 0.53.")]
        public float moonSize = 3.5f;

        [Tooltip("Brightness multiplier for the moon texture.")]
        public float moonIntensity = 1f;

        [Header("Particles")]
        [Tooltip("Optional particle prefab spawned for this weather, such as ash, rain, snow, embers, or dust.")]
        public GameObject particlePrefab;

        [Tooltip("Whether the particle effect should be enabled for this weather.")]
        public bool useParticles = true;

        [Header("Simulation")] [Tooltip("Temperature range this weather can produce.")]
        public Vector2 temperatureRange = new(60f, 80f);

        [Tooltip("How strong the precipitation is, from none to extreme.")] [Range(0f, 1f)]
        public float precipitationStrength;

        [Tooltip("How strong the wind is, from calm to violent.")] [Range(0f, 1f)]
        public float windStrength;

        [Tooltip("How heavy the cloud cover feels, from clear to overcast.")] [Range(0f, 1f)]
        public float cloudCover = 0.5f;

        [Tooltip("How strong the fog or airborne density is, from clear to opaque.")] [Range(0f, 1f)]
        public float atmosphereDensity;

        [Tooltip("Whether this weather is considered a storm state.")]
        public bool storm;

        [Tooltip("Whether this weather can create wet surfaces or wetness-related gameplay effects.")]
        public bool wetsWorld;

        [Tooltip("Whether this weather can freeze surfaces or contribute to cold-related gameplay effects.")]
        public bool freezing;

        public bool HasParticles => useParticles && particlePrefab != null;

        public float GetTemperature() {
            if (temperatureRange.x > temperatureRange.y) {
                return temperatureRange.x;
            }

            return Random.Range(temperatureRange.x, temperatureRange.y);
        }

        public LightingState Evaluate(float timeOfDay) {
            timeOfDay = Mathf.Repeat(timeOfDay, 1f);

            const float midnightStart = 0.00f;
            const float nightStart = 0.15f;
            const float dawnStart = 0.22f;
            const float sunriseStart = 0.27f;
            const float morningStart = 0.35f;
            const float noonStart = 0.50f;
            const float afternoonStart = 0.65f;
            const float sunsetStart = 0.75f;
            const float duskStart = 0.80f;
            const float eveningStart = 0.88f;
            const float midnightEnd = 1.00f;

            if (timeOfDay >= midnightStart && timeOfDay < nightStart) {
                return LightingState.Lerp(midnight, night, Normalize(timeOfDay, midnightStart, nightStart));
            }

            if (timeOfDay >= nightStart && timeOfDay < dawnStart) {
                return LightingState.Lerp(night, dawn, Normalize(timeOfDay, nightStart, dawnStart));
            }

            if (timeOfDay >= dawnStart && timeOfDay < sunriseStart) {
                return LightingState.Lerp(dawn, sunrise, Normalize(timeOfDay, dawnStart, sunriseStart));
            }

            if (timeOfDay >= sunriseStart && timeOfDay < morningStart) {
                return LightingState.Lerp(sunrise, day, Normalize(timeOfDay, sunriseStart, morningStart));
            }

            if (timeOfDay >= morningStart && timeOfDay < noonStart) {
                return LightingState.Lerp(day, noon, Normalize(timeOfDay, morningStart, noonStart));
            }

            if (timeOfDay >= noonStart && timeOfDay < afternoonStart) {
                return LightingState.Lerp(noon, day, Normalize(timeOfDay, noonStart, afternoonStart));
            }

            if (timeOfDay >= afternoonStart && timeOfDay < sunsetStart) {
                return LightingState.Lerp(day, sunset, Normalize(timeOfDay, afternoonStart, sunsetStart));
            }

            if (timeOfDay >= sunsetStart && timeOfDay < duskStart) {
                return LightingState.Lerp(sunset, dusk, Normalize(timeOfDay, sunsetStart, duskStart));
            }

            if (timeOfDay >= duskStart && timeOfDay < eveningStart) {
                return LightingState.Lerp(dusk, night, Normalize(timeOfDay, duskStart, eveningStart));
            }

            return LightingState.Lerp(night, midnight, Normalize(timeOfDay, eveningStart, midnightEnd));
        }

        private static float Normalize(float value, float min, float max) {
            if (Mathf.Approximately(min, max)) {
                return 0f;
            }

            return Mathf.Clamp01((value - min) / (max - min));
        }
    }
}