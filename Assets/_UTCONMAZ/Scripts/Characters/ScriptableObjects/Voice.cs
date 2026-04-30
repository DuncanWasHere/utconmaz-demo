using UnityEngine;

namespace Utconmaz.Characters {
    [CreateAssetMenu(menuName = "UTCONMAZ/Characters/Voice")]
    public sealed class Voice : ScriptableObject {
        public AudioClip[] blips;
        [Range(0.01f, 0.2f)] public float minInterval = 0.04f;
        [Range(0.01f, 0.4f)] public float maxInterval = 0.09f;
        [Range(0f, 1f)] public float volume = 0.35f;
        [Range(0.5f, 2f)] public float pitchMin = 0.95f;
        [Range(0.5f, 2f)] public float pitchMax = 1.05f;
    }
}