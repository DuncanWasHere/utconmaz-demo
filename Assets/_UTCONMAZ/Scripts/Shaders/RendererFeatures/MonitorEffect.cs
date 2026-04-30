using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Utconmaz.Shaders {
    public class MonitorEffect : ScriptableRendererFeature {
        [SerializeField] private FeatureSettings settings = new();

        private MonitorEffectPass effectPass;

        private Material material;

        public override void Create() {
            if (settings.shader == null) {
                settings.shader = Shader.Find("UTCONMAZ/Effects/Monitor");
            }

            if (settings.shader == null) {
                Debug.LogError("MonitorEffect: Shader not found: UTCONMAZ/Effects/Monitor");
                return;
            }

            material = CoreUtils.CreateEngineMaterial(settings.shader);
            effectPass = new MonitorEffectPass(material);
            effectPass.renderPassEvent = settings.passEvent;
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData) {
            if (material == null || effectPass == null) {
                return;
            }

            var cameraType = renderingData.cameraData.cameraType;

            if (cameraType != CameraType.Game && cameraType != CameraType.SceneView) {
                return;
            }

            renderer.EnqueuePass(effectPass);
        }

        protected override void Dispose(bool disposing) {
            CoreUtils.Destroy(material);
        }

        [Serializable]
        public class FeatureSettings {
            [Tooltip("Shader used for this effect.")]
            public Shader shader;

            [Tooltip("When this effect should run.")]
            public RenderPassEvent passEvent = RenderPassEvent.AfterRenderingPostProcessing;
        }

        private class MonitorEffectPass : ScriptableRenderPass {
            private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
            private static readonly int LineJitterId = Shader.PropertyToID("_LineJitter");
            private static readonly int BrightJitterId = Shader.PropertyToID("_BrightJitter");
            private static readonly int GlowId = Shader.PropertyToID("_Glow");
            private static readonly int GlowThresholdId = Shader.PropertyToID("_GlowThreshold");
            private static readonly int GlowRadiusId = Shader.PropertyToID("_GlowRadius");
            private static readonly int ChromaId = Shader.PropertyToID("_Chroma");
            private static readonly int RowDensityId = Shader.PropertyToID("_RowDensity");
            private static readonly int RowStrengthId = Shader.PropertyToID("_RowStrength");
            private static readonly int SpeedId = Shader.PropertyToID("_Speed");
            private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
            private static readonly int CollapseXId = Shader.PropertyToID("_CollapseX");
            private static readonly int CollapseYId = Shader.PropertyToID("_CollapseY");
            private static readonly int CollapseFeatherId = Shader.PropertyToID("_CollapseFeather");

            private readonly Material material;

            public MonitorEffectPass(Material material) {
                this.material = material;
            }

            private void UpdateMaterial(MonitorEffectSettings settings) {
                material.SetFloat(IntensityId, settings.intensity.value);
                material.SetFloat(LineJitterId, settings.lineJitter.value);
                material.SetFloat(BrightJitterId, settings.brightJitter.value);
                material.SetFloat(GlowId, settings.glow.value);
                material.SetFloat(GlowThresholdId, settings.glowThreshold.value);
                material.SetFloat(GlowRadiusId, settings.glowRadius.value);
                material.SetFloat(ChromaId, settings.chroma.value);
                material.SetFloat(RowDensityId, settings.rowDensity.value);
                material.SetFloat(RowStrengthId, settings.rowStrength.value);
                material.SetFloat(SpeedId, settings.speed.value);
                material.SetFloat(BrightnessId, settings.brightness.value);
                material.SetFloat(CollapseXId, settings.collapseX.value);
                material.SetFloat(CollapseYId, settings.collapseY.value);
                material.SetFloat(CollapseFeatherId, settings.collapseFeather.value);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData) {
                if (material == null) {
                    return;
                }

                var settings = VolumeManager.instance.stack.GetComponent<MonitorEffectSettings>();

                if (settings == null || !settings.IsActive()) {
                    return;
                }

                var resourceData = frameData.Get<UniversalResourceData>();
                var cameraData = frameData.Get<UniversalCameraData>();

                UpdateMaterial(settings);

                var source = resourceData.activeColorTexture;

                var descriptor = cameraData.cameraTargetDescriptor;
                descriptor.depthBufferBits = 0;
                descriptor.msaaSamples = 1;

                var tempTexture = UniversalRenderer.CreateRenderGraphTexture(
                    renderGraph,
                    descriptor,
                    "_MonitorEffectTemp",
                    false
                );

                RenderGraphUtils.BlitMaterialParameters firstPass = new(source, tempTexture, material, 0);
                renderGraph.AddBlitPass(firstPass, "Monitor Effect Copy");

                RenderGraphUtils.BlitMaterialParameters secondPass = new(tempTexture, source, material, 1);
                renderGraph.AddBlitPass(secondPass, "Monitor Effect Composite");
            }
        }
    }
}