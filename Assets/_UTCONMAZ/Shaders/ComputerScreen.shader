Shader "UTCONMAZ/ComputerScreen" {
    Properties {
        _BaseMap ("Screen Texture", 2D) = "black" {}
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

        [Header(Warp)]
        _Warp ("Warp", Range(0, 0.25)) = 0
        _EdgeFade ("Edge Fade", Range(0, 1)) = 0

        [Header(Damage)]
        _DamageMap ("Damage Map", 2D) = "black" {}
        _DamageCount ("Damage Count", Range(0, 4)) = 0
        _DamageGlobal ("Damage Global", Range(0, 1)) = 0
        _Damage0 ("Damage 0 XY Radius Strength", Vector) = (0, 0, 0, 0)
        _Damage1 ("Damage 1 XY Radius Strength", Vector) = (0, 0, 0, 0)
        _Damage2 ("Damage 2 XY Radius Strength", Vector) = (0, 0, 0, 0)
        _Damage3 ("Damage 3 XY Radius Strength", Vector) = (0, 0, 0, 0)
        _DamageAtlas0 ("Damage Atlas 0 OffsetX OffsetY Rotation Tile", Vector) = (0, 0, 0, 0.5)
        _DamageAtlas1 ("Damage Atlas 1 OffsetX OffsetY Rotation Tile", Vector) = (0.5, 0, 0, 0.5)
        _DamageAtlas2 ("Damage Atlas 2 OffsetX OffsetY Rotation Tile", Vector) = (0, 0.5, 0, 0.5)
        _DamageAtlas3 ("Damage Atlas 3 OffsetX OffsetY Rotation Tile", Vector) = (0.5, 0.5, 0, 0.5)
    }

    SubShader {
        Tags {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
            "RenderType" = "Opaque"
        }

        Pass {
            Name "ComputerScreen"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"

            TEXTURE2D(_BaseMap);
            TEXTURE2D(_DamageMap);

            float4 _BaseMap_TexelSize;
            float4 _DamageMap_TexelSize;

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
            float _Warp;
            float _EdgeFade;

            float _DamageCount;
            float _DamageGlobal;
            float4 _Damage0;
            float4 _Damage1;
            float4 _Damage2;
            float4 _Damage3;
            float4 _DamageAtlas0;
            float4 _DamageAtlas1;
            float4 _DamageAtlas2;
            float4 _DamageAtlas3;

            struct Attributes {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input) {
                Varyings output;
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positionInputs.positionCS;
                output.uv = input.uv;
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

            float2 Rotate2D(float2 p, float angle) {
                float s = sin(angle);
                float c = cos(angle);
                return float2(
                    p.x * c - p.y * s,
                    p.x * s + p.y * c
                );
            }

            float2 WarpUV(float2 uv) {
                if (_Warp <= 0.0001) {
                    return uv;
                }

                float2 p = uv * 2.0 - 1.0;
                float2 offset = p.yx * p.yx;
                p += p * offset * _Warp;
                return p * 0.5 + 0.5;
            }

            float3 SampleSource(float2 uv) {
                return SAMPLE_TEXTURE2D(_BaseMap, sampler_LinearClamp, uv).rgb;
            }

            float3 SampleGlow(float2 uv, float2 texel, float radius) {
                float2 o1 = texel * radius;
                float2 o2 = texel * radius * 2.0;

                float3 s0 = SampleSource(uv + float2(o1.x, 0.0));
                float3 s1 = SampleSource(uv + float2(-o1.x, 0.0));
                float3 s2 = SampleSource(uv + float2(0.0, o1.y));
                float3 s3 = SampleSource(uv + float2(0.0, -o1.y));
                float3 s4 = SampleSource(uv + float2(o2.x, o2.y));
                float3 s5 = SampleSource(uv + float2(-o2.x, o2.y));
                float3 s6 = SampleSource(uv + float2(o2.x, -o2.y));
                float3 s7 = SampleSource(uv + float2(-o2.x, -o2.y));

                return (s0 + s1 + s2 + s3 + s4 + s5 + s6 + s7) * 0.125;
            }

            void AccumulateDamagePoint(
                float2 uv,
                float4 damage,
                float4 atlas,
                inout float damageAlpha,
                inout float3 damageColor,
                inout float burnMask,
                inout float tearMask
            ) {
                float radius = max(damage.z, 0.0001);
                float strength = max(damage.w, 0.0);

                if (strength <= 0.0001) {
                    return;
                }

                float2 local = (uv - damage.xy) / radius;
                local = Rotate2D(local, atlas.z);
                local = local * 0.5 + 0.5;

                if (local.x < 0.0 || local.x > 1.0 || local.y < 0.0 || local.y > 1.0) {
                    return;
                }

                float tile = max(atlas.w, 0.0001);
                float2 atlasUv = atlas.xy + local * tile;

                float4 damageSample = SAMPLE_TEXTURE2D(_DamageMap, sampler_PointClamp, atlasUv);

                float textureMask = step(0.06, damageSample.a);
                if (textureMask < 0.5) {
                    return;
                }

                float2 centered = local * 2.0 - 1.0;
                float distanceFromCenter = length(centered);

                float boundsMask = 1.0 - step(1.08, distanceFromCenter);
                float mask = saturate(textureMask * boundsMask * strength);

                if (mask <= 0.0001) {
                    return;
                }

                float luma = Luma(damageSample.rgb);
                float3 darkCoreTint = float3(0.05, 0.055, 0.065);
                float3 brightCrackTint = float3(0.86, 0.9, 1.0);
                float3 sampledDamageColor = lerp(darkCoreTint, brightCrackTint, smoothstep(0.08, 0.78, luma));

                if (mask >= damageAlpha) {
                    damageColor = sampledDamageColor;
                } else {
                    damageColor = lerp(damageColor, sampledDamageColor, mask * 0.35);
                }

                damageAlpha = max(damageAlpha, mask);

                float burnRing = step(0.28, distanceFromCenter) * (1.0 - step(0.82, distanceFromCenter));
                burnMask = max(burnMask, mask * burnRing);

                float verticalBand = exp(-abs(uv.y - damage.y) / max(radius * 0.22, 0.0001));
                float horizontalFalloff = 1.0 - smoothstep(0.0, radius * 2.6, abs(uv.x - damage.x));
                tearMask = max(tearMask, verticalBand * horizontalFalloff * mask * 0.55);
            }

            void ComputeScreenDamage(
                float2 uv,
                out float damageAlpha,
                out float3 damageColor,
                out float burnMask,
                out float tearMask
            ) {
                damageAlpha = 0.0;
                damageColor = 0.0;
                burnMask = 0.0;
                tearMask = 0.0;

                if (_DamageCount > 0.5) {
                    AccumulateDamagePoint(uv, _Damage0, _DamageAtlas0, damageAlpha, damageColor, burnMask, tearMask);
                }

                if (_DamageCount > 1.5) {
                    AccumulateDamagePoint(uv, _Damage1, _DamageAtlas1, damageAlpha, damageColor, burnMask, tearMask);
                }

                if (_DamageCount > 2.5) {
                    AccumulateDamagePoint(uv, _Damage2, _DamageAtlas2, damageAlpha, damageColor, burnMask, tearMask);
                }

                if (_DamageCount > 3.5) {
                    AccumulateDamagePoint(uv, _Damage3, _DamageAtlas3, damageAlpha, damageColor, burnMask, tearMask);
                }

                damageAlpha = saturate(damageAlpha);
                burnMask = saturate(burnMask);
                tearMask = saturate(tearMask);
            }

            void ComputePowerFlare(float2 uv, out float visibleMask, out float flareMask) {
                float2 centered = uv - 0.5;

                float aspect = _ScreenParams.x / max(_ScreenParams.y, 1.0);
                float2 p = float2(centered.x * aspect, centered.y);

                float openX = 1.0 - _CollapseX;
                float openY = 1.0 - _CollapseY;
                float openAmount = saturate(min(openX, openY));

                float feather = lerp(0.0015, 0.025, saturate(_CollapseFeather * 4.0));

                float coreSize = lerp(0.0012, 0.012, smoothstep(0.0, 0.2, openX));
                float coreDist = length(p);
                float core = exp(-coreDist / max(coreSize + feather * 0.35, 0.0001));

                float horizLength = lerp(0.002, 1.15, smoothstep(0.08, 1.0, openX));
                float horizThickness = lerp(0.0012, 0.42, smoothstep(0.0, 1.0, openY));

                float horizDist = abs(p.x) / max(horizLength, 0.0001) + abs(p.y) / max(horizThickness, 0.0001);
                float horiz = exp(-horizDist * (6.5 - feather * 40.0));

                float horizSoftDist = abs(p.x) / max(horizLength * 1.15, 0.0001) + abs(p.y) / max(horizThickness * 2.2, 0.0001);
                float horizSoft = exp(-horizSoftDist * (3.2 - feather * 18.0));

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

                float fullScreenBlend = smoothstep(0.72, 1.0, openAmount);

                visibleMask = lerp(flareVisible, 1.0, fullScreenBlend);
                flareMask = lerp(flareBloom, 1.0, fullScreenBlend);

                float fullyCollapsed = step(0.999, _CollapseX) * step(0.999, _CollapseY);
                if (fullyCollapsed > 0.5) {
                    float tinyCore = exp(-length(p) / 0.0014);
                    visibleMask = tinyCore;
                    flareMask = tinyCore * 1.25;
                }
            }

            half4 Frag(Varyings input) : SV_Target {
                float2 meshUV = input.uv;
                float2 uv = WarpUV(meshUV);

                float outOfBounds =
                    step(uv.x, 0.0) +
                    step(1.0, uv.x) +
                    step(uv.y, 0.0) +
                    step(1.0, uv.y);

                if (outOfBounds > 0.0) {
                    discard;
                }

                float damageAlpha;
                float3 damageColor;
                float damageBurn;
                float damageTear;
                ComputeScreenDamage(uv, damageAlpha, damageColor, damageBurn, damageTear);

                float2 texel = _BaseMap_TexelSize.xy;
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

                float tearNoise = Hash12(float2(lineIndex * 0.071, floor(t * 48.0))) - 0.5;
                float tearShift = tearNoise * damageTear * 0.018;

                float2 shiftedUv = float2(uv.x + baseShift + brightShift + tearShift, uv.y);

                float chromaOffset = texel.x * _Chroma * (0.25 + brightMask + damageBurn * 0.5);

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
                float colorRestore = smoothstep(0.82, 0.98, openAmount);

                float3 whiteFlare = float3(1.0, 1.0, 1.0) * flareMask * _Brightness;
                float3 picture = color * visibleMask;
                float3 poweredColor = lerp(whiteFlare, picture, colorRestore);

                float flickerNoise = Hash12(float2(floor(uv.x * 512.0), floor(t * 42.0 + uv.y * _RowDensity)));
                float damageFlicker = damageBurn * step(0.84, flickerNoise) * 0.12;

                float damageOverwrite = saturate(damageAlpha * 1.35);
                poweredColor = lerp(poweredColor, damageColor, damageOverwrite);
                poweredColor += damageBurn * float3(0.18, 0.28, 0.60) * 0.22;
                poweredColor += damageFlicker;
                poweredColor *= 1.0 - saturate(_DamageGlobal) * 0.10;

                float edgeFade = 1.0;
                if (_EdgeFade > 0.0001) {
                    float2 edge = abs(meshUV * 2.0 - 1.0);
                    float edgeAmount = max(edge.x, edge.y);
                    edgeFade = 1.0 - smoothstep(1.0 - _EdgeFade, 1.0, edgeAmount);
                }

                float3 finalColor = lerp(original, poweredColor, _Intensity) * edgeFade;
                return half4(saturate(finalColor), 1.0);
            }
            ENDHLSL
        }
    }
}
