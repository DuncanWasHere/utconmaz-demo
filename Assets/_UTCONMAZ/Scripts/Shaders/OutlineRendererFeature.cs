using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Utconmaz.Shaders {
    public sealed class OutlineRendererFeature : ScriptableRendererFeature {
        public static bool GloballyEnabled = true;

        public static float GlobalIntensityMultiplier = 1f;

        public Settings settings = new();

        private OutlinePass _pass;

        public override void Create() {
            _pass = new OutlinePass(settings);
            _pass.renderPassEvent = settings.passEvent;
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData) {
            if (settings.maskMaterial == null || settings.compositeMaterial == null) {
                return;
            }

            renderer.EnqueuePass(_pass);
        }

        [Serializable]
        public sealed class Settings {
            [Tooltip("Renderers with these Rendering Layer bits set are rendered into the outline mask.")]
            public uint outlineRenderingLayerMask = 1u << 7;

            public Material maskMaterial;
            public Material compositeMaterial;
            public RenderPassEvent passEvent = RenderPassEvent.AfterRenderingTransparents;

            [Range(0.5f, 6f)] public float thicknessPixels = 2f;
            [Range(1f, 50f)] public float edgeStrength = 12f;
            public int downscale = 1;
        }

        private sealed class OutlinePass : ScriptableRenderPass {
            private static readonly int OutlineMaskTexId = Shader.PropertyToID("_OutlineMaskTex");
            private static readonly int ThicknessPxId = Shader.PropertyToID("_OutlineThicknessPx");
            private static readonly int EdgeStrengthId = Shader.PropertyToID("_OutlineEdgeStrength");

            private static readonly int MaskOutlineColorId = Shader.PropertyToID("_OutlineColor");
            private static readonly int MaskOutlineFadeId = Shader.PropertyToID("_OutlineFade");
            private readonly Settings _s;

            public OutlinePass(Settings settings) {
                _s = settings;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameContext) {
                if (!GloballyEnabled) {
                    return;
                }

                if (_s.maskMaterial == null || _s.compositeMaterial == null) {
                    return;
                }

                var resources = frameContext.Get<UniversalResourceData>();
                var renderingData = frameContext.Get<UniversalRenderingData>();
                var cameraData = frameContext.Get<UniversalCameraData>();
                var lightData = frameContext.Get<UniversalLightData>();

                var cameraColor = resources.activeColorTexture;
                var cameraDepth = resources.activeDepthTexture;

                if (!cameraColor.IsValid()) {
                    return;
                }

                // Mask descriptor (optionally downscaled)
                var maskDesc = cameraColor.GetDescriptor(renderGraph);
                maskDesc.name = "OutlineMask";
                maskDesc.colorFormat = GraphicsFormat.R8G8B8A8_UNorm;
                maskDesc.depthBufferBits = DepthBits.None;
                maskDesc.msaaSamples = MSAASamples.None;
                maskDesc.clearBuffer = true;
                maskDesc.clearColor = Color.clear;

                var ds = Mathf.Max(1, _s.downscale);
                maskDesc.width = Mathf.Max(1, maskDesc.width / ds);
                maskDesc.height = Mathf.Max(1, maskDesc.height / ds);

                var maskTex = renderGraph.CreateTexture(maskDesc);

                // PASS 1: draw objects on outlineLayer into maskTex with override material
                using (var builder =
                       renderGraph.AddRasterRenderPass<MaskPassData>("Outline Mask Pass", out var passData)) {
                    var sortFlags = cameraData.defaultOpaqueSortFlags;
                    var filter = new FilteringSettings(RenderQueueRange.all, ~0, _s.outlineRenderingLayerMask);

                    var tags = new List<ShaderTagId> {
                        new("SRPDefaultUnlit"),
                        new("UniversalForward"),
                        new("UniversalForwardOnly"),
                        new("DepthOnly")
                    };

                    var drawSettings =
                        RenderingUtils.CreateDrawingSettings(tags, renderingData, cameraData, lightData, sortFlags);
                    drawSettings.overrideMaterial = _s.maskMaterial;

                    var rlp = new RendererListParams(renderingData.cullResults, drawSettings, filter);
                    passData.rendererList = renderGraph.CreateRendererList(rlp);
                    passData.maskTex = maskTex;
                    passData.maskMat = _s.maskMaterial;

                    builder.UseRendererList(passData.rendererList);

                    builder.SetRenderAttachment(maskTex, 0);
                    builder.SetRenderAttachmentDepth(cameraDepth, AccessFlags.Read);

                    builder.SetRenderFunc(static (MaskPassData data, RasterGraphContext ctx) => {
                        // If you want a global multiplier, apply it here by setting fade on the override material.
                        // Per-object fade/color come from MaterialPropertyBlock on each renderer and override these.
                        if (GlobalIntensityMultiplier < 0.999f) {
                            data.maskMat.SetFloat(MaskOutlineFadeId, GlobalIntensityMultiplier);
                        }

                        ctx.cmd.ClearRenderTarget(true, true, Color.clear);
                        ctx.cmd.DrawRendererList(data.rendererList);
                    });
                }

                // PASS 2: copy cameraColor -> colorCopy (avoid read/write same RT)
                var copyDesc = cameraColor.GetDescriptor(renderGraph);
                copyDesc.name = "OutlineColorCopy";
                copyDesc.msaaSamples = MSAASamples.None;

                var colorCopy = renderGraph.CreateTexture(copyDesc);

                using (var builder =
                       renderGraph.AddRasterRenderPass<CopyPassData>("Outline Copy Color", out var passData)) {
                    passData.src = cameraColor;

                    builder.UseTexture(passData.src);
                    builder.SetRenderAttachment(colorCopy, 0);

                    builder.SetRenderFunc(static (CopyPassData data, RasterGraphContext ctx) => {
                        Blitter.BlitTexture(ctx.cmd, data.src, new Vector4(1, 1, 0, 0), 0, false);
                    });
                }

                // PASS 3: composite (bind mask via ctx.cmd.SetGlobalTexture with TextureHandle)
                using (var builder =
                       renderGraph.AddRasterRenderPass<CompositePassData>("Outline Composite", out var passData)) {
                    passData.srcColorCopy = colorCopy;
                    passData.maskTex = maskTex;
                    passData.compositeMat = _s.compositeMaterial;
                    passData.thicknessPx = Mathf.Max(0.5f, _s.thicknessPixels);
                    passData.edgeStrength = Mathf.Max(1f, _s.edgeStrength);

                    builder.UseTexture(passData.srcColorCopy);
                    builder.UseTexture(passData.maskTex);

                    builder.SetRenderAttachment(cameraColor, 0);
                    builder.AllowGlobalStateModification(true);

                    builder.SetRenderFunc(static (CompositePassData data, RasterGraphContext ctx) => {
                        var mat = data.compositeMat;
                        if (mat == null) {
                            return;
                        }

                        // RenderGraph-correct binding of TextureHandle:
                        ctx.cmd.SetGlobalTexture(OutlineMaskTexId, data.maskTex);
                        ctx.cmd.SetGlobalFloat(ThicknessPxId, data.thicknessPx);
                        ctx.cmd.SetGlobalFloat(EdgeStrengthId, data.edgeStrength);

                        Blitter.BlitTexture(ctx.cmd, data.srcColorCopy, new Vector4(1, 1, 0, 0), mat, 0);
                    });
                }
            }

            private sealed class MaskPassData {
                internal Material maskMat;
                internal TextureHandle maskTex;
                internal RendererListHandle rendererList;
            }

            private sealed class CopyPassData {
                internal TextureHandle src;
            }

            private sealed class CompositePassData {
                internal Material compositeMat;
                internal float edgeStrength;
                internal TextureHandle maskTex;
                internal TextureHandle srcColorCopy;
                internal float thicknessPx;
            }
        }
    }
}