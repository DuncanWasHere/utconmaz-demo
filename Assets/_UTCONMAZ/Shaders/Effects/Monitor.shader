Shader "UTCONMAZ/Effects/Monitor" {
    Properties {
        _Intensity ("Intensity", Range(0, 1)) = 1
        _LineJitter ("Line Jitter", Range(0, 0.02)) = 0.0025
        _BrightJitter ("Bright Jitter", Range(0, 0.05)) = 0.016
        _Glow ("Glow", Range(0, 4)) = 1.25
        _GlowThreshold ("Glow Threshold", Range(0, 4)) = 1.6
        _GlowRadius ("Glow Radius", Range(0.25, 4)) = 1.35
        _Chroma ("Chroma", Range(0, 2)) = 0.12
        _RowDensity ("Row Density", Range(60, 1200)) = 480
        _RowStrength ("Row Strength", Range(0, 2)) = 0.45
        _Speed ("Speed", Range(0, 5)) = 1
        _Brightness ("Brightness", Range(0, 8)) = 1
        _CollapseX ("Collapse X", Range(0, 1)) = 0
        _CollapseY ("Collapse Y", Range(0, 1)) = 0
        _CollapseFeather ("Collapse Feather", Range(0.001, 0.25)) = 0.02
    }

    SubShader {
        Tags {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }

        Cull Off
        ZWrite Off
        ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"

        TEXTURE2D(_BlitTexture);
        float4 _BlitTexture_TexelSize;

        float _Intensity;
        float _LineJitter;
        float _BrightJitter;
        float _Glow;
        float _GlowThreshold;
        float _GlowRadius;
        float _Chroma;
        float _RowDensity;
        float _RowStrength;
        float _Speed;
        float _Brightness;
        float _CollapseX;
        float _CollapseY;
        float _CollapseFeather;

        struct Attributes {
            uint vertexID : SV_VertexID;
        };

        struct Varyings {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        Varyings Vert(Attributes input) {
            Varyings output;

            float2 pos;
            pos.x = (input.vertexID == 2) ? 3.0 : -1.0;
            pos.y = (input.vertexID == 1) ? 3.0 : -1.0;

            output.positionCS = float4(pos, 0.0, 1.0);
            output.uv = float2(
                (input.vertexID == 2) ? 2.0 : 0.0,
                (input.vertexID == 1) ? 2.0 : 0.0
            );

            return output;
        }

        float Hash12(float2 p) {
            float3 p3 = frac(float3(p.xyx) * 0.1031);
            p3 += dot(p3, p3.yzx + 33.33);
            return frac((p3.x + p3.y) * p3.z);
        }

        float Luma(float3 c) {
            return dot(c, float3(0.2126, 0.7152, 0.0722));
        }

        float3 SampleSource(float2 uv) {
            return SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv).rgb;
        }

        float3 SampleGlow(float2 uv, float2 texel, float radius) {
            float2 o1 = texel * radius;
            float2 o2 = texel * radius * 2.0;

            float3 s0 = SampleSource(uv + float2( o1.x, 0.0));
            float3 s1 = SampleSource(uv + float2(-o1.x, 0.0));
            float3 s2 = SampleSource(uv + float2(0.0,  o1.y));
            float3 s3 = SampleSource(uv + float2(0.0, -o1.y));
            float3 s4 = SampleSource(uv + float2( o2.x,  o2.y));
            float3 s5 = SampleSource(uv + float2(-o2.x,  o2.y));
            float3 s6 = SampleSource(uv + float2( o2.x, -o2.y));
            float3 s7 = SampleSource(uv + float2(-o2.x, -o2.y));

            return (s0 + s1 + s2 + s3 + s4 + s5 + s6 + s7) * 0.125;
        }

        void ComputePowerFlare(float2 uv, out float visibleMask, out float flareMask) {
            float2 centered = uv - 0.5;

            float aspect = _ScreenParams.x / max(_ScreenParams.y, 1.0);
            float2 p = float2(centered.x * aspect, centered.y);

            float openX = 1.0 - _CollapseX;
            float openY = 1.0 - _CollapseY;
            float openAmount = saturate(min(openX, openY));

            float feather = lerp(0.0015, 0.025, saturate(_CollapseFeather * 4.0));

            // Small center core. Keep this tiny even at max collapse.
            float coreSize = lerp(0.0012, 0.012, smoothstep(0.0, 0.2, openX));
            float coreDist = length(p);
            float core = exp(-coreDist / max(coreSize + feather * 0.35, 0.0001));

            // Horizontal flare with diamond-ish taper.
            float horizLength = lerp(0.002, 1.15, smoothstep(0.08, 1.0, openX));
            float horizThickness = lerp(0.0012, 0.42, smoothstep(0.0, 1.0, openY));

            float horizDist = abs(p.x) / max(horizLength, 0.0001) + abs(p.y) / max(horizThickness, 0.0001);
            float horiz = exp(-horizDist * (6.5 - feather * 40.0));

            float horizSoftDist = abs(p.x) / max(horizLength * 1.15, 0.0001) + abs(p.y) / max(horizThickness * 2.2, 0.0001);
            float horizSoft = exp(-horizSoftDist * (3.2 - feather * 18.0));

            // Smaller vertical spike.
            float vertHeight = lerp(0.002, 0.18, smoothstep(0.0, 0.22, openX));
            float vertWidth = lerp(0.001, 0.035, smoothstep(0.0, 0.22, openX));

            float vertDist = abs(p.y) / max(vertHeight, 0.0001) + abs(p.x) / max(vertWidth, 0.0001);
            float vert = exp(-vertDist * (7.0 - feather * 42.0));

            float vertSoftDist = abs(p.y) / max(vertHeight * 1.3, 0.0001) + abs(p.x) / max(vertWidth * 2.0, 0.0001);
            float vertSoft = exp(-vertSoftDist * (3.4 - feather * 18.0));

            float vertFade = 1.0 - smoothstep(0.18, 0.55, openX);
            vert *= vertFade;
            vertSoft *= vertFade;

            float coreFade = 1.0 - smoothstep(0.15, 0.45, openX);
            core *= lerp(1.0, 0.65, 1.0 - coreFade);

            float flareVisible = saturate(core * 1.25 + horiz * 0.95 + vert * 0.5);
            float flareBloom = saturate(
                core * 1.4 +
                horiz * 1.0 +
                horizSoft * 0.75 +
                vert * 0.5 +
                vertSoft * 0.35
            );

            // When the screen is opening, transition from flare-shaped mask to full-screen.
            float fullScreenBlend = smoothstep(0.72, 1.0, openAmount);

            visibleMask = lerp(flareVisible, 1.0, fullScreenBlend);
            flareMask = lerp(flareBloom, 1.0, fullScreenBlend);

            // Keep the pinhole tiny at full collapse.
            float fullyCollapsed = step(0.999, _CollapseX) * step(0.999, _CollapseY);
            if (fullyCollapsed > 0.5) {
                float tinyCore = exp(-length(p) / 0.0014);
                visibleMask = tinyCore;
                flareMask = tinyCore * 1.25;
            }
        }

        half4 FragCopy(Varyings input) : SV_Target {
            return SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, input.uv);
        }

        half4 FragComposite(Varyings input) : SV_Target {
            float2 uv = input.uv;
            float2 texel = _BlitTexture_TexelSize.xy;
            float t = _Time.y * _Speed;

            float3 original = SampleSource(uv);
            float originalLuma = Luma(original);
            float brightMask = saturate((originalLuma - 0.35) * 2.2);

            float lineIndex = floor(uv.y * _RowDensity);
            float lineNoise = Hash12(float2(lineIndex * 0.013, floor(t * 60.0)));
            float lineWaveA = sin((uv.y * _RowDensity * 1.37) + t * 23.0 + lineNoise * 6.28318);
            float lineWaveB = sin((uv.y * _RowDensity * 0.51) - t * 17.0);

            float baseShift = (lineWaveA * 0.6 + lineWaveB * 0.4) * _LineJitter;
            float brightShift = ((lineNoise - 0.5) * 2.0) * _BrightJitter * brightMask;

            float2 shiftedUv = float2(uv.x + baseShift + brightShift, uv.y);

            float chromaOffset = texel.x * _Chroma * (0.25 + brightMask);

            float3 color;
            color.r = SampleSource(shiftedUv + float2(chromaOffset, 0.0)).r;
            color.g = SampleSource(shiftedUv).g;
            color.b = SampleSource(shiftedUv - float2(chromaOffset, 0.0)).b;

            float3 glowSample = SampleGlow(shiftedUv + float2(baseShift * 0.5, 0.0), texel, _GlowRadius);
            float glowMask = saturate((Luma(glowSample) - (_GlowThreshold * 0.25)) * _GlowThreshold);
            color += glowSample * glowMask * _Glow * 0.18;

            float rowPhase = uv.y * _RowDensity * 6.28318;
            float rowA = sin(rowPhase + t * 0.7 + lineNoise * 3.14159);
            float rowB = sin(rowPhase * 0.27 - t * 5.0 + lineNoise * 5.0);
            float rowAmount = (0.5 + 0.5 * rowA) * (0.7 + 0.3 * rowB);
            float rowShimmer = 1.0 - rowAmount * _RowStrength * 0.22;
            color *= rowShimmer;

            float visibleMask;
            float flareMask;
            ComputePowerFlare(uv, visibleMask, flareMask);

            float collapseAmount = saturate(max(_CollapseX, _CollapseY));
            float openAmount = 1.0 - collapseAmount;

            // Stay white during most of the transition, then return to color near the end.
            float colorRestore = smoothstep(0.82, 0.98, openAmount);

            float3 whiteFlare = float3(1.0, 1.0, 1.0) * flareMask * _Brightness;
            float3 picture = color * visibleMask;

            float3 poweredColor = lerp(whiteFlare, picture, colorRestore);

            color = lerp(original, poweredColor, _Intensity);

            return half4(saturate(color), 1.0);
        }
        ENDHLSL

        Pass {
            Name "MonitorCopy"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragCopy
            ENDHLSL
        }

        Pass {
            Name "MonitorComposite"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragComposite
            ENDHLSL
        }
    }
}
