using System;
using UnityEngine;

namespace Utconmaz.Lighting {
    [Serializable]
    public struct LightingState {
        public Color ambientColor;
        public float ambientStrength;

        public Color fogColor;
        public float fogExponent;
        public float fogStart;
        public float fogEnd;

        public Color sunlightColor;
        public float sunlightStrength;

        public Color horizonColor;
        public Color skyLowerColor;
        public Color skyUpperColor;
        public Color cloudLayerColor;

        public Color starsColor;
        public Color moonColor;
        public Color sunColor;

        public static LightingState FromAsset(LightingProfile asset) {
            if (asset == null) {
                return default;
            }

            return new LightingState {
                ambientColor = asset.ambientColor,
                ambientStrength = asset.ambientStrength,
                fogColor = asset.fogColor,
                fogExponent = asset.fogExponent,
                fogStart = asset.fogStart,
                fogEnd = asset.fogEnd,
                sunlightColor = asset.sunlightColor,
                sunlightStrength = asset.sunlightStrength,
                horizonColor = asset.horizonColor,
                skyLowerColor = asset.skyLowerColor,
                skyUpperColor = asset.skyUpperColor,
                cloudLayerColor = asset.cloudLayerColor,
                starsColor = asset.starsColor,
                moonColor = asset.moonColor,
                sunColor = asset.sunColor
            };
        }

        public static LightingState Lerp(LightingProfile a, LightingProfile b, float t) {
            return Lerp(FromAsset(a), FromAsset(b), t);
        }

        public static LightingState Lerp(LightingState a, LightingState b, float t) {
            return new LightingState {
                ambientColor = Color.Lerp(a.ambientColor, b.ambientColor, EaseInOutQuad(t)),
                ambientStrength = Mathf.Lerp(a.ambientStrength, b.ambientStrength, EaseInQuad(t)),
                fogColor = Color.Lerp(a.fogColor, b.fogColor, EaseInOutQuad(t)),
                fogExponent = Mathf.Lerp(a.fogExponent, b.fogExponent, EaseInQuad(t)),
                fogStart = Mathf.Lerp(a.fogStart, b.fogStart, EaseOutQuad(t)),
                fogEnd = Mathf.Lerp(a.fogEnd, b.fogEnd, EaseOutQuad(t)),
                sunlightColor = Color.Lerp(a.sunlightColor, b.sunlightColor, EaseInOutQuad(t)),
                sunlightStrength = Mathf.Lerp(a.sunlightStrength, b.sunlightStrength, EaseInQuad(t)),
                horizonColor = Color.Lerp(a.horizonColor, b.horizonColor, SmoothStep(t)),
                skyLowerColor = Color.Lerp(a.skyLowerColor, b.skyLowerColor, EaseInOutQuad(t)),
                skyUpperColor = Color.Lerp(a.skyUpperColor, b.skyUpperColor, EaseInOutQuad(t)),
                cloudLayerColor = Color.Lerp(a.cloudLayerColor, b.cloudLayerColor, EaseOutQuad(t)),
                starsColor = Color.Lerp(a.starsColor, b.starsColor, EaseInOutCubic(t)),
                sunColor = Color.Lerp(a.sunColor, b.sunColor, EaseInOutQuad(t)),
                moonColor = Color.Lerp(a.moonColor, b.moonColor, EaseOutQuad(t))
            };
        }

        private static float EaseInQuad(float t) {
            return t * t;
        }

        private static float EaseOutQuad(float t) {
            return 1f - (1f - t) * (1f - t);
        }

        private static float EaseInOutQuad(float t) {
            return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
        }

        private static float EaseInOutCubic(float t) {
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        private static float SmoothStep(float t) {
            return t * t * (3f - 2f * t);
        }
    }
}