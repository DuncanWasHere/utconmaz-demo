using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Utconmaz.Shaders {
    [Serializable]
    [VolumeComponentMenu("UTCONMAZ/Monitor Effect")]
    public class MonitorEffectSettings : VolumeComponent, IPostProcessComponent {
        [Tooltip("Overall blend amount of the monitor effect.")]
        public ClampedFloatParameter intensity = new(1f, 0f, 1f);

        [Tooltip("Base horizontal wobble applied across image rows.")]
        public ClampedFloatParameter lineJitter = new(0.0025f, 0f, 0.02f);

        [Tooltip("Extra horizontal wobble added to brighter parts of the image.")]
        public ClampedFloatParameter brightJitter = new(0.016f, 0f, 0.05f);

        [Tooltip("Strength of the unstable glow added around bright areas.")]
        public ClampedFloatParameter glow = new(1.25f, 0f, 4f);

        [Tooltip("Brightness level where the unstable glow starts to appear.")]
        public ClampedFloatParameter glowThreshold = new(1.6f, 0f, 4f);

        [Tooltip("Size of the unstable glow around bright areas.")]
        public ClampedFloatParameter glowRadius = new(1.35f, 0.25f, 4f);

        [Tooltip("Amount of subtle RGB separation on unstable bright edges.")]
        public ClampedFloatParameter chroma = new(0.12f, 0f, 2f);

        [Tooltip("Density of the animated row shimmer pattern layered over the image.")]
        public ClampedFloatParameter rowDensity = new(480f, 60f, 1200f);

        [Tooltip("Strength of the animated row shimmer pattern.")]
        public ClampedFloatParameter rowStrength = new(0.45f, 0f, 2f);

        [Tooltip("Speed of the monitor instability animation.")]
        public ClampedFloatParameter speed = new(1f, 0f, 5f);

        [Tooltip("Overall brightness multiplier applied after the monitor effect.")]
        public ClampedFloatParameter brightness = new(1f, 0f, 2f);

        [Tooltip("Horizontal collapse amount used for screen power transitions.")]
        public ClampedFloatParameter collapseX = new(0f, 0f, 1f);

        [Tooltip("Vertical collapse amount used for screen power transitions.")]
        public ClampedFloatParameter collapseY = new(0f, 0f, 1f);

        [Tooltip("Softness of the collapsing screen edges.")]
        public ClampedFloatParameter collapseFeather = new(0.02f, 0.001f, 0.25f);

        public bool IsActive() {
            return active && intensity.value > 0f;
        }
    }
}