using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RetroShadersPro.URP
{
    [System.Serializable, VolumeComponentMenu("Retro Shaders Pro/CRT")]
    public class CRTSettings : VolumeComponent, IPostProcessComponent
    {
        public BoolParameter showInSceneView = new(true);
        public BoolParameter enabled = new(false);
        public RenderPassEventParameter renderPassEvent = new(PostProcessRenderPassEvent.AfterURPPostProcessing);
        public BoolParameter useBarrelDistortion = new(false); 
        public ClampedFloatParameter distortionStrength = new(0.0f, 0.0f, 1.0f);
        public ClampedFloatParameter distortionSmoothing = new(0.01f, 0.0f, 0.1f);

        public ColorRampModeParameter colorRampMode = new(ColorRampMode.None);
        public TextureParameter colorRampTex = new(null);
        public ClampedIntParameter redValues = new(256, 2, 256);
        public ClampedIntParameter greenValues = new(256, 2, 256);
        public ClampedIntParameter blueValues = new(256, 2, 256);

        public BoolParameter useDithering = new(false);

        public ColorParameter tintColor = new(Color.white, true, false, true);
        public ColorParameter backgroundColor = new(Color.black);
        public BoolParameter scaleParameters = new(false);
        public IntParameter verticalReferenceResolution = new(1080);
        public BoolParameter forcePointFiltering = new(false);
        public TextureParameter rgbTex = new(null);
        public ClampedFloatParameter rgbStrength = new(0.0f, 0.0f, 1.0f);
        public TextureParameter scanlineTex = new(null);
        public ClampedFloatParameter scanlineStrength = new(0.0f, 0.0f, 1.0f);
        public ClampedIntParameter scanlineSize = new(8, 1, 64);
        public ClampedFloatParameter scrollSpeed = new(0.0f, -10.0f, 10.0f);
        public ClampedIntParameter pixelSize = new(1, 1, 256);
        public ClampedFloatParameter randomWear = new(0.2f, 0.0f, 5.0f);
        public ClampedFloatParameter aberrationStrength = new(0.5f, 0.0f, 10.0f);

        public BoolParameter useTracking = new(false);
        public TextureParameter trackingTexture = new(null);
        public ClampedFloatParameter trackingSize = new(1.0f, 0.1f, 2.0f);
        public ClampedFloatParameter trackingStrength = new(0.1f, 0.0f, 50.0f);
        public ClampedFloatParameter trackingSpeed = new(0.1f, -2.5f, 2.5f);
        public ClampedFloatParameter trackingJitter = new(0.01f, 0.0f, 0.1f);
        public ClampedFloatParameter trackingColorDamage = new(0.05f, 0.0f, 1.0f);
        public ClampedFloatParameter trackingLinesThreshold = new(0.9f, 0.0f, 1.0f);
        public ColorParameter trackingLinesColor = new(new Color(1.0f, 1.0f, 1.0f, 0.5f));

        public ClampedFloatParameter brightness = new(1.0f, 0.0f, 5.0f);
        public ClampedFloatParameter contrast = new(1.0f, 0.0f, 5.0f);
        public BoolParameter enableInterlacing = new(false);

        public bool IsActive()
        {
            return enabled.value && active;
        }

        public bool IsTileCompatible()
        {
            return false;
        }
    }

    public enum PostProcessRenderPassEvent
    {
        [InspectorName("Before URP Post Processing")] BeforeURPPostProcessing,
        [InspectorName("After URP Post Processing")]  AfterURPPostProcessing
    }

    public enum ColorRampMode
    {
        None,
        [InspectorName("Game and Watch")] GameAndWatch,
        [InspectorName("Game Boy")] GB,
        [InspectorName("Game Boy Advance")] GBA,
        [InspectorName("Nintendo DS")] DS,
        Greyscale,
        NES,
        SNES,
        MSX2,
        [InspectorName("IBM PS-2")] IBMPS2,
        [InspectorName("Amstrad CPC")] Amstrad, 
        Teletext,
        [InspectorName("ZX Spectrum")] ZXSpectrum,
        [InspectorName("Sega Master System")] MasterSystem,
        [InspectorName("Sega Genesis")] Genesis,
        [InspectorName("Sega Game Gear")] GameGear,
        [InspectorName("Custom Luminance")] CustomLuminance,
        [InspectorName("Custom RGB")] CustomRGB,
        [InspectorName("Custom RGB+Intensity")] CustomIntensity,
        [InspectorName("Custom RGB Sliders")] CustomSliders
    }

    // Allow each volume settings object to track the render pass event.
    [Serializable]
    public sealed class RenderPassEventParameter : VolumeParameter<PostProcessRenderPassEvent>
    {
        public RenderPassEventParameter(PostProcessRenderPassEvent value, bool overrideState = false) : base(value, overrideState) { }
    }

    [Serializable]
    public sealed class ColorRampModeParameter : VolumeParameter<ColorRampMode>
    {
        public ColorRampModeParameter(ColorRampMode value, bool overrideState = false) : base(value, overrideState) { }
    }

    public static class ParameterTypeExtensions
    {
        public static RenderPassEvent Convert(this PostProcessRenderPassEvent renderPassEvent)
        {
            if (renderPassEvent == PostProcessRenderPassEvent.BeforeURPPostProcessing)
            {
                return RenderPassEvent.BeforeRenderingPostProcessing;
            }

            return RenderPassEvent.AfterRenderingPostProcessing;
        }
    }
}

