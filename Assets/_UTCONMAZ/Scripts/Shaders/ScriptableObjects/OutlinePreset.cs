using UnityEngine;

namespace Utconmaz.Shaders {
    [CreateAssetMenu(menuName = "UTCONMAZ/Renderer/Outline Preset")]
    public sealed class OutlinePreset : ScriptableObject {
        public Color outlineColor = new(0.75f, 0.18f, 0.01f, 1f);
        [Range(0.01f, 1f)] public float fadeInTime = 0.10f;
        [Range(0.01f, 1f)] public float fadeOutTime = 0.12f;

        [Header("Audio")] public AudioClip hoverSound;

        public AudioClip clickSound;
        [Range(0f, 1f)] public float volume = 1f;
    }
}