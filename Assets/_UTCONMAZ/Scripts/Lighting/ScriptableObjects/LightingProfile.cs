using UnityEngine;

namespace Utconmaz.Lighting {
    [CreateAssetMenu(menuName = "UTCONMAZ/Lighting/Lighting Profile")]
    public class LightingProfile : ScriptableObject {
        [Header("Ambient")] public Color ambientColor = Color.gray;

        public float ambientStrength = 1f;

        [Header("Fog")] public Color fogColor = Color.gray;

        public float fogExponent;
        public float fogStart;
        public float fogEnd = 300f;

        [Header("Sunlight")] public Color sunlightColor = Color.white;

        public float sunlightStrength = 1f;

        [Header("Sky")] public Color horizonColor = Color.gray;

        public Color skyLowerColor = Color.gray;
        public Color skyUpperColor = Color.blue;
        public Color cloudLayerColor = Color.white;

        [Header("Celestials")] public Color starsColor = new(1f, 1f, 1f, 0f);

        public Color moonColor = new(1f, 1f, 1f, 0f);
        public Color sunColor = Color.white;
    }
}