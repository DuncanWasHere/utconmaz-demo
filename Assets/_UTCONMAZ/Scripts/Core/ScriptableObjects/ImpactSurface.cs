using UnityEngine;

namespace Utconmaz.Core {
    [CreateAssetMenu(menuName = "UTCONMAZ/Core/Impact Surface")]
    public sealed class ImpactSurface : ScriptableObject {
        [Tooltip("Physics material this impact surface matches.")]
        public PhysicsMaterial physicsMaterial;

        [Tooltip("Whether this surface can spawn impact effects without decals.")]
        public bool soft;

        [Tooltip("Texture used for bullet impact decals. Use a 2x2 decal atlas.")]
        public Texture2D decalTexture;

        [Tooltip("Texture used for slash impact decals. Use a 2x2 decal atlas.")]
        public Texture2D slashDecalTexture;

        [Tooltip("Prefab spawned when this surface is hit.")]
        public GameObject impactEffectPrefab;

        [Tooltip("Sounds randomly selected when this surface is hit.")]
        public AudioClip[] impactSounds;

        [Tooltip("Sounds randomly selected when this surface is stepped on.")]
        public AudioClip[] footstepSounds;

        [Tooltip("Sounds randomly selected when this surface is landed on.")]
        public AudioClip[] landingSounds;

        [Tooltip("Minimum decal size in world units.")]
        public float minSize = 0.08f;

        [Tooltip("Maximum decal size in world units.")]
        public float maxSize = 0.14f;

        [Tooltip("How long generated decals remain in the scene.")]
        public float lifetime = 60f;
    }
}
