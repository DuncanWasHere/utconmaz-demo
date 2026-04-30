using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Utconmaz.Lighting {
    [CreateAssetMenu(menuName = "UTCONMAZ/Lighting/Climate")]
    public class Climate : ScriptableObject {
        [Header("Weather")]
        [Min(0.01f)]
        [Tooltip("How often the climate attempts to roll for a new weather, measured in in-game hours.")]
        public float volatility = 6f;

        [Min(0f)] [Tooltip("How long it takes to blend from one weather to another, measured in in-game hours.")]
        public float transitionDuration = 1f;

        [Tooltip("Weighted list of weather types that can occur in this climate.")]
        public List<WeatherEntry> weathers = new();

        [Header("Sky Textures")]
        [Tooltip("Optional daytime sky cubemap. Leave empty to use only the gradient during the day.")]
        public Cubemap daySkyCubemap;

        [Tooltip("Night sky cubemap that fades in during dusk and fades out during dawn.")]
        public Cubemap nightSkyCubemap;

        [Tooltip("Moon texture used by this climate.")]
        public Texture2D moonTexture;

        [Header("Sky Rendering")] [Range(0f, 360f)] [Tooltip("Rotation applied to the skybox.")]
        public float skyRotation;

        [Min(1)] [Tooltip("Target cubemap resolution used when sampling the retro sky.")]
        public int resolutionLimit = 128;

        [Range(2, 64)] [Tooltip("Posterization depth used for sky color quantization.")]
        public int colorBitDepth = 16;

        [Range(0f, 1f)] [Tooltip("Small offset applied after posterization to bias the final colors.")]
        public float colorBitDepthOffset;

        [Tooltip("Whether cubemap sampling should use point filtering.")]
        public bool usePointFilter = true;

        [Range(0f, 1f)] [Tooltip("How strongly the optional day cubemap contributes over the procedural gradient.")]
        public float dayCubemapOpacity = 1f;

        public Weather PickRandomWeather() {
            var total = 0f;

            for (var i = 0; i < weathers.Count; i++) {
                var entry = weathers[i];

                if (entry.weather == null) {
                    continue;
                }

                total += Mathf.Max(0f, entry.probability);
            }

            if (total <= 0f) {
                return null;
            }

            var roll = Random.value * total;
            var cumulative = 0f;

            for (var i = 0; i < weathers.Count; i++) {
                var entry = weathers[i];

                if (entry.weather == null) {
                    continue;
                }

                cumulative += Mathf.Max(0f, entry.probability);

                if (roll <= cumulative) {
                    return entry.weather;
                }
            }

            for (var i = weathers.Count - 1; i >= 0; i--) {
                if (weathers[i].weather != null) {
                    return weathers[i].weather;
                }
            }

            return null;
        }

        [Serializable]
        public class WeatherEntry {
            [Tooltip("Weather that can occur in this climate.")]
            public Weather weather;

            [Min(0f)] [Tooltip("Relative chance for this weather to be selected.")]
            public float probability = 1f;
        }
    }
}