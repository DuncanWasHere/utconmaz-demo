using System;
using UnityEngine;

namespace Utconmaz.Lighting {
    [Serializable]
    public struct WeatherSkyState {
        public bool useClouds;
        public Vector2 cloudHeightThresholds;
        public Vector2 cloudDensityThresholds;
        public Vector2 cloudSizes;
        public Vector2 cloudVelocity;

        public float sunSize;
        public float sunIntensity;
        public float moonSize;
        public float moonIntensity;

        public static WeatherSkyState FromWeather(Weather weather) {
            if (weather == null) {
                return default;
            }

            return new WeatherSkyState {
                useClouds = weather.useClouds,
                cloudHeightThresholds = weather.cloudHeightThresholds,
                cloudDensityThresholds = weather.cloudDensityThresholds,
                cloudSizes = weather.cloudSizes,
                cloudVelocity = weather.cloudVelocity,
                sunSize = weather.sunSize,
                sunIntensity = weather.sunIntensity,
                moonSize = weather.moonSize,
                moonIntensity = weather.moonIntensity
            };
        }

        public static WeatherSkyState Lerp(Weather a, Weather b, float t) {
            return Lerp(FromWeather(a), FromWeather(b), t);
        }

        public static WeatherSkyState Lerp(WeatherSkyState a, WeatherSkyState b, float t) {
            return new WeatherSkyState {
                useClouds = a.useClouds || b.useClouds,
                cloudHeightThresholds =
                    Vector2.Lerp(a.cloudHeightThresholds, b.cloudHeightThresholds, EaseInOutQuad(t)),
                cloudDensityThresholds =
                    Vector2.Lerp(a.cloudDensityThresholds, b.cloudDensityThresholds, EaseInOutQuad(t)),
                cloudSizes = Vector2.Lerp(a.cloudSizes, b.cloudSizes, EaseInOutQuad(t)),
                cloudVelocity = Vector2.Lerp(a.cloudVelocity, b.cloudVelocity, EaseInOutQuad(t)),
                sunSize = Mathf.Lerp(a.sunSize, b.sunSize, EaseInOutQuad(t)),
                sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, EaseInQuad(t)),
                moonSize = Mathf.Lerp(a.moonSize, b.moonSize, EaseInOutQuad(t)),
                moonIntensity = Mathf.Lerp(a.moonIntensity, b.moonIntensity, EaseInQuad(t))
            };
        }

        private static float EaseInQuad(float t) {
            return t * t;
        }

        private static float EaseInOutQuad(float t) {
            return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
        }
    }
}