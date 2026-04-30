Shader "Hidden/OutlineComposite"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" }
        Pass
        {
            Name "Composite"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend One Zero

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D_X(_BlitTexture);
            SAMPLER(sampler_BlitTexture);

            TEXTURE2D(_OutlineMaskTex);
            SAMPLER(sampler_OutlineMaskTex);

            float _OutlineThicknessPx;   // pixels
            float _OutlineEdgeStrength;  // multiplier

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes a)
            {
                Varyings o;
                o.positionHCS = GetFullScreenTriangleVertexPosition(a.vertexID);
                o.uv = GetFullScreenTriangleTexCoord(a.vertexID);
                return o;
            }

            float EdgeFromMask(float2 uv, float2 texel, float thicknessPx, out float3 outlineRgb, out float fade)
            {
                float2 d = texel * thicknessPx;

                float4 c = SAMPLE_TEXTURE2D(_OutlineMaskTex, sampler_OutlineMaskTex, uv);
                outlineRgb = c.rgb;
                fade = c.a;

                // Max of alpha differences in neighborhood (cheap edge detect).
                float a0 = c.a;

                float a1 = SAMPLE_TEXTURE2D(_OutlineMaskTex, sampler_OutlineMaskTex, uv + float2( d.x, 0)).a;
                float a2 = SAMPLE_TEXTURE2D(_OutlineMaskTex, sampler_OutlineMaskTex, uv + float2(-d.x, 0)).a;
                float a3 = SAMPLE_TEXTURE2D(_OutlineMaskTex, sampler_OutlineMaskTex, uv + float2(0,  d.y)).a;
                float a4 = SAMPLE_TEXTURE2D(_OutlineMaskTex, sampler_OutlineMaskTex, uv + float2(0, -d.y)).a;

                float a5 = SAMPLE_TEXTURE2D(_OutlineMaskTex, sampler_OutlineMaskTex, uv + float2( d.x,  d.y)).a;
                float a6 = SAMPLE_TEXTURE2D(_OutlineMaskTex, sampler_OutlineMaskTex, uv + float2(-d.x,  d.y)).a;
                float a7 = SAMPLE_TEXTURE2D(_OutlineMaskTex, sampler_OutlineMaskTex, uv + float2( d.x, -d.y)).a;
                float a8 = SAMPLE_TEXTURE2D(_OutlineMaskTex, sampler_OutlineMaskTex, uv + float2(-d.x, -d.y)).a;

                float m = 0;
                m = max(m, abs(a0 - a1));
                m = max(m, abs(a0 - a2));
                m = max(m, abs(a0 - a3));
                m = max(m, abs(a0 - a4));
                m = max(m, abs(a0 - a5));
                m = max(m, abs(a0 - a6));
                m = max(m, abs(a0 - a7));
                m = max(m, abs(a0 - a8));

                // Use either local fade or neighbors; local fade works well with per-object fading.
                return saturate(m * _OutlineEdgeStrength);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float4 src = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_BlitTexture, i.uv);

                // Texel size: use screen params; mask RT may be downscaled but sampled with bilinear.
                float2 texel = 1.0 / _ScreenParams.xy;

                float3 outlineRgb;
                float fade;
                float edge = EdgeFromMask(i.uv, texel, _OutlineThicknessPx, outlineRgb, fade);

                float intensity = edge * fade;

                // Additive-style blend; keeps original color detail.
                src.rgb = src.rgb + outlineRgb * intensity;

                return src;
            }
            ENDHLSL
        }
    }
}
