Shader "UTCONMAZ/Effects/Flipbook"
{
    Properties
    {
        _MainTex ("Flipbook", 2D) = "white" {}
        _Columns ("Columns", Float) = 8
        _Rows ("Rows", Float) = 8
        _Frames ("Frames", Float) = 64
        _FramesPerSecond ("Frames Per Second", Float) = 12
        _Intensity ("Intensity", Float) = 1
        _AlphaClip ("Alpha Clip", Range(0, 1)) = 0.01
        _Tint ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "Queue"="Transparent"
            "RenderType"="Transparent"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Columns;
                float _Rows;
                float _Frames;
                float _FramesPerSecond;
                float _Intensity;
                float _AlphaClip;
                float4 _Tint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            float2 GetFlipbookUV(float2 baseUV, float frame, float columns, float rows)
            {
                float frameIndex = floor(frame);
                float column = fmod(frameIndex, columns);
                float row = floor(frameIndex / columns);

                float2 cellSize = float2(1.0 / columns, 1.0 / rows);

                float2 uv;
                uv.x = baseUV.x * cellSize.x + column * cellSize.x;
                uv.y = baseUV.y * cellSize.y + (rows - 1.0 - row) * cellSize.y;

                return uv;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float currentFrame = floor(_Time.y * _FramesPerSecond);
                currentFrame = fmod(currentFrame, _Frames);

                float2 flipbookUV = GetFlipbookUV(input.uv, currentFrame, _Columns, _Rows);
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, flipbookUV) * _Tint;

                color.rgb *= _Intensity;

                clip(color.a - _AlphaClip);
                return color;
            }
            ENDHLSL
        }
    }
}
