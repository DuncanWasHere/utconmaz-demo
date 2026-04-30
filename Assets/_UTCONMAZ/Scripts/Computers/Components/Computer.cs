using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using Utconmaz.Core;

namespace Utconmaz.Computers {
    [RequireComponent(typeof(Interactable))]
    [RequireComponent(typeof(Health))]
    public sealed class Computer : MonoBehaviour {
        [Header("Asset")]
        [Tooltip("Computer device asset this computer provides an interface for.")]
        public ComputerDevice computerDevice;

        [Header("Startup")]
        [Tooltip("Whether this computer should power on automatically when its runtime state is first created.")]
        public bool startOnAwake = true;

        [Header("Audio Clips")]
        [Tooltip("One-shot played while the computer is powering on.")]
        public AudioClip bootAmbientClip;

        [Tooltip("Loop played shortly after power-on.")]
        public AudioClip ambientLoopClip;

        [Tooltip("One-shot played immediately before the operating system loading stage begins.")]
        public AudioClip biosBeepClip;

        [Tooltip("One-shot played when boot completes.")]
        public AudioClip bootCompleteClip;

        [Tooltip("One-shot played for UI click sounds.")]
        public AudioClip clickClip;

        [Header("Random One-Shot Layer")]
        [Tooltip("Audio Random Container started once after startup and stopped on power-off.")]
        public AudioResource randomBurstContainer;

        public ComputerDeviceState DeviceState { get; private set; }

        public bool Initialized => DeviceState != null;
        public bool HardwareDestroyed => DeviceState != null && DeviceState.HardwareDestroyed;

        private readonly Dictionary<string, List<GameObject>> runtimeAudioObjectsByOwner = new();

        private Health health;
        private bool hardwareFailureApplied;
        private AudioSource ambientAudioSource;
        private AudioSource oneShotAudioSource;
        private AudioSource clickAudioSource;
        private AudioMixerGroup runtimeAudioMixerGroup;
        private Coroutine ambientTransitionRoutine;
        private bool powerStateSubscribed;

        public event Action InitializedStateReady;
        public event Action PoweredOn;
        public event Action PoweredOff;
        public event Action BootCompleted;
        public event Action LoginSucceeded;
        public event Action LoginCancelled;

        private void Awake() {
            health = GetComponent<Health>();
            BindAudioSources();
        }

        private void Update() {
            if (hardwareFailureApplied || health.CurrentHealth > 0f) {
                return;
            }

            DestroyHardware();
        }

        private void OnEnable() {
            if (!TryInitializeRuntimeState()) {
                return;
            }

            SyncRuntimeToPowerState();
        }

        private void OnDisable() {
            UnbindDeviceState();
        }

        private void OnDestroy() {
            UnbindDeviceState();
            StopComputerAudio();
            StopAllRuntimeAudio();
        }

        private bool TryInitializeRuntimeState() {
            if (!InitializeComputerDevice()) {
                return false;
            }

            if (!powerStateSubscribed) {
                DeviceState.PowerStateChanged += OnPowerStateChanged;
                powerStateSubscribed = true;
            }

            InitializedStateReady?.Invoke();

            if (!DeviceState.PoweredOn && startOnAwake) {
                DeviceState.PowerOn();
            }

            return true;
        }

        private void UnbindDeviceState() {
            if (!powerStateSubscribed || DeviceState == null) {
                return;
            }

            DeviceState.PowerStateChanged -= OnPowerStateChanged;
            powerStateSubscribed = false;
        }

        private void SyncRuntimeToPowerState() {
            if (DeviceState == null) {
                return;
            }

            if (DeviceState.PoweredOn) {
                ApplyPoweredOnState();
                return;
            }

            ApplyPoweredOffState();
        }

        private void OnPowerStateChanged(bool poweredOn) {
            if (poweredOn) {
                ApplyPoweredOnState();
                return;
            }

            ApplyPoweredOffState();
        }

        public void PowerOn() {
            if (!TryInitializeRuntimeState()) {
                Debug.LogError("Computer: Failed to initialize runtime device state before power-on.", this);
                return;
            }

            if (DeviceState.HardwareDestroyed) {
                return;
            }

            if (DeviceState.PoweredOn) {
                return;
            }

            DeviceState.PowerOn();
        }

        public void PowerOff() {
            if (DeviceState == null || !DeviceState.PoweredOn) {
                return;
            }

            DeviceState.PowerOff();
        }

        public void OnBootComplete() {
            StartRandomBurstContainer();
            BootCompleted?.Invoke();
        }

        public void OnLoginSucceeded() {
            SessionState session = DeviceState.ActiveSession;
            WindowsVoice.speak("Welcome user " + session.UserName);
            LoginSucceeded?.Invoke();
        }

        public void OnLoginCancelled() {
            LoginCancelled?.Invoke();
        }

        public AudioSource PlayRuntimeAudio(
            AudioClip clip,
            string ownerId,
            bool loop,
            float volume = 1f,
            float spatialBlend = 1f
        ) {
            if (clip == null) {
                Debug.LogError("Computer: Cannot play a null runtime audio clip.", this);
                return null;
            }

            if (string.IsNullOrWhiteSpace(ownerId)) {
                ownerId = "runtime";
            }

            CleanupDestroyedRuntimeAudio();

            GameObject audioObject = new GameObject("Runtime Audio - " + ownerId);
            audioObject.transform.SetParent(transform, false);
            audioObject.transform.localPosition = Vector3.zero;

            AudioSource audioSource = audioObject.AddComponent<AudioSource>();
            audioSource.clip = clip;
            audioSource.volume = volume;
            audioSource.loop = loop;
            audioSource.spatialBlend = spatialBlend;
            audioSource.playOnAwake = false;
            audioSource.outputAudioMixerGroup = runtimeAudioMixerGroup;
            audioSource.Play();

            if (!runtimeAudioObjectsByOwner.TryGetValue(ownerId, out List<GameObject> ownedAudioObjects)) {
                ownedAudioObjects = new List<GameObject>();
                runtimeAudioObjectsByOwner.Add(ownerId, ownedAudioObjects);
            }

            ownedAudioObjects.Add(audioObject);

            if (!loop) {
                Destroy(audioObject, clip.length);
            }

            return audioSource;
        }

        public void StopRuntimeAudio(string ownerId) {
            if (string.IsNullOrWhiteSpace(ownerId)) {
                return;
            }

            CleanupDestroyedRuntimeAudio();

            if (!runtimeAudioObjectsByOwner.TryGetValue(ownerId, out List<GameObject> ownedAudioObjects)) {
                return;
            }

            for (int i = ownedAudioObjects.Count - 1; i >= 0; i--) {
                GameObject audioObject = ownedAudioObjects[i];
                if (audioObject == null) {
                    continue;
                }

                Destroy(audioObject);
            }

            runtimeAudioObjectsByOwner.Remove(ownerId);
        }

        public void StopAllRuntimeAudio() {
            foreach (KeyValuePair<string, List<GameObject>> pair in runtimeAudioObjectsByOwner) {
                List<GameObject> ownedAudioObjects = pair.Value;
                if (ownedAudioObjects == null) {
                    continue;
                }

                for (int i = ownedAudioObjects.Count - 1; i >= 0; i--) {
                    GameObject audioObject = ownedAudioObjects[i];
                    if (audioObject == null) {
                        continue;
                    }

                    Destroy(audioObject);
                }
            }

            runtimeAudioObjectsByOwner.Clear();
        }

        private void CleanupDestroyedRuntimeAudio() {
            List<string> emptyOwners = null;

            foreach (KeyValuePair<string, List<GameObject>> pair in runtimeAudioObjectsByOwner) {
                List<GameObject> ownedAudioObjects = pair.Value;
                if (ownedAudioObjects == null) {
                    if (emptyOwners == null) {
                        emptyOwners = new List<string>();
                    }

                    emptyOwners.Add(pair.Key);
                    continue;
                }

                for (int i = ownedAudioObjects.Count - 1; i >= 0; i--) {
                    if (ownedAudioObjects[i] == null) {
                        ownedAudioObjects.RemoveAt(i);
                    }
                }

                if (ownedAudioObjects.Count > 0) {
                    continue;
                }

                if (emptyOwners == null) {
                    emptyOwners = new List<string>();
                }

                emptyOwners.Add(pair.Key);
            }

            if (emptyOwners == null) {
                return;
            }

            for (int i = 0; i < emptyOwners.Count; i++) {
                runtimeAudioObjectsByOwner.Remove(emptyOwners[i]);
            }
        }

        private bool InitializeComputerDevice() {
            if (DeviceState != null) {
                return true;
            }

            if (computerDevice == null || !ComputerWorldState.IsInitialized) {
                return false;
            }

            ComputerWorldState computerWorld = ComputerWorldState.Instance;
            if (computerWorld == null) {
                return false;
            }

            DeviceState = computerWorld.GetComputerDeviceById(computerDevice.name);
            if (DeviceState != null) {
                return true;
            }

            DeviceState = CreateComputerDeviceState();
            computerWorld.AddComputerDevice(DeviceState);
            return true;
        }

        private ComputerDeviceState CreateComputerDeviceState() {
            ComputerDeviceState localDeviceState = new ComputerDeviceState(
                computerDevice.name,
                computerDevice,
                computerDevice.hostName,
                computerDevice.onlineByDefault,
                computerDevice.forwardingEnabled
            );

            return localDeviceState;
        }

        public void PlayBiosBeep() {
            if (biosBeepClip == null) {
                return;
            }

            oneShotAudioSource.PlayOneShot(biosBeepClip);
        }

        public void PlayClickAudio() {
            if (clickClip == null) {
                return;
            }

            clickAudioSource.PlayOneShot(clickClip);
        }

        private void BindAudioSources() {
            AudioSource[] audioSources = GetComponents<AudioSource>();

            if (audioSources.Length < 3) {
                InvalidOperationException exception = new InvalidOperationException(
                    "Computer '" + name + "' requires 3 AudioSource components on the same object. " +
                    "Source 1 is ambient, source 2 is one-shot UI, and source 3 is click audio."
                );
                Debug.LogException(exception, this);
                throw exception;
            }

            ambientAudioSource = audioSources[0];
            oneShotAudioSource = audioSources[1];
            clickAudioSource = audioSources[2];
            runtimeAudioMixerGroup = ambientAudioSource.outputAudioMixerGroup;
        }

        private void ApplyPoweredOnState() {
            PlayBootAudio();
            PoweredOn?.Invoke();
        }

        private void ApplyPoweredOffState() {
            StopComputerAudio();
            StopAllRuntimeAudio();
            PoweredOff?.Invoke();
        }

        private void PlayBootAudio() {
            oneShotAudioSource.clip = bootAmbientClip;

            if (bootAmbientClip != null) {
                oneShotAudioSource.Play();
            }

            ambientTransitionRoutine = StartCoroutine(BeginAmbientLoopAfterStartupDelay());
        }

        private IEnumerator BeginAmbientLoopAfterStartupDelay() {
            yield return new WaitForSeconds(2.35f);

            PlayAmbientLoop();
            ambientTransitionRoutine = null;
        }

        private void PlayAmbientLoop() {
            ambientAudioSource.Stop();
            ambientAudioSource.clip = ambientLoopClip;

            if (ambientLoopClip != null) {
                ambientAudioSource.Play();
            }
        }

        private void StartRandomBurstContainer() {
            if (randomBurstContainer == null) {
                return;
            }

            oneShotAudioSource.Stop();
            oneShotAudioSource.clip = null;
            oneShotAudioSource.resource = randomBurstContainer;
            oneShotAudioSource.Play();
        }

        public void PlayBootCompleteAudio() {
            if (bootCompleteClip != null) {
                oneShotAudioSource.PlayOneShot(bootCompleteClip);
            }
        }

        private void StopComputerAudio() {
            CancelAudioRoutines();

            ambientAudioSource.Stop();

            oneShotAudioSource.Stop();
            oneShotAudioSource.resource = null;

            clickAudioSource.Stop();
        }

        private void CancelAudioRoutines() {
            if (ambientTransitionRoutine != null) {
                StopCoroutine(ambientTransitionRoutine);
                ambientTransitionRoutine = null;
            }
        }

        public void DestroyHardware() {
            if (hardwareFailureApplied) {
                return;
            }

            if (!TryInitializeRuntimeState()) {
                Debug.LogError("Computer: Failed to initialize runtime device state before hardware destruction.",
                    this);
                return;
            }

            hardwareFailureApplied = true;
            DeviceState.DestroyHardware();
            StopComputerAudio();
            StopAllRuntimeAudio();
        }
    }
}
