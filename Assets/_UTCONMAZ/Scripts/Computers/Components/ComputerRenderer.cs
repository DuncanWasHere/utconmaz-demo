using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Utconmaz.Core;

namespace Utconmaz.Computers {
    [RequireComponent(typeof(Computer))]
    [RequireComponent(typeof(ComputerInteractable))]
    [RequireComponent(typeof(UIDocument))]
    public sealed class ComputerRenderer : MonoBehaviour {
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
        private static readonly int CollapseXId = Shader.PropertyToID("_CollapseX");
        private static readonly int CollapseYId = Shader.PropertyToID("_CollapseY");
        private static readonly int CollapseFeatherId = Shader.PropertyToID("_CollapseFeather");

        [Header("UI Document")]
        [Tooltip("Single UIDocument used for every computer screen.")]
        public UIDocument document;

        [Header("Monitor Output")]
        [Tooltip("Renderer for the in-world monitor screen mesh.")]
        public Renderer screenRenderer;

        [Tooltip("Collider used for monitor input raycasts.")]
        public Collider monitorCollider;

        [Tooltip("Material template used for the monitor screen.")]
        public Material screenMaterialTemplate;

        [Tooltip("Texture property used by the monitor material for the screen image.")]
        public string screenTextureProperty = "_BaseMap";

        [Tooltip("Panel settings template used for this computer's runtime UI panel.")]
        public PanelSettings panelSettingsTemplate;

        [Tooltip("Optional theme override applied to the runtime panel settings.")]
        public ThemeStyleSheet themeOverride;

        [Tooltip("Width of the runtime render texture in pixels.")]
        public int renderTextureWidth = 640;

        [Tooltip("Height of the runtime render texture in pixels.")]
        public int renderTextureHeight = 480;

        [Tooltip("Depth buffer bits for the runtime render texture.")]
        public int renderTextureDepth = 16;

        [Tooltip("Whether the runtime render texture should use point filtering.")]
        public bool pointFilter = true;

        [Tooltip("Maximum visible monitor refresh rate in frames per second. Set to 0 or lower to disable the cap.")]
        public int maxOutputFps = 40;

        [Header("Monitor Input")]
        [Tooltip("Optional camera used for monitor input raycasts. If not assigned, Camera.main is used.")]
        public Camera inputCamera;

        [Tooltip("Maximum distance used for monitor input raycasts in world units.")]
        public float inputRaycastDistance = 100f;

        [Tooltip("Whether to flip the incoming screen Y coordinate before raycasting.")]
        public bool flipScreenY = true;

        [Tooltip("Whether to flip the monitor UV vertically before converting to panel space.")]
        public bool flipPanelY = true;

        [Header("Screen Power")]
        [Tooltip("How long to wait before starting the power-on effect in seconds.")]
        public float startupDelay = 0.15f;

        [Tooltip("How many frames to wait before starting the power-on effect.")]
        public int startupFrames = 3;

        [Tooltip("Duration of the power-on effect in seconds.")]
        public float powerOnDuration = 0.55f;

        [Tooltip("Duration of the power-off effect in seconds.")]
        public float powerOffDuration = 0.32f;

        [Tooltip("Brightness multiplier used during the power-on effect.")]
        public float powerOnFlash = 2.5f;

        [Tooltip("Brightness multiplier used during the power-off effect.")]
        public float powerOffFlash = 2.5f;

        [Tooltip("Collapse feather value used by the screen material.")]
        public float collapseFeather = 0.02f;

        [Header("Screen Damage")] [Tooltip("Radius of each screen damage mark in screen UV space.")]
        public float screenDamageRadius = 0.16f;

        [Tooltip("Strength of each screen damage mark.")]
        public float screenDamageStrength = 1f;

        [Tooltip("Distance used to re-raycast monitor impacts back into the monitor collider for UV lookup.")]
        public float screenDamageUvRayDistance = 0.12f;

        private Computer computer;
        private ComputerInteractable computerInteractable;
        private float nextDisplayRefreshTime;
        private Coroutine powerRoutine;
        
        private readonly Vector4[] screenDamagePoints = new Vector4[4];
        private int screenDamageCount;
        private int nextScreenDamageIndex;
        private bool displayDestroyed;
        
        public bool DisplayDestroyed => displayDestroyed;
        
        public RenderTexture RuntimeRenderTexture { get; private set; }
        public RenderTexture DisplayRenderTexture { get; private set; }
        public PanelSettings RuntimePanelSettings { get; private set; }
        public Material RuntimeScreenMaterial { get; private set; }

        public Collider MonitorCollider => monitorCollider;

        private static readonly int DamageCountId = Shader.PropertyToID("_DamageCount");
        private static readonly int DamageGlobalId = Shader.PropertyToID("_DamageGlobal");
        private static readonly int Damage0Id = Shader.PropertyToID("_Damage0");
        private static readonly int Damage1Id = Shader.PropertyToID("_Damage1");
        private static readonly int Damage2Id = Shader.PropertyToID("_Damage2");
        private static readonly int Damage3Id = Shader.PropertyToID("_Damage3");

        private void Awake() {
            computer = GetComponent<Computer>();
            computerInteractable = GetComponent<ComputerInteractable>();
            document = document ? document : GetComponent<UIDocument>();

            document.enabled = false;
            document.visualTreeAsset = null;

            RuntimeRenderTexture = new RenderTexture(renderTextureWidth, renderTextureHeight, renderTextureDepth,
                RenderTextureFormat.ARGB32);
            RuntimeRenderTexture.name = name + "_ComputerScreenRuntimeRT";
            RuntimeRenderTexture.filterMode = pointFilter ? FilterMode.Point : FilterMode.Bilinear;
            RuntimeRenderTexture.wrapMode = TextureWrapMode.Clamp;
            RuntimeRenderTexture.Create();

            DisplayRenderTexture = new RenderTexture(renderTextureWidth, renderTextureHeight, 0,
                RenderTextureFormat.ARGB32);
            DisplayRenderTexture.name = name + "_ComputerScreenDisplayRT";
            DisplayRenderTexture.filterMode = pointFilter ? FilterMode.Point : FilterMode.Bilinear;
            DisplayRenderTexture.wrapMode = TextureWrapMode.Clamp;
            DisplayRenderTexture.Create();

            RuntimePanelSettings = Instantiate(panelSettingsTemplate);
            RuntimePanelSettings.name = panelSettingsTemplate.name + " (Runtime)";
            RuntimePanelSettings.targetTexture = RuntimeRenderTexture;
            RuntimePanelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
            RuntimePanelSettings.scale = 1f;
            RuntimePanelSettings.SetScreenToPanelSpaceFunction(ScreenToPanelSpace);

            if (themeOverride != null) {
                RuntimePanelSettings.themeStyleSheet = themeOverride;
            }

            RuntimeScreenMaterial = new Material(screenMaterialTemplate);
            RuntimeScreenMaterial.name = screenMaterialTemplate.name + " (Runtime)";
            RuntimeScreenMaterial.SetTexture(screenTextureProperty, DisplayRenderTexture);
            RuntimeScreenMaterial.SetFloat(IntensityId, 1f);
            RuntimeScreenMaterial.SetFloat(BrightnessId, 1f);
            RuntimeScreenMaterial.SetFloat(CollapseXId, 0f);
            RuntimeScreenMaterial.SetFloat(CollapseYId, 0f);
            RuntimeScreenMaterial.SetFloat(CollapseFeatherId, collapseFeather);

            ApplyScreenDamageProperties();
            
            screenRenderer.material = RuntimeScreenMaterial;
            document.panelSettings = RuntimePanelSettings;
            
            ForceDisplayRefresh();
        }

        private void Update() {
            if (!displayDestroyed) {
                RefreshDisplayTexture();
            }

            if (displayDestroyed || !computer.Initialized || !computer.DeviceState.PoweredOn ||
                !computerInteractable.IsInUse ||
                !document.enabled) {
                return;
            }

            Mouse mouse = Mouse.current;

            if (mouse == null) {
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame && IsPointerOverMonitor(mouse.position.ReadValue())) {
                computer.PlayClickAudio();
            }
        }

        private void OnEnable() {
            computer.PoweredOn += HandlePoweredOn;
            computer.PoweredOff += HandlePoweredOff;
            computer.BootCompleted += HandleBootCompleted;
            computer.LoginSucceeded += HandleLoginSucceeded;
            computer.LoginCancelled += HandleLoginCancelled;
            GameplayEvents.Subscribe<HitEvent>(HandleHit);
        }

        private void OnDisable() {
            computer.PoweredOn -= HandlePoweredOn;
            computer.PoweredOff -= HandlePoweredOff;
            computer.BootCompleted -= HandleBootCompleted;
            computer.LoginSucceeded -= HandleLoginSucceeded;
            computer.LoginCancelled -= HandleLoginCancelled;
            GameplayEvents.Unsubscribe<HitEvent>(HandleHit);
        }

        private void OnDestroy() {
            if (powerRoutine != null) {
                StopCoroutine(powerRoutine);
                powerRoutine = null;
            }

            if (RuntimePanelSettings != null) {
                RuntimePanelSettings.SetScreenToPanelSpaceFunction(null);
            }

            DestroyOutput();
        }

        private void HandlePoweredOn() {
            if (displayDestroyed) {
                document.enabled = false;
                document.visualTreeAsset = null;
                SetDisplayDestroyedInstant();
                return;
            }

            document.panelSettings = RuntimePanelSettings;

            BeginPowerOnSequence(() => {
                if (computer.Initialized && computer.DeviceState.PoweredOn && !displayDestroyed) {
                    document.enabled = true;
                    ForceDisplayRefresh();
                    OpenBootScreen();
                }
            });
        }

        private void HandlePoweredOff() {
            DisableAllScreens();

            if (displayDestroyed) {
                document.enabled = false;
                document.visualTreeAsset = null;
                SetDisplayDestroyedInstant();
                return;
            }

            BeginPowerOffSequence(() => {
                document.enabled = false;
                document.visualTreeAsset = null;
                ForceDisplayRefresh();
            });
        }

        private void HandleBootCompleted() {
            if (!computer.Initialized || !computer.DeviceState.PoweredOn || displayDestroyed) {
                return;
            }

            OpenLoginScreen();
            ForceDisplayRefresh();
        }

        private void HandleLoginSucceeded() {
            if (!computer.Initialized || !computer.DeviceState.PoweredOn || displayDestroyed) {
                return;
            }

            OpenDesktopScreen();
            ForceDisplayRefresh();
        }

        private void HandleLoginCancelled() { }

        public void DestroyOutput() {
            if (RuntimePanelSettings != null) {
                Destroy(RuntimePanelSettings);
                RuntimePanelSettings = null;
            }

            if (RuntimeRenderTexture != null) {
                RuntimeRenderTexture.Release();
                Destroy(RuntimeRenderTexture);
                RuntimeRenderTexture = null;
            }

            if (DisplayRenderTexture != null) {
                DisplayRenderTexture.Release();
                Destroy(DisplayRenderTexture);
                DisplayRenderTexture = null;
            }

            if (RuntimeScreenMaterial != null) {
                Destroy(RuntimeScreenMaterial);
                RuntimeScreenMaterial = null;
            }
        }

        public IPanel GetRuntimePanel() {
            return document.rootVisualElement.panel;
        }

        public void BeginPowerOnSequence(Action onComplete = null) {
            if (displayDestroyed) {
                SetDisplayDestroyedInstant();
                return;
            }

            if (powerRoutine != null) {
                StopCoroutine(powerRoutine);
            }

            powerRoutine = StartCoroutine(PowerOnSequenceRoutine(onComplete));
        }

        public void BeginPowerOffSequence(Action onComplete = null) {
            if (displayDestroyed) {
                SetDisplayDestroyedInstant();
                onComplete?.Invoke();
                return;
            }

            if (powerRoutine != null) {
                StopCoroutine(powerRoutine);
            }

            powerRoutine = StartCoroutine(PowerOffSequenceRoutine(onComplete));
        }

        public void SetPoweredOffInstant() {
            RuntimeScreenMaterial.SetFloat(IntensityId, 1f);
            RuntimeScreenMaterial.SetFloat(BrightnessId, 2f);
            RuntimeScreenMaterial.SetFloat(CollapseXId, 1f);
            RuntimeScreenMaterial.SetFloat(CollapseYId, 1f);
            RuntimeScreenMaterial.SetFloat(CollapseFeatherId, collapseFeather);
        }

        private void OpenBootScreen() {
            GetComponent<BootMenuController>().enabled = true;
        }

        private void OpenLoginScreen() {
            GetComponent<LoginMenuController>().enabled = true;
        }

        private void OpenDesktopScreen() {
            GetComponent<DesktopMenuController>().enabled = true;
        }

        private void DisableAllScreens() {
            GetComponent<BootMenuController>().enabled = false;
            GetComponent<LoginMenuController>().enabled = false;
            GetComponent<DesktopMenuController>().enabled = false;
        }

        private void RefreshDisplayTexture() {
            if (RuntimeRenderTexture == null || DisplayRenderTexture == null) {
                return;
            }

            if (maxOutputFps <= 0) {
                Graphics.Blit(RuntimeRenderTexture, DisplayRenderTexture);
                return;
            }

            if (Time.unscaledTime < nextDisplayRefreshTime) {
                return;
            }

            Graphics.Blit(RuntimeRenderTexture, DisplayRenderTexture);
            nextDisplayRefreshTime = Time.unscaledTime + 1f / maxOutputFps;
        }

        private void ForceDisplayRefresh() {
            if (RuntimeRenderTexture == null || DisplayRenderTexture == null) {
                return;
            }

            Graphics.Blit(RuntimeRenderTexture, DisplayRenderTexture);
            nextDisplayRefreshTime = Time.unscaledTime + (maxOutputFps > 0 ? 1f / maxOutputFps : 0f);
        }

        private IEnumerator PowerOnSequenceRoutine(Action onComplete) {
            SetPoweredOffInstant();
            ForceDisplayRefresh();

            for (int i = 0; i < startupFrames; i++) {
                yield return null;
            }

            if (startupDelay > 0f) {
                yield return new WaitForSecondsRealtime(startupDelay);
            }

            yield return PowerOnEffectRoutine();

            powerRoutine = null;
            onComplete?.Invoke();
        }

        private IEnumerator PowerOffSequenceRoutine(Action onComplete) {
            yield return PowerOffEffectRoutine();
            SetPoweredOffInstant();
            ForceDisplayRefresh();

            powerRoutine = null;
            onComplete?.Invoke();
        }

        private IEnumerator PowerOnEffectRoutine() {
            RuntimeScreenMaterial.SetFloat(IntensityId, 1f);
            RuntimeScreenMaterial.SetFloat(CollapseXId, 1f);
            RuntimeScreenMaterial.SetFloat(CollapseYId, 1f);
            RuntimeScreenMaterial.SetFloat(CollapseFeatherId, collapseFeather);
            RuntimeScreenMaterial.SetFloat(BrightnessId, powerOnFlash);

            float time = 0f;

            while (time < powerOnDuration) {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / powerOnDuration);

                if (t < 0.18f) {
                    float p = t / 0.18f;
                    RuntimeScreenMaterial.SetFloat(CollapseXId, Mathf.Lerp(1f, 0.78f, p));
                    RuntimeScreenMaterial.SetFloat(CollapseYId, 1f);
                    RuntimeScreenMaterial.SetFloat(BrightnessId, Mathf.Lerp(powerOnFlash, 3f, p));
                } else if (t < 0.5f) {
                    float p = Mathf.InverseLerp(0.18f, 0.5f, t);
                    RuntimeScreenMaterial.SetFloat(CollapseXId, Mathf.Lerp(0.78f, 0f, p));
                    RuntimeScreenMaterial.SetFloat(CollapseYId, 1f);
                    RuntimeScreenMaterial.SetFloat(BrightnessId, Mathf.Lerp(3f, 2.2f, p));
                } else {
                    float p = Mathf.InverseLerp(0.5f, 1f, t);
                    RuntimeScreenMaterial.SetFloat(CollapseXId, 0f);
                    RuntimeScreenMaterial.SetFloat(CollapseYId, Mathf.Lerp(1f, 0f, p));
                    RuntimeScreenMaterial.SetFloat(BrightnessId, Mathf.Lerp(2.2f, 1f, p));
                }

                yield return null;
            }

            RuntimeScreenMaterial.SetFloat(CollapseXId, 0f);
            RuntimeScreenMaterial.SetFloat(CollapseYId, 0f);
            RuntimeScreenMaterial.SetFloat(BrightnessId, 1f);
        }

        private IEnumerator PowerOffEffectRoutine() {
            RuntimeScreenMaterial.SetFloat(IntensityId, 1f);
            RuntimeScreenMaterial.SetFloat(CollapseXId, 0f);
            RuntimeScreenMaterial.SetFloat(CollapseYId, 0f);
            RuntimeScreenMaterial.SetFloat(CollapseFeatherId, collapseFeather);
            RuntimeScreenMaterial.SetFloat(BrightnessId, 1f);

            float time = 0f;

            while (time < powerOffDuration) {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / powerOffDuration);

                if (t < 0.42f) {
                    float p = t / 0.42f;
                    RuntimeScreenMaterial.SetFloat(CollapseXId, 0f);
                    RuntimeScreenMaterial.SetFloat(CollapseYId, Mathf.Lerp(0f, 1f, p));
                    RuntimeScreenMaterial.SetFloat(BrightnessId, Mathf.Lerp(1f, 2f, p));
                } else if (t < 0.78f) {
                    float p = Mathf.InverseLerp(0.42f, 0.78f, t);
                    RuntimeScreenMaterial.SetFloat(CollapseXId, Mathf.Lerp(0f, 0.78f, p));
                    RuntimeScreenMaterial.SetFloat(CollapseYId, 1f);
                    RuntimeScreenMaterial.SetFloat(BrightnessId, Mathf.Lerp(2f, powerOffFlash, p));
                } else {
                    float p = Mathf.InverseLerp(0.78f, 1f, t);
                    RuntimeScreenMaterial.SetFloat(CollapseXId, Mathf.Lerp(0.78f, 1f, p));
                    RuntimeScreenMaterial.SetFloat(CollapseYId, 1f);
                    RuntimeScreenMaterial.SetFloat(BrightnessId, Mathf.Lerp(powerOffFlash, 3.2f, p));
                }

                yield return null;
            }
        }

        private bool IsPointerOverMonitor(Vector2 screenPosition) {
            Camera rayCamera = inputCamera ? inputCamera : Camera.main;

            if (rayCamera == null) {
                Debug.LogError($"[{nameof(ComputerRenderer)}] No input camera found on '{name}'.", this);
                return false;
            }

            Vector2 rayScreenPosition = screenPosition;

            if (flipScreenY) {
                rayScreenPosition.y = Screen.height - rayScreenPosition.y;
            }

            Ray ray = rayCamera.ScreenPointToRay(rayScreenPosition);
            return monitorCollider.Raycast(ray, out _, inputRaycastDistance);
        }

        private Vector2 ScreenToPanelSpace(Vector2 screenPosition) {
            if (!computer.Initialized || !computer.DeviceState.PoweredOn || !computerInteractable.IsInUse ||
                !document.enabled || RuntimeRenderTexture == null) {
                return new Vector2(float.NaN, float.NaN);
            }

            Camera rayCamera = inputCamera ? inputCamera : Camera.main;

            if (rayCamera == null) {
                Debug.LogError($"[{nameof(ComputerRenderer)}] No input camera found on '{name}'.", this);
                return new Vector2(float.NaN, float.NaN);
            }

            Vector2 rayScreenPosition = screenPosition;

            if (flipScreenY) {
                rayScreenPosition.y = Screen.height - rayScreenPosition.y;
            }

            Ray ray = rayCamera.ScreenPointToRay(rayScreenPosition);

            if (!monitorCollider.Raycast(ray, out RaycastHit hit, inputRaycastDistance)) {
                return new Vector2(float.NaN, float.NaN);
            }

            Vector2 uv = hit.textureCoord;

            if (flipPanelY) {
                uv.y = 1f - uv.y;
            }

            Vector2 panelPosition = new Vector2(
                uv.x * RuntimeRenderTexture.width,
                uv.y * RuntimeRenderTexture.height
            );

            return panelPosition;
        }

        private void HandleHit(HitEvent hitEvent) {
            if (monitorCollider == null || hitEvent.collider != monitorCollider) {
                return;
            }

            if (TryGetMonitorHitUv(hitEvent, out Vector2 uv)) {
                AddScreenDamage(uv);
            } else {
                Debug.LogWarning($"[{nameof(ComputerRenderer)}] Screen damage failed because monitor UV could not be resolved on '{name}'.", this);
            }

            DestroyDisplay();
        }

        private void DestroyDisplay() {
            if (displayDestroyed) {
                return;
            }

            displayDestroyed = true;

            if (powerRoutine != null) {
                StopCoroutine(powerRoutine);
                powerRoutine = null;
            }

            DisableAllScreens();

            if (computerInteractable.IsInUse) {
                computerInteractable.StopUseImmediate();
            }

            document.enabled = false;
            document.visualTreeAsset = null;

            SetDisplayDestroyedInstant();
        }

        private void SetDisplayDestroyedInstant() {
            if (RuntimeScreenMaterial == null) {
                return;
            }

            RuntimeScreenMaterial.SetFloat(IntensityId, 1f);
            RuntimeScreenMaterial.SetFloat(BrightnessId, 0f);
            RuntimeScreenMaterial.SetFloat(CollapseXId, 1f);
            RuntimeScreenMaterial.SetFloat(CollapseYId, 1f);
            RuntimeScreenMaterial.SetFloat(CollapseFeatherId, collapseFeather);
            ApplyScreenDamageProperties();
        }

        private bool TryGetMonitorHitUv(HitEvent hitEvent, out Vector2 uv) {
            Ray ray = new(hitEvent.point + hitEvent.normal * screenDamageUvRayDistance * 0.5f, -hitEvent.normal);

            if (!monitorCollider.Raycast(ray, out RaycastHit hit, screenDamageUvRayDistance)) {
                uv = default;
                return false;
            }

            uv = hit.textureCoord;
            return true;
        }

        private void AddScreenDamage(Vector2 uv) {
            screenDamagePoints[nextScreenDamageIndex] = new Vector4(
                uv.x,
                uv.y,
                Mathf.Max(0.001f, screenDamageRadius),
                Mathf.Clamp01(screenDamageStrength)
            );

            nextScreenDamageIndex = (nextScreenDamageIndex + 1) % screenDamagePoints.Length;
            screenDamageCount = Mathf.Min(screenDamageCount + 1, screenDamagePoints.Length);

            ApplyScreenDamageProperties();
        }

        private void ApplyScreenDamageProperties() {
            if (RuntimeScreenMaterial == null) {
                return;
            }

            RuntimeScreenMaterial.SetFloat(DamageCountId, screenDamageCount);
            RuntimeScreenMaterial.SetFloat(DamageGlobalId, screenDamageCount / (float)screenDamagePoints.Length);
            RuntimeScreenMaterial.SetVector(Damage0Id, screenDamagePoints[0]);
            RuntimeScreenMaterial.SetVector(Damage1Id, screenDamagePoints[1]);
            RuntimeScreenMaterial.SetVector(Damage2Id, screenDamagePoints[2]);
            RuntimeScreenMaterial.SetVector(Damage3Id, screenDamagePoints[3]);
        }
    }
}
