using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

public class RetroMaterialPostprocessor : AssetPostprocessor {
    private const string ShaderName = "Retro Shaders Pro/Retro Lit";

    private void OnPreprocessMaterialDescription(MaterialDescription description, Material material,
        AnimationClip[] clips) {
        if (!assetPath.StartsWith("Assets/_UTCONMAZ/Models/")) {
            return;
        }

        var shader = Shader.Find(ShaderName);
        if (shader == null) {
            Debug.LogWarning($"[RetroPP] Shader not found: {ShaderName}");
            return;
        }

        material.shader = shader;

        // Try to preserve imported diffuse texture from the description.
        TexturePropertyDescription texDesc;
        if (description.TryGetProperty("_MainTex", out texDesc)) {
            material.SetTexture("_BaseMap", texDesc.texture);
        } else if (description.TryGetProperty("_BaseColorMap", out texDesc)) {
            material.SetTexture("_BaseMap", texDesc.texture);
        }

        Vector4 color;
        if (description.TryGetProperty("_Color", out color)) {
            material.SetColor("_BaseColor", color);
        } else if (description.TryGetProperty("_BaseColor", out color)) {
            material.SetColor("_BaseColor", color);
        }
    }

    public override uint GetVersion() {
        return 4;
    }

    private static void TrySet(Material material, string propertyName, float value) {
        if (material.HasProperty(propertyName)) {
            material.SetFloat(propertyName, value);
        }
    }

    private static void SetKeywordEnumOnly(Material material, string k0, string k1, string k2, string k3, int index) {
        string[] keys = { k0, k1, k2, k3 };
        for (var i = 0; i < keys.Length; i++) {
            if (string.IsNullOrEmpty(keys[i])) {
                continue;
            }

            if (i == index) {
                material.EnableKeyword(keys[i]);
            } else {
                material.DisableKeyword(keys[i]);
            }
        }
    }

    private static void SetKeywordEnumOnly(Material material, string k0, string k1, int index) {
        string[] keys = { k0, k1 };
        for (var i = 0; i < keys.Length; i++) {
            if (i == index) {
                material.EnableKeyword(keys[i]);
            } else {
                material.DisableKeyword(keys[i]);
            }
        }
    }

    private static void SetKeywordEnumOnly(Material material, string k0, string k1, string k2, int index) {
        string[] keys = { k0, k1, k2 };
        for (var i = 0; i < keys.Length; i++) {
            if (i == index) {
                material.EnableKeyword(keys[i]);
            } else {
                material.DisableKeyword(keys[i]);
            }
        }
    }
}