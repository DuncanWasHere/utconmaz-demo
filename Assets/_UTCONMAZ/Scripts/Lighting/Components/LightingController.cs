using UnityEngine;
using UnityEngine.Rendering;

namespace Utconmaz.Lighting {
    public class PhysicalSkyController : MonoBehaviour {
        [Header("Assets")] [SerializeField] private Material skyboxMaterialTemplate;

        [SerializeField] private Texture2D moonTexture;
        [SerializeField] private Texture2D cloudNoiseTexture;

        [Header("Scene References")] [SerializeField]
        private Light sunLight;

        [Header("Time Of Day")] [SerializeField] [Range(0f, 1f)]
        private float timeOfDay01 = 0.5f;

        [SerializeField] private bool advanceTime = true;

        [SerializeField] [Min(0.01f)] private float dayLengthInMinutes = 20f;

        [Header("Sun Path")] [SerializeField] private Vector3 sunAxis = Vector3.right;

        [SerializeField] [Range(-180f, 180f)] private float sunYawOffset = -90f;

        [Header("Night Sky")] [SerializeField] private bool autoRotateNightSky = true;

        [SerializeField] private float nightSkyRotation;

        [SerializeField] private float nightSkyDegreesPerDay = 360f;

        [Header("Celestial")] [SerializeField] private float sunAngularDiameter = 0.53f;

        [SerializeField] private float moonAngularDiameter = 0.53f;

        [SerializeField] private float sunIntensity = 20f;

        [SerializeField] private float moonIntensity = 0.2f;

        [SerializeField] private float sunMieAngularDiameter = 4f;

        [SerializeField] private float sunMieStrength = 0.25f;

        [SerializeField] private float starDensity = 1f;

        [SerializeField] private float starIntensity = 1f;

        [SerializeField] [Range(0.8f, 0.99999f)]
        private float starThreshold = 0.996f;

        [Header("Atmosphere")] [SerializeField]
        private float planetRadius = 6371000f;

        [SerializeField] private float atmosphereHeight = 80000f;

        [SerializeField] private float airScaleHeight = 8000f;

        [SerializeField] private float aerosolScaleHeight = 1200f;

        [SerializeField] [Range(1f, 12f)] private float turbidity = 2.5f;

        [SerializeField] [Range(0f, 0.999f)] private float mieAnisotropy = 0.76f;

        [SerializeField] private float ozoneStrength = 1f;

        [Header("Exposure")] [SerializeField] private float dayExposure = 12f;

        [SerializeField] private float nightExposure = 1.2f;

        [SerializeField] private float exposureTransitionSharpness = 3f;

        [Header("Clouds")] [SerializeField] private bool useClouds = true;

        [SerializeField] [Range(0f, 1f)] private float cloudCoverage = 0.48f;

        [SerializeField] [Range(0.001f, 0.5f)] private float cloudSoftness = 0.06f;

        [SerializeField] private float cloudScale = 1.2f;

        [SerializeField] private float cloudDetailScale = 3f;

        [SerializeField] private Vector2 cloudSpeed = new(0.004f, 0.0015f);

        [SerializeField] private float cloudHeightFade = 3f;

        [SerializeField] private float cloudAbsorption = 0.55f;

        [SerializeField] private float cloudForwardScattering = 0.35f;

        [SerializeField] private float cloudAmbientMinimum = 0.55f;

        [Header("Fog")] [SerializeField] private bool driveFog = true;

        [SerializeField] private float fogDensityDay = 0.00045f;

        [SerializeField] private float fogDensityNight = 0.00008f;

        [SerializeField] private float fogDensityTurbidityMultiplier = 0.00015f;

        [Header("Retro")] [SerializeField] private float ditherStrength = 0.02f;

        [Header("Environment Updates")] [SerializeField]
        private bool updateDynamicGI;

        [SerializeField] [Min(0.1f)] private float dynamicGIIntervalSeconds = 2f;

        private float dynamicGITimer;

        private Material runtimeSkyboxMaterial;

        public float TimeOfDay01 => timeOfDay01;

        private void Awake() {
            if (skyboxMaterialTemplate != null) {
                runtimeSkyboxMaterial = new Material(skyboxMaterialTemplate);
                RenderSettings.skybox = runtimeSkyboxMaterial;
            }
        }

        private void Update() {
            UpdateTime();
            UpdateNightSkyRotation();
            ApplyEnvironment();
        }

        public void SetTimeOfDay(float normalizedTime) {
            timeOfDay01 = Mathf.Repeat(normalizedTime, 1f);
        }

        public void SetNightSkyRotation(float rotation) {
            nightSkyRotation = rotation;
        }

        private void UpdateTime() {
            if (!advanceTime || dayLengthInMinutes <= 0.01f) {
                return;
            }

            var secondsPerDay = dayLengthInMinutes * 60f;
            timeOfDay01 = Mathf.Repeat(timeOfDay01 + Time.deltaTime / secondsPerDay, 1f);
        }

        private void UpdateNightSkyRotation() {
            if (!autoRotateNightSky) {
                return;
            }

            nightSkyRotation = Mathf.Repeat(timeOfDay01 * nightSkyDegreesPerDay, 360f);
        }

        private void ApplyEnvironment() {
            if (runtimeSkyboxMaterial == null) {
                return;
            }

            ApplySunRotation();
            ApplySkybox();
            ApplyFog();
            ApplyAmbient();

            if (updateDynamicGI) {
                dynamicGITimer += Time.deltaTime;

                if (dynamicGITimer >= dynamicGIIntervalSeconds) {
                    dynamicGITimer = 0f;
                    DynamicGI.UpdateEnvironment();
                }
            }
        }

        private void ApplySunRotation() {
            if (sunLight == null) {
                return;
            }

            var pitch = timeOfDay01 * 360f - 90f;
            var yaw = Quaternion.AngleAxis(sunYawOffset, Vector3.up);
            var axisRotation = Quaternion.AngleAxis(pitch, sunAxis.normalized);
            sunLight.transform.rotation = yaw * axisRotation;
        }

        private void ApplySkybox() {
            var sunDir = sunLight != null ? -sunLight.transform.forward : Vector3.down;
            var moonDir = -sunDir;

            runtimeSkyboxMaterial.SetVector("_SunDirection", new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));
            runtimeSkyboxMaterial.SetVector("_MoonDirection", new Vector4(moonDir.x, moonDir.y, moonDir.z, 0f));

            runtimeSkyboxMaterial.SetTexture("_MoonTex", moonTexture);
            runtimeSkyboxMaterial.SetTexture("_CloudNoiseTex", cloudNoiseTexture);

            runtimeSkyboxMaterial.SetFloat("_SunAngularDiameter", sunAngularDiameter);
            runtimeSkyboxMaterial.SetFloat("_MoonAngularDiameter", moonAngularDiameter);
            runtimeSkyboxMaterial.SetFloat("_SunIntensity", sunIntensity);
            runtimeSkyboxMaterial.SetFloat("_MoonIntensity", moonIntensity);
            runtimeSkyboxMaterial.SetFloat("_SunMieAngularDiameter", sunMieAngularDiameter);
            runtimeSkyboxMaterial.SetFloat("_SunMieStrength", sunMieStrength);

            runtimeSkyboxMaterial.SetFloat("_PlanetRadius", planetRadius);
            runtimeSkyboxMaterial.SetFloat("_AtmosphereHeight", atmosphereHeight);
            runtimeSkyboxMaterial.SetFloat("_AirScaleHeight", airScaleHeight);
            runtimeSkyboxMaterial.SetFloat("_AerosolScaleHeight", aerosolScaleHeight);
            runtimeSkyboxMaterial.SetFloat("_Turbidity", turbidity);
            runtimeSkyboxMaterial.SetFloat("_MieAnisotropy", mieAnisotropy);
            runtimeSkyboxMaterial.SetFloat("_OzoneStrength", ozoneStrength);

            runtimeSkyboxMaterial.SetFloat("_DayExposure", dayExposure);
            runtimeSkyboxMaterial.SetFloat("_NightExposure", nightExposure);
            runtimeSkyboxMaterial.SetFloat("_ExposureTransitionSharpness", exposureTransitionSharpness);

            runtimeSkyboxMaterial.SetFloat("_NightRotation", nightSkyRotation);
            runtimeSkyboxMaterial.SetFloat("_StarDensity", starDensity);
            runtimeSkyboxMaterial.SetFloat("_StarIntensity", starIntensity);
            runtimeSkyboxMaterial.SetFloat("_StarThreshold", starThreshold);

            runtimeSkyboxMaterial.SetFloat("_CloudCoverage", cloudCoverage);
            runtimeSkyboxMaterial.SetFloat("_CloudSoftness", cloudSoftness);
            runtimeSkyboxMaterial.SetFloat("_CloudScale", cloudScale);
            runtimeSkyboxMaterial.SetFloat("_CloudDetailScale", cloudDetailScale);
            runtimeSkyboxMaterial.SetVector("_CloudSpeed", new Vector4(cloudSpeed.x, cloudSpeed.y, 0f, 0f));
            runtimeSkyboxMaterial.SetFloat("_CloudHeightFade", cloudHeightFade);
            runtimeSkyboxMaterial.SetFloat("_CloudAbsorption", cloudAbsorption);
            runtimeSkyboxMaterial.SetFloat("_CloudForwardScattering", cloudForwardScattering);
            runtimeSkyboxMaterial.SetFloat("_CloudAmbientMinimum", cloudAmbientMinimum);

            runtimeSkyboxMaterial.SetFloat("_DitherStrength", ditherStrength);

            if (useClouds) {
                runtimeSkyboxMaterial.EnableKeyword("_USE_CLOUDS");
            } else {
                runtimeSkyboxMaterial.DisableKeyword("_USE_CLOUDS");
            }
        }

        private void ApplyFog() {
            if (!driveFog) {
                return;
            }

            var sunDir = sunLight != null ? -sunLight.transform.forward : Vector3.down;
            var sunHeight01 = Mathf.Clamp01(sunDir.y * 0.5f + 0.5f);
            var twilight = Mathf.Clamp01(1f - Mathf.Abs(sunDir.y) * 4f);
            var turbidity01 = Mathf.InverseLerp(1f, 12f, turbidity);

            var zenithDay = new Color(0.20f, 0.42f, 0.86f);
            var zenithNight = new Color(0.015f, 0.025f, 0.05f);
            var horizonDay = new Color(0.74f, 0.84f, 0.95f);
            var horizonTwilight = new Color(0.98f, 0.42f, 0.12f);
            var horizonNight = new Color(0.03f, 0.04f, 0.07f);

            var zenith = Color.Lerp(zenithNight, zenithDay, sunHeight01);
            var horizon = Color.Lerp(horizonNight, horizonDay, sunHeight01);
            horizon = Color.Lerp(horizon, horizonTwilight, twilight * Mathf.Lerp(0.4f, 1f, turbidity01));

            var fogColor = Color.Lerp(zenith, horizon, 0.72f);
            fogColor *= Mathf.Lerp(0.35f, 1f, sunHeight01);

            var density = Mathf.Lerp(fogDensityNight, fogDensityDay, sunHeight01);
            density += turbidity01 * fogDensityTurbidityMultiplier;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = density;
        }

        private void ApplyAmbient() {
            var sunDir = sunLight != null ? -sunLight.transform.forward : Vector3.down;
            var sunHeight01 = Mathf.Clamp01(sunDir.y * 0.5f + 0.5f);
            var twilight = Mathf.Clamp01(1f - Mathf.Abs(sunDir.y) * 4f);

            var sky = Color.Lerp(new Color(0.02f, 0.03f, 0.06f), new Color(0.22f, 0.40f, 0.78f), sunHeight01);
            var equator = Color.Lerp(new Color(0.03f, 0.04f, 0.06f), new Color(0.68f, 0.76f, 0.88f), sunHeight01);
            equator = Color.Lerp(equator, new Color(0.90f, 0.38f, 0.14f), twilight * 0.65f);
            var ground = Color.Lerp(new Color(0.01f, 0.01f, 0.015f), new Color(0.17f, 0.16f, 0.15f), sunHeight01);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
        }
    }
}