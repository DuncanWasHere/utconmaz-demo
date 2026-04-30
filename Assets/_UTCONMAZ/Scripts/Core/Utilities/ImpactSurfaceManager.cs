using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Utconmaz.Core {
    public static class ImpactSurfaceManager {
        [ConfigSetting("Actor")]
        public const string DynamicDecalLayersSetting = "game.impact.dynamic_decal_layers";

        [ConfigSetting(0.025)]
        public const string NormalOffsetSetting = "game.impact.normal_offset";

        [ConfigSetting(0.16)]
        public const string ProjectionDepthSetting = "game.impact.projection_depth";

        [ConfigSetting(256)]
        public const string MaximumVisibleDecalsSetting = "game.impact.maximum_visible_decals";

        [ConfigSetting(0.8)]
        public const string OverlapScaleSetting = "game.impact.overlap_scale";

        private const string PlayerTag = "Player";
        private const string ThirdPersonLayerName = "ThirdPerson";
        private const float DynamicQuadOffsetMultiplier = 2.5f;
        private const int DecalAtlasVariantCount = 4;

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");
        private static readonly int CullId = Shader.PropertyToID("_Cull");
        private static readonly int DecalTilingId = Shader.PropertyToID("_DecalTiling");
        private static readonly int DecalOffsetId = Shader.PropertyToID("_DecalOffset");

        private static readonly Dictionary<Texture2D, Material[]> projectorMaterialVariantsByTexture = new();
        private static readonly Dictionary<Texture2D, Material[]> dynamicMaterialVariantsByTexture = new();
        private static readonly List<ActiveImpactDecal> activeDecals = new();

        private static ImpactSurfaceDatabase surfaceDatabase;
        private static Material projectorMaterialTemplate;
        private static LayerMask dynamicDecalLayers;
        private static Mesh quadMesh;
        private static float normalOffset;
        private static float projectionDepth;
        private static int maximumVisibleDecals;
        private static float overlapScale;
        private static int thirdPersonLayer;
        private static bool initialized;

        public static void Initialize() {
            if (initialized) {
                return;
            }

            surfaceDatabase = ResourceLoader.Load<ImpactSurfaceDatabase>(
                "ImpactSurfaceDatabase",
                nameof(ImpactSurfaceManager)
            );

            projectorMaterialTemplate = ResourceLoader.Load<Material>(
                "ImpactDecalAtlas",
                nameof(ImpactSurfaceManager)
            );

            dynamicDecalLayers = ParseLayerMask(GameConfig.GetString(DynamicDecalLayersSetting));
            normalOffset = GameConfig.GetFloat(NormalOffsetSetting);
            projectionDepth = GameConfig.GetFloat(ProjectionDepthSetting);
            maximumVisibleDecals = GameConfig.GetInt(MaximumVisibleDecalsSetting);
            overlapScale = GameConfig.GetFloat(OverlapScaleSetting);
            thirdPersonLayer = LayerMask.NameToLayer(ThirdPersonLayerName);

            if (thirdPersonLayer < 0) {
                Debug.LogError("ImpactSurfaceManager could not find layer '" + ThirdPersonLayerName + "'.");
            }

            GameplayEvents.Subscribe<HitEvent>(OnHit);
            initialized = true;
        }

        public static bool TryGetSurface(Collider surfaceCollider, out ImpactSurface surface) {
            surface = surfaceDatabase.GetSurface(surfaceCollider);
            return surface != null;
        }

        private static void OnHit(HitEvent hitEvent) {
            ImpactSurface surface = surfaceDatabase.GetSurface(hitEvent.collider);

            if (surface == null) {
                return;
            }

            SpawnImpactEffect(hitEvent, surface);
            PlayImpactSound(hitEvent, surface);
            SpawnImpactDecal(hitEvent, surface);
        }

        private static void SpawnImpactDecal(HitEvent hitEvent, ImpactSurface surface) {
            Texture2D decalTexture = GetDecalTexture(hitEvent, surface);

            if (decalTexture == null) {
                return;
            }

            CleanupDestroyedDecals();

            if (!TryGetAvailableDecalSize(hitEvent, surface, out float decalSize)) {
                return;
            }

            int atlasIndex = Random.Range(0, DecalAtlasVariantCount);
            GameObject decalObject = UsesDynamicDecal(hitEvent.collider.gameObject.layer)
                ? SpawnDynamicDecal(hitEvent, decalTexture, decalSize, atlasIndex)
                : SpawnProjectorDecal(hitEvent, decalTexture, decalSize, atlasIndex);

            if (decalObject == null) {
                return;
            }

            Object.Destroy(decalObject, surface.lifetime);
            RegisterDecal(decalObject, hitEvent, decalSize);
        }

        private static Texture2D GetDecalTexture(HitEvent hitEvent, ImpactSurface surface) {
            switch (hitEvent.decalMode) {
                case ImpactDecalMode.Bullet:
                    return surface.decalTexture;

                case ImpactDecalMode.Slash:
                    return surface.slashDecalTexture;

                default:
                    return null;
            }
        }

        private static GameObject SpawnProjectorDecal(
            HitEvent hitEvent,
            Texture2D decalTexture,
            float decalSize,
            int atlasIndex
        ) {
            GameObject decalObject = new("Impact Decal");
            decalObject.transform.position = hitEvent.point + hitEvent.normal * normalOffset;
            decalObject.transform.rotation = GetDecalRotation(hitEvent.normal);

            DecalProjector projector = decalObject.AddComponent<DecalProjector>();
            projector.material = GetProjectorMaterialVariant(decalTexture, atlasIndex);
            projector.size = new Vector3(decalSize, decalSize, projectionDepth);
            projector.pivot = new Vector3(0f, 0f, projectionDepth * 0.5f);

            decalObject.transform.SetParent(hitEvent.collider.transform, true);
            return decalObject;
        }

        private static GameObject SpawnDynamicDecal(
            HitEvent hitEvent,
            Texture2D decalTexture,
            float decalSize,
            int atlasIndex
        ) {
            ImpactDecalTarget decalTarget = hitEvent.collider.GetComponentInParent<ImpactDecalTarget>();

            if (decalTarget == null) {
                return SpawnDynamicQuadDecal(
                    hitEvent,
                    decalTexture,
                    decalSize,
                    atlasIndex,
                    hitEvent.collider.transform,
                    hitEvent.point,
                    hitEvent.normal
                );
            }

            ImpactDecalTarget.MeshDecalPlacement placement = decalTarget.GetClosestMeshDecalPlacement(
                hitEvent.point,
                hitEvent.normal
            );

            ImpactDecalTarget.MeshDecalResult meshDecalResult = decalTarget.CreateMeshDecal(
                placement,
                decalSize,
                atlasIndex,
                normalOffset
            );

            if (meshDecalResult.succeeded) {
                return SpawnActorMeshDecal(
                    hitEvent,
                    decalTexture,
                    meshDecalResult.decalParent,
                    meshDecalResult.mesh,
                    atlasIndex
                );
            }

            Transform decalParent = placement.succeeded
                ? placement.decalParent
                : decalTarget.GetClosestDecalParent(hitEvent.point);

            Vector3 decalPoint = placement.succeeded ? placement.point : hitEvent.point;
            Vector3 decalNormal = placement.succeeded ? placement.normal : hitEvent.normal;

            return SpawnDynamicQuadDecal(
                hitEvent,
                decalTexture,
                decalSize,
                atlasIndex,
                decalParent,
                decalPoint,
                decalNormal
            );
        }

        private static GameObject SpawnActorMeshDecal(
            HitEvent hitEvent,
            Texture2D decalTexture,
            Transform decalParent,
            Mesh decalMesh,
            int atlasIndex
        ) {
            GameObject decalObject = new("Impact Actor Decal");
            AssignPlayerDecalLayer(decalObject, hitEvent);

            decalObject.transform.SetParent(decalParent, false);

            MeshFilter meshFilter = decalObject.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = decalMesh;

            MeshRenderer meshRenderer = decalObject.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = GetDynamicMaterialVariant(decalTexture, atlasIndex);
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;

            GeneratedMeshOwner generatedMeshOwner = decalObject.AddComponent<GeneratedMeshOwner>();
            generatedMeshOwner.Mesh = decalMesh;

            return decalObject;
        }

        private static GameObject SpawnDynamicQuadDecal(
            HitEvent hitEvent,
            Texture2D decalTexture,
            float decalSize,
            int atlasIndex,
            Transform decalParent,
            Vector3 decalPoint,
            Vector3 decalNormal
        ) {
            GameObject decalObject = new("Impact Dynamic Decal");
            AssignPlayerDecalLayer(decalObject, hitEvent);

            decalObject.transform.position = decalPoint + decalNormal * normalOffset * DynamicQuadOffsetMultiplier;
            decalObject.transform.rotation = GetQuadRotation(decalNormal);
            decalObject.transform.localScale = new Vector3(decalSize, decalSize, 1f);
            decalObject.transform.SetParent(decalParent, true);

            MeshFilter meshFilter = decalObject.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = GetQuadMesh();

            MeshRenderer meshRenderer = decalObject.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = GetDynamicMaterialVariant(decalTexture, atlasIndex);
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;

            return decalObject;
        }

        private static void SpawnImpactEffect(HitEvent hitEvent, ImpactSurface surface) {
            if (surface.impactEffectPrefab == null || hitEvent.decalMode == ImpactDecalMode.None && !surface.soft) {
                return;
            }

            GameObject impactEffectObject = Object.Instantiate(
                surface.impactEffectPrefab,
                hitEvent.point + hitEvent.normal * normalOffset,
                GetParticleRotation(hitEvent.normal)
            );

            impactEffectObject.transform.SetParent(hitEvent.collider.transform, true);
            Object.Destroy(impactEffectObject, GetImpactEffectLifetime(impactEffectObject));
        }

        private static float GetImpactEffectLifetime(GameObject impactEffectObject) {
            ParticleSystem[] particleSystems = impactEffectObject.GetComponentsInChildren<ParticleSystem>();
            float lifetime = 0f;

            for (int i = 0; i < particleSystems.Length; i++) {
                ParticleSystem.MainModule mainModule = particleSystems[i].main;
                lifetime = Mathf.Max(lifetime, mainModule.duration + GetStartLifetimeMaximum(mainModule));
            }

            return lifetime;
        }

        private static float GetStartLifetimeMaximum(ParticleSystem.MainModule mainModule) {
            switch (mainModule.startLifetime.mode) {
                case ParticleSystemCurveMode.Constant:
                    return mainModule.startLifetime.constant;

                case ParticleSystemCurveMode.TwoConstants:
                    return mainModule.startLifetime.constantMax;

                case ParticleSystemCurveMode.Curve:
                    return mainModule.startLifetime.constant;

                case ParticleSystemCurveMode.TwoCurves:
                    return mainModule.startLifetime.constantMax;

                default:
                    return 0f;
            }
        }

        private static void PlayImpactSound(HitEvent hitEvent, ImpactSurface surface) {
            if (surface.impactSounds == null || surface.impactSounds.Length == 0) {
                return;
            }

            AudioClip impactSound = surface.impactSounds[Random.Range(0, surface.impactSounds.Length)];

            if (impactSound == null) {
                return;
            }

            AudioSource.PlayClipAtPoint(impactSound, hitEvent.point);
        }

        private static bool TryGetAvailableDecalSize(HitEvent hitEvent, ImpactSurface surface, out float decalSize) {
            float maximumSize = Random.Range(surface.minSize, surface.maxSize);
            float minimumSize = Mathf.Max(0.01f, surface.minSize * 0.45f);

            const int attempts = 4;

            for (int i = 0; i < attempts; i++) {
                float size = Mathf.Lerp(maximumSize, minimumSize, i / (float)(attempts - 1));

                if (OverlapsExistingDecal(hitEvent, size)) {
                    continue;
                }

                decalSize = size;
                return true;
            }

            decalSize = 0f;
            return false;
        }

        private static bool OverlapsExistingDecal(HitEvent hitEvent, float decalSize) {
            for (int i = 0; i < activeDecals.Count; i++) {
                ActiveImpactDecal activeDecal = activeDecals[i];

                if (activeDecal.decalObject == null || activeDecal.collider != hitEvent.collider) {
                    continue;
                }

                if (Vector3.Dot(activeDecal.normal, hitEvent.normal) < 0.92f) {
                    continue;
                }

                float combinedRadius = (activeDecal.size + decalSize) * 0.5f * overlapScale;
                float distance = Vector3.Distance(activeDecal.position, hitEvent.point);

                if (distance < combinedRadius) {
                    return true;
                }
            }

            return false;
        }

        private static void RegisterDecal(GameObject decalObject, HitEvent hitEvent, float decalSize) {
            activeDecals.Add(new ActiveImpactDecal(
                decalObject,
                hitEvent.collider,
                hitEvent.point,
                hitEvent.normal,
                decalSize
            ));

            while (activeDecals.Count > maximumVisibleDecals) {
                ActiveImpactDecal oldestDecal = activeDecals[0];
                activeDecals.RemoveAt(0);

                if (oldestDecal.decalObject != null) {
                    Object.Destroy(oldestDecal.decalObject);
                }
            }
        }

        private static void CleanupDestroyedDecals() {
            for (int i = activeDecals.Count - 1; i >= 0; i--) {
                if (activeDecals[i].decalObject == null) {
                    activeDecals.RemoveAt(i);
                }
            }
        }

        private static bool UsesDynamicDecal(int layer) {
            return (dynamicDecalLayers.value & (1 << layer)) != 0;
        }

        private static bool IsPlayerHit(HitEvent hitEvent) {
            return hitEvent.collider.CompareTag(PlayerTag) || hitEvent.collider.transform.root.CompareTag(PlayerTag);
        }

        private static void AssignPlayerDecalLayer(GameObject decalObject, HitEvent hitEvent) {
            if (thirdPersonLayer < 0 || !IsPlayerHit(hitEvent)) {
                return;
            }

            decalObject.layer = thirdPersonLayer;
        }

        private static Quaternion GetDecalRotation(Vector3 normal) {
            Quaternion rotation = Quaternion.LookRotation(-normal);
            return rotation * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }

        private static Quaternion GetQuadRotation(Vector3 normal) {
            Quaternion rotation = Quaternion.LookRotation(normal);
            return rotation * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }

        private static Quaternion GetParticleRotation(Vector3 normal) {
            return Quaternion.LookRotation(normal);
        }

        private static Material GetProjectorMaterialVariant(Texture2D texture, int index) {
            return GetProjectorMaterialVariants(texture)[index];
        }

        private static Material[] GetProjectorMaterialVariants(Texture2D texture) {
            if (projectorMaterialVariantsByTexture.TryGetValue(texture, out Material[] variants)) {
                return variants;
            }

            variants = new Material[DecalAtlasVariantCount];

            for (int i = 0; i < variants.Length; i++) {
                variants[i] = CreateProjectorMaterialVariant(texture, i);
            }

            projectorMaterialVariantsByTexture.Add(texture, variants);
            return variants;
        }

        private static Material CreateProjectorMaterialVariant(Texture2D texture, int index) {
            Material material = new(projectorMaterialTemplate);
            AssignTexture(material, texture);
            material.SetVector(DecalTilingId, new Vector2(0.5f, 0.5f));
            material.SetVector(DecalOffsetId, GetAtlasOffset(index));

            return material;
        }

        private static Material GetDynamicMaterialVariant(Texture2D texture, int index) {
            return GetDynamicMaterialVariants(texture)[index];
        }

        private static Material[] GetDynamicMaterialVariants(Texture2D texture) {
            if (dynamicMaterialVariantsByTexture.TryGetValue(texture, out Material[] variants)) {
                return variants;
            }

            variants = new Material[DecalAtlasVariantCount];

            for (int i = 0; i < variants.Length; i++) {
                variants[i] = CreateDynamicMaterialVariant(texture, i);
            }

            dynamicMaterialVariantsByTexture.Add(texture, variants);
            return variants;
        }

        private static Material CreateDynamicMaterialVariant(Texture2D texture, int index) {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");

            Material material = new(shader) {
                name = "Impact Dynamic Decal " + texture.name + " " + index
            };

            AssignTexture(material, texture);
            material.SetTextureScale(BaseMapId, new Vector2(0.5f, 0.5f));
            material.SetTextureOffset(BaseMapId, GetAtlasOffset(index));
            material.SetColor(BaseColorId, Color.white);
            material.SetFloat(SurfaceId, 1f);
            material.SetFloat(BlendId, 0f);
            material.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
            material.SetFloat(DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat(ZWriteId, 0f);
            material.SetFloat(CullId, (float)CullMode.Off);
            material.renderQueue = (int)RenderQueue.Transparent;
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            return material;
        }

        private static void AssignTexture(Material material, Texture2D texture) {
            material.SetTexture(BaseMapId, texture);
        }

        private static Vector2 GetAtlasOffset(int index) {
            int column = index % 2;
            int row = index / 2;

            return new Vector2(column * 0.5f, 0.5f - row * 0.5f);
        }

        private static Mesh GetQuadMesh() {
            if (quadMesh == null) {
                quadMesh = CreateQuadMesh();
            }

            return quadMesh;
        }

        private static Mesh CreateQuadMesh() {
            Mesh mesh = new() {
                name = "Impact Decal Quad"
            };

            mesh.vertices = new[] {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f)
            };

            mesh.uv = new[] {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f)
            };

            mesh.triangles = new[] {
                0, 1, 2,
                0, 2, 3
            };

            mesh.RecalculateBounds();
            return mesh;
        }

        private static LayerMask ParseLayerMask(string layerNames) {
            LayerMask layerMask = 0;

            if (string.IsNullOrWhiteSpace(layerNames)) {
                return layerMask;
            }

            string[] names = layerNames.Split(',', StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < names.Length; i++) {
                string layerName = names[i].Trim();
                int layer = LayerMask.NameToLayer(layerName);

                if (layer < 0) {
                    Debug.LogError("ImpactSurfaceManager could not find configured layer '" + layerName + "'.");
                    continue;
                }

                layerMask |= 1 << layer;
            }

            return layerMask;
        }

        private readonly struct ActiveImpactDecal {
            public readonly GameObject decalObject;
            public readonly Collider collider;
            public readonly Vector3 position;
            public readonly Vector3 normal;
            public readonly float size;

            public ActiveImpactDecal(
                GameObject decalObject,
                Collider collider,
                Vector3 position,
                Vector3 normal,
                float size
            ) {
                this.decalObject = decalObject;
                this.collider = collider;
                this.position = position;
                this.normal = normal;
                this.size = size;
            }
        }

        private sealed class GeneratedMeshOwner : MonoBehaviour {
            public Mesh Mesh { get; set; }

            private void OnDestroy() {
                if (Mesh != null) {
                    Object.Destroy(Mesh);
                }
            }
        }
    }
}
