using UnityEngine;

namespace Utconmaz.Core {
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class EditorMarkerColor : MonoBehaviour {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Tooltip("RGB marker color. Alpha is taken from the renderer material.")]
        [SerializeField, ColorUsage(false, false)] private Color color = Color.red;
        
        private MaterialPropertyBlock propertyBlock;

        private void Reset() {
            Apply();
        }

        private void OnEnable() {
            Apply();
        }

        private void OnValidate() {
            Apply();
        }

        public void Apply() {
            propertyBlock ??= new MaterialPropertyBlock();

            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < renderers.Length; i++) {
                ApplyToRenderer(renderers[i]);
            }
        }

        private void ApplyToRenderer(Renderer aRenderer) {
            if (aRenderer == null || aRenderer.sharedMaterial == null) {
                return;
            }

            Material material = aRenderer.sharedMaterial;
            Color appliedColor = color;
            appliedColor.a = GetMaterialAlpha(material);

            aRenderer.GetPropertyBlock(propertyBlock);

            if (material.HasProperty(BaseColorId)) {
                propertyBlock.SetColor(BaseColorId, appliedColor);
            }

            if (material.HasProperty(ColorId)) {
                propertyBlock.SetColor(ColorId, appliedColor);
            }

            aRenderer.SetPropertyBlock(propertyBlock);
        }

        private static float GetMaterialAlpha(Material material) {
            if (material.HasProperty(BaseColorId)) {
                return material.GetColor(BaseColorId).a;
            }

            if (material.HasProperty(ColorId)) {
                return material.GetColor(ColorId).a;
            }

            return material.color.a;
        }
    }
}
