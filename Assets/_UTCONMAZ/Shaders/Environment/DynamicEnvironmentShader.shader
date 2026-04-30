Shader "UTCONMAZ/Lighting/Physical Raymarched Sky"
{
    Properties
    {
        [Header(Celestial)]
        _SunDirection("Sun Direction", Vector) = (0, 1, 0, 0)
        _MoonDirection("Moon Direction", Vector) = (0, -1, 0, 0)

        _SunAngularDiameter("Sun Angular Diameter", Range(0.05, 5.0)) = 0.53
        _MoonAngularDiameter("Moon Angular Diameter", Range(0.05, 5.0)) = 0.53
        _SunIntensity("Sun Intensity", Range(0.0, 64.0)) = 20.0
        _MoonIntensity("Moon Intensity", Range(0.0, 8.0)) = 0.2
        _SunMieAngularDiameter("Sun Mie Angular Diameter", Range(0.1, 25.0)) = 4.0
        _SunMieStrength("Sun Mie Strength", Range(0.0, 8.0)) = 0.25

        [Header(Atmosphere)]
        _PlanetRadius("Planet Radius", Float) = 6371000.0
        _AtmosphereHeight("Atmosphere Height", Float) = 80000.0
        _AirScaleHeight("Air Scale Height", Float) = 8000.0
        _AerosolScaleHeight("Aerosol Scale Height", Float) = 1200.0
        _Turbidity("Turbidity", Range(1.0, 12.0)) = 2.5
        _MieAnisotropy("Mie Anisotropy", Range(0.0, 0.999)) = 0.76
        _OzoneStrength("Ozone Strength", Range(0.0, 4.0)) = 1.0

        [Header(Exposure)]
        _DayExposure("Day Exposure", Range(0.01, 32.0)) = 12.0
        _NightExposure("Night Exposure", Range(0.01, 32.0)) = 1.2
        _ExposureTransitionSharpness("Exposure Transition Sharpness", Range(0.1, 12.0)) = 3.0

        [Header(Night)]
        _NightRotation("Night Rotation", Range(0.0, 360.0)) = 0.0
        _StarDensity("Star Density", Range(0.0, 5.0)) = 1.0
        _StarIntensity("Star Intensity", Range(0.0, 8.0)) = 1.0
        _StarThreshold("Star Threshold", Range(0.8, 0.99999)) = 0.996

        [NoScaleOffset] _MoonTex("Moon Texture", 2D) = "white" {}

        [Header(Clouds)]
        [Toggle] _USE_CLOUDS("Use Clouds", Float) = 1
        _CloudCoverage("Cloud Coverage", Range(0.0, 1.0)) = 0.48
        _CloudSoftness("Cloud Softness", Range(0.001, 0.5)) = 0.06
        _CloudScale("Cloud Scale", Float) = 1.2
        _CloudDetailScale("Cloud Detail Scale", Float) = 3.0
        _CloudSpeed("Cloud Speed", Vector) = (0.004, 0.0015, 0, 0)
        _CloudHeightFade("Cloud Height Fade", Range(0.0, 8.0)) = 3.0
        _CloudAbsorption("Cloud Absorption", Range(0.0, 4.0)) = 0.55
        _CloudForwardScattering("Cloud Forward Scattering", Range(0.0, 4.0)) = 0.35
        _CloudAmbientMinimum("Cloud Ambient Minimum", Range(0.0, 1.0)) = 0.55

        [Header(Retro)]
        _DitherStrength("Dither Strength", Range(0.0, 1.0)) = 0.02
        
        [Header(Artistic Overrides)]
        [Toggle] _USE_ARTISTIC_TINT("Use Artistic Tint", Float) = 0
        [HDR] _SkyTintColor("Sky Tint Color", Color) = (1, 0.5, 0.2, 1)
        [HDR] _HorizonTintColor("Horizon Tint Color", Color) = (1, 0.35, 0.1, 1)
        [HDR] _SunTintColor("Sun Tint Color", Color) = (1, 0.45, 0.2, 1)
        _TintStrength("Tint Strength", Range(0, 1)) = 0
        _HorizonTintStrength("Horizon Tint Strength", Range(0, 2)) = 0
        _SunTintStrength("Sun Tint Strength", Range(0, 2)) = 0
        _ExtraAerosolDensity("Extra Aerosol Density", Range(0, 8)) = 0
        _Desaturation("Desaturation", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Background"
            "Queue" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off
        ZTest LEqual

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _USE_CLOUDS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"

            #define EPSILON 1e-6
            #define PRIMARY_STEPS 16
            #define LIGHT_STEPS 8

            struct Attributes {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float3 viewDirWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MoonTex);
            TEXTURE2D(_CloudNoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _SunDirection;
                float4 _MoonDirection;

                float _SunAngularDiameter;
                float _MoonAngularDiameter;
                float _SunIntensity;
                float _MoonIntensity;
                float _SunMieAngularDiameter;
                float _SunMieStrength;

                float _PlanetRadius;
                float _AtmosphereHeight;
                float _AirScaleHeight;
                float _AerosolScaleHeight;
                float _Turbidity;
                float _MieAnisotropy;
                float _OzoneStrength;

                float _DayExposure;
                float _NightExposure;
                float _ExposureTransitionSharpness;

                float _NightRotation;
                float _StarDensity;
                float _StarIntensity;
                float _StarThreshold;

                float _CloudCoverage;
                float _CloudSoftness;
                float _CloudScale;
                float _CloudDetailScale;
                float4 _CloudSpeed;
                float _CloudHeightFade;
                float _CloudAbsorption;
                float _CloudForwardScattering;
                float _CloudAmbientMinimum;

                float _DitherStrength;
            
                float _ExtraAerosolDensity;
                float _USE_ARTISTIC_TINT;
                float4 _SkyTintColor;
                float _TintStrength;
                float4 _HorizonTintColor;
                float _HorizonTintStrength;
                float4 _SunTintColor;
                float _SunTintStrength;
                float _Desaturation;
            CBUFFER_END

            float2 Rotate2D(float2 p, float degrees) {
                float a = radians(degrees);
                float s, c;
                sincos(a, s, c);
                return float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            float3 RotateAroundY(float3 v, float degrees) {
                float2 xz = Rotate2D(v.xz, degrees);
                return float3(xz.x, v.y, xz.y);
            }

            float Hash11(float p) {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            float Hash21(float2 p) {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float3 ACESFilm(float3 x) {
                float a = 2.51;
                float b = 0.03;
                float c = 2.43;
                float d = 0.59;
                float e = 0.14;
                return saturate((x * (a * x + b)) / (x * (c * x + d) + e));
            }

            float3 ApplyScreenDither(float3 color, float2 pixelPos) {
                static const float dither[16] = {
                    1.0/17.0,  9.0/17.0,  3.0/17.0, 11.0/17.0,
                    13.0/17.0, 5.0/17.0, 15.0/17.0, 7.0/17.0,
                    4.0/17.0, 12.0/17.0,  2.0/17.0, 10.0/17.0,
                    16.0/17.0, 8.0/17.0, 14.0/17.0, 6.0/17.0
                };

                uint ix = ((uint)pixelPos.x) & 3;
                uint iy = ((uint)pixelPos.y) & 3;
                float t = dither[iy * 4 + ix] - 0.5;
                return color + t * (_DitherStrength / 255.0);
            }

            float RayleighPhase(float cosTheta) {
                return 3.0 / (16.0 * PI) * (1.0 + cosTheta * cosTheta);
            }

            float MiePhase(float cosTheta, float g) {
                float g2 = g * g;
                float denom = pow(max(1.0 + g2 - 2.0 * g * cosTheta, EPSILON), 1.5);
                return (3.0 / (8.0 * PI)) * ((1.0 - g2) * (1.0 + cosTheta * cosTheta)) / ((2.0 + g2) * denom);
            }

            float3 GetBetaRayleigh() {
                return float3(5.802e-6, 13.558e-6, 33.100e-6);
            }

            float GetAerosolDensityMultiplier() {
                float baseValue = lerp(0.35, 3.0, saturate((_Turbidity - 1.0) / 11.0));
                return baseValue + _ExtraAerosolDensity;
            }

            float3 GetBetaMieScatter() {
                float mie = 3.996e-6 * GetAerosolDensityMultiplier();
                return float3(mie, mie, mie);
            }

            float3 GetBetaMieExtinction() {
                float mie = 4.440e-6 * GetAerosolDensityMultiplier();
                return float3(mie, mie, mie);
            }

            float OzoneDensity(float height) {
                float h = saturate(height / 30000.0);
                float d = saturate(1.0 - abs(h * 2.0 - 1.0));
                return d;
            }

            float3 GetBetaOzone() {
                return float3(0.650e-6, 1.881e-6, 0.085e-6) * _OzoneStrength;
            }

            float3 AtmosphereExtinction(float height) {
                float densityR = exp(-height / max(_AirScaleHeight, 1.0));
                float densityM = exp(-height / max(_AerosolScaleHeight, 1.0));
                float densityO = OzoneDensity(height);

                float3 sigma = densityR * GetBetaRayleigh();
                sigma += densityM * GetBetaMieExtinction();
                sigma += densityO * GetBetaOzone();

                return max(sigma, 1e-9);
            }

            float3 AtmosphereScatterRayleigh(float height) {
                return exp(-height / max(_AirScaleHeight, 1.0)) * GetBetaRayleigh();
            }

            float3 AtmosphereScatterMie(float height) {
                return exp(-height / max(_AerosolScaleHeight, 1.0)) * GetBetaMieScatter();
            }

            float2 IntersectSphere(float radius, float3 rayOrigin, float3 rayDir) {
                float b = dot(rayOrigin, rayDir);
                float c = dot(rayOrigin, rayOrigin) - radius * radius;
                float d = b * b - c;

                if (d < 0.0) {
                    return float2(-1.0, -1.0);
                }

                float s = sqrt(d);
                return float2(-b - s, -b + s);
            }

            float3 IntegrateOverSegment(float3 source, float3 transmittanceSegment, float3 transmittanceToSample, float3 sigmaE) {
                float3 safeSigma = max(sigmaE, 1e-6);
                return transmittanceToSample * source * ((1.0 - transmittanceSegment) / safeSigma);
            }

            float3 EvaluateSunTransmittance(float3 samplePos, float3 sunDir, float atmosphereRadius) {
                float2 hit = IntersectSphere(atmosphereRadius, samplePos, sunDir);
                float tMax = hit.y;
                if (tMax <= 0.0) {
                    return 1.0;
                }

                float dt = tMax / LIGHT_STEPS;
                float3 transmittance = 1.0;

                [loop]
                for (int i = 0; i < LIGHT_STEPS; i++) {
                    float t = (i + 0.5) * dt;
                    float3 p = samplePos + sunDir * t;
                    float r = length(p);
                    float height = max(0.0, r - _PlanetRadius);

                    float3 sigmaE = AtmosphereExtinction(height);
                    transmittance *= exp(-sigmaE * dt);
                }

                return transmittance;
            }

            float3 EvaluateAtmosphere(float3 viewDir, float3 sunDir) {
                float atmosphereRadius = _PlanetRadius + _AtmosphereHeight;
                float3 rayOrigin = float3(0.0, _PlanetRadius + 1.0, 0.0);

                float2 hit = IntersectSphere(atmosphereRadius, rayOrigin, viewDir);
                float tMax = hit.y;
                if (tMax <= 0.0) {
                    return 0.0;
                }

                float dt = tMax / PRIMARY_STEPS;
                float3 transmittanceToSample = 1.0;
                float3 skyColor = 0.0;

                [loop]
                for (int i = 0; i < PRIMARY_STEPS; i++) {
                    float t = (i + 0.5) * dt;
                    float3 p = rayOrigin + viewDir * t;
                    float r = length(p);
                    float height = max(0.0, r - _PlanetRadius);

                    float3 sigmaE = AtmosphereExtinction(height);
                    float3 sigmaR = AtmosphereScatterRayleigh(height);
                    float3 sigmaM = AtmosphereScatterMie(height);

                    float mu = dot(viewDir, sunDir);
                    float phaseR = RayleighPhase(mu);
                    float phaseM = MiePhase(mu, _MieAnisotropy);

                    float3 sunTransmittance = EvaluateSunTransmittance(p, sunDir, atmosphereRadius);
                    float3 source = sunTransmittance * (sigmaR * phaseR + sigmaM * phaseM);

                    float3 transmittanceSegment = exp(-sigmaE * dt);
                    skyColor += IntegrateOverSegment(source, transmittanceSegment, transmittanceToSample, sigmaE);
                    transmittanceToSample *= transmittanceSegment;
                }

                return max(skyColor, 0.0);
            }

            float DiscMask(float3 viewDir, float3 bodyDir, float angularDiameterDegrees, float softness) {
                float cosHalfAngle = cos(radians(angularDiameterDegrees * 0.5));
                float d = dot(normalize(viewDir), normalize(bodyDir));
                return smoothstep(cosHalfAngle - softness, cosHalfAngle + softness, d);
            }

            float2 AngularDiscUV(float3 viewDir, float3 bodyDir, float angularDiameterDegrees) {
                bodyDir = normalize(bodyDir);

                float3 helperUp = abs(bodyDir.y) > 0.99 ? float3(0, 0, 1) : float3(0, 1, 0);
                float3 right = normalize(cross(helperUp, bodyDir));
                float3 up = normalize(cross(bodyDir, right));

                float facing = max(dot(viewDir, bodyDir), 0.0001);
                float halfAngle = radians(max(angularDiameterDegrees, 0.001) * 0.5);
                float projectedRadius = tan(halfAngle);

                float2 local;
                local.x = dot(viewDir, right);
                local.y = dot(viewDir, up);
                local /= facing;
                local /= max(projectedRadius, 0.0001);

                return local * 0.5 + 0.5;
            }

            float3 EvaluateSun(float3 viewDir, float3 sunDir) {
                float sunDisc = DiscMask(viewDir, sunDir, _SunAngularDiameter, 0.0004);
                float sunGlow = DiscMask(viewDir, sunDir, max(_SunMieAngularDiameter, _SunAngularDiameter), 0.03);

                float3 sunAttenuation = EvaluateSunTransmittance(float3(0.0, _PlanetRadius + 1.0, 0.0), sunDir, _PlanetRadius + _AtmosphereHeight);
                float3 color = sunAttenuation * sunDisc * _SunIntensity;
                color += sunAttenuation * pow(sunGlow, 2.6) * (_SunIntensity * _SunMieStrength * 0.03);

                return color;
            }

            float4 EvaluateMoon(float3 viewDir, float3 moonDir, float3 sunDir) {
                float mask = DiscMask(viewDir, moonDir, _MoonAngularDiameter, 0.002);
                if (mask <= 0.0001) {
                    return 0;
                }

                float2 uv = AngularDiscUV(viewDir, moonDir, _MoonAngularDiameter);
                float4 texel = SAMPLE_TEXTURE2D(_MoonTex, sampler_PointClamp, uv);

                float lambert = saturate(dot(moonDir, -sunDir));
                float lighting = lerp(0.08, 1.0, lambert);

                texel.rgb *= _MoonIntensity * lighting;
                texel.a *= mask;

                return texel;
            }

            float3 EvaluateStars(float3 viewDir, float3 sunDir) {
                float night = saturate((-sunDir.y + 0.05) / 0.20);
                if (night <= 0.0001) {
                    return 0;
                }

                float3 dir = RotateAroundY(viewDir, _NightRotation);
                float3 absDir = abs(dir);
                float2 uv;
                float faceScale = 220.0 * _StarDensity;

                if (absDir.x >= absDir.y && absDir.x >= absDir.z) {
                    uv = dir.zy / max(absDir.x, 0.0001);
                } else if (absDir.y >= absDir.x && absDir.y >= absDir.z) {
                    uv = dir.xz / max(absDir.y, 0.0001);
                } else {
                    uv = dir.xy / max(absDir.z, 0.0001);
                }

                float2 cell = floor((uv * 0.5 + 0.5) * faceScale);
                float h = Hash21(cell);

                float star = step(_StarThreshold, h);
                if (star <= 0.0) {
                    return 0;
                }

                float3 tint = lerp(float3(1.0, 0.92, 0.85), float3(0.72, 0.82, 1.0), Hash11(h * 13.7));
                float twinkle = 0.85 + 0.15 * sin(_Time.y * 4.0 + h * 60.0);

                return tint * star * twinkle * _StarIntensity * night;
            }

            float SampleCloudNoisePoint(float2 uv) {
                return SAMPLE_TEXTURE2D(_CloudNoiseTex, sampler_PointRepeat, uv).r;
            }

            float SampleCloudNoiseSeamless(float3 dir, float scale, float2 scroll) {
                float3 ad = abs(dir);
                float2 uvX = dir.zy * 0.5 + 0.5;
                float2 uvY = dir.xz * 0.5 + 0.5;
                float2 uvZ = dir.xy * 0.5 + 0.5;

                uvX = uvX * scale + scroll;
                uvY = uvY * scale + scroll;
                uvZ = uvZ * scale + scroll;

                float nx = SampleCloudNoisePoint(uvX);
                float ny = SampleCloudNoisePoint(uvY);
                float nz = SampleCloudNoisePoint(uvZ);

                float3 w = pow(ad, 4.0);
                float sum = max(w.x + w.y + w.z, 0.0001);

                return (nx * w.x + ny * w.y + nz * w.z) / sum;
            }
            
            
float ValueNoise(float2 p) {
    float2 i = floor(p);
    float2 f = frac(p);

    float2 u = f * f * (3.0 - 2.0 * f);

    float a = Hash21(i);
    float b = Hash21(i + float2(1, 0));
    float c = Hash21(i + float2(0, 1));
    float d = Hash21(i + float2(1, 1));

    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float FBM(float2 p) {
    float value = 0.0;
    float amplitude = 0.5;

    value += ValueNoise(p) * amplitude;
    p *= 2.02;
    amplitude *= 0.5;

    value += ValueNoise(p) * amplitude;
    p *= 2.03;
    amplitude *= 0.5;

    value += ValueNoise(p) * amplitude;
    p *= 2.01;
    amplitude *= 0.5;

    value += ValueNoise(p) * amplitude;

    return value;
}

        float2 GetCloudLayerUV(float3 viewDir, float layerHeight) {
            float3 rayOrigin = float3(0.0, _PlanetRadius + 1.0, 0.0);

            float cloudRadius = _PlanetRadius + layerHeight;
            float2 hit = IntersectSphere(cloudRadius, rayOrigin, viewDir);

            float t = hit.y;
            if (t <= 0.0) {
                return 0.0;
            }

            float3 p = rayOrigin + viewDir * t;
            float3 n = normalize(p);

            float2 uv;
            uv.x = atan2(n.x, n.z) / (2.0 * PI) + 0.5;
            uv.y = asin(clamp(n.y, -1.0, 1.0)) / PI + 0.5;

            return uv;
        }

        float SampleCloudField(float2 uv) {
            float large = FBM(uv * _CloudScale);
            float medium = FBM(uv * (_CloudScale * 2.3) + float2(19.7, 7.3));
            float erosion = FBM(uv * _CloudDetailScale + float2(43.1, 27.9));

            float shape = large;
            shape = lerp(shape, shape * medium, 0.45);
            shape -= erosion * 0.33;

            return saturate(shape);
        }

        float3 EvaluateClouds(float3 viewDir, float3 sunDir) {
            if (viewDir.y <= 0.001) {
                return 0;
            }

            float2 wind = _CloudSpeed.xy * _Time.y;
            float2 uv = GetCloudLayerUV(viewDir, 2500.0);
            uv += wind;

            float field = SampleCloudField(uv);

            field = saturate((field - _CloudCoverage) / max(_CloudSoftness, 0.0001));
            float cloudMask = smoothstep(0.0, 1.0, field);

            // Much weaker than before. Just prevents ugly horizon junk.
            float horizonFade = smoothstep(-0.02, 0.08, viewDir.y);
            cloudMask *= horizonFade;

            float day = saturate(sunDir.y * 0.5 + 0.5);
            float forward = pow(saturate(dot(viewDir, sunDir)), 10.0) * _CloudForwardScattering;

            float3 ambient = lerp(float3(0.10, 0.11, 0.14), float3(0.72, 0.80, 0.92), day);
            float3 lit = lerp(float3(0.22, 0.20, 0.18), float3(1.0, 1.0, 1.0), day);
            float3 cloudColor = lerp(ambient * _CloudAmbientMinimum, lit + forward, 0.7);

            return cloudColor * cloudMask;
        }

            float EvaluateExposure(float sunHeight) {
                float dayAmount = saturate(sunHeight * 0.5 + 0.5);
                dayAmount = pow(dayAmount, _ExposureTransitionSharpness);
                return lerp(_NightExposure, _DayExposure, dayAmount);
            }

            Varyings vert(Attributes v) {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);

                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.viewDirWS = normalize(positionWS - _WorldSpaceCameraPos);

                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }
            
            float3 ApplyArtisticSkyTint(float3 color, float3 viewDir, float3 sunDir) {
                if (_USE_ARTISTIC_TINT < 0.5) {
                    return color;
                }

                float horizon = pow(1.0 - saturate(viewDir.y * 0.5 + 0.5), 2.0);
                float sunward = saturate(dot(viewDir, sunDir) * 0.5 + 0.5);

                float3 tinted = color;
                tinted = lerp(tinted, tinted * _SkyTintColor.rgb, _TintStrength);
                tinted = lerp(tinted, tinted + _HorizonTintColor.rgb * horizon, _HorizonTintStrength);
                tinted = lerp(tinted, tinted + _SunTintColor.rgb * sunward * horizon, _SunTintStrength);

                float luma = dot(tinted, float3(0.2126, 0.7152, 0.0722));
                tinted = lerp(tinted, luma.xxx, _Desaturation);

                return tinted;
            }

            float4 frag(Varyings i) : SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float3 viewDir = normalize(i.viewDirWS);
                float3 sunDir = normalize(_SunDirection.xyz);
                float3 moonDir = normalize(_MoonDirection.xyz);

                float3 color = 0.0;
                color += EvaluateAtmosphere(viewDir, sunDir);
                color += EvaluateSun(viewDir, sunDir);

                #ifdef _USE_CLOUDS
                    float3 clouds = EvaluateClouds(viewDir, sunDir);
                    float cloudLuma = saturate(dot(clouds, float3(0.2126, 0.7152, 0.0722)) * 1.5);
                    color = lerp(color, color + clouds, cloudLuma);
                #endif
                
                color += EvaluateStars(viewDir, sunDir);

                float4 moon = EvaluateMoon(viewDir, moonDir, sunDir);
                color = lerp(color, color + moon.rgb, moon.a);
                
                color = ApplyArtisticSkyTint(color, viewDir, sunDir);

                color *= EvaluateExposure(sunDir.y);
                color = ACESFilm(color);
                color = ApplyScreenDither(color, (i.screenPos.xy / i.screenPos.w) * _ScreenParams.xy);

                return float4(saturate(color), 1.0);
            }
            ENDHLSL
        }
    }
}   