using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Utconmaz.Core;
using Utconmaz.Interface;
using Utconmaz.Player;

namespace Utconmaz.Computers {
    [RequireComponent(typeof(Interactable))]
    [RequireComponent(typeof(Computer))]
    public sealed class ComputerInteractable : MonoBehaviour {
        private const string PowerOnInteractionId = "power_on";
        private const string PowerOffInteractionId = "power_off";
        private const string UseInteractionId = "use";

        [Header("Use Camera")]
        [Tooltip("Optional transform the player camera will move to while using the computer.")]
        public Transform useCameraTarget;

        [Tooltip("How long in seconds it takes to move the player camera into and out of computer use mode.")]
        public float useCameraBlendDuration = 0.18f;

        [Tooltip("Field of view in degrees used while the player is using the computer.")]
        public float useFieldOfView = 28f;

        [Tooltip("Action used to stop using the computer.")]
        public InputActionReference stopUsingAction;

        private Computer computer;
        private Camera currentUseCamera;
        private GameObject currentUser;
        private Interactable interactable;
        private Interaction powerOffInteraction;
        private Interaction powerOnInteraction;
        private float previousCameraFieldOfView;
        private Transform previousCameraParent;
        private Vector3 previousCameraPosition;
        private Quaternion previousCameraRotation;
        private Coroutine useCameraRoutine;
        private Interaction useInteraction;

        public bool IsInUse { get; private set; }

        private void Awake() {
            computer = GetComponent<Computer>();
            interactable = GetComponent<Interactable>();

            powerOnInteraction = interactable.GetInteraction(PowerOnInteractionId);
            powerOffInteraction = interactable.GetInteraction(PowerOffInteractionId);
            useInteraction = interactable.GetInteraction(UseInteractionId);
        }

        private void Update() {
            if (!IsInUse) {
                return;
            }

            if (stopUsingAction == null || stopUsingAction.action == null) {
                return;
            }

            if (!stopUsingAction.action.enabled) {
                stopUsingAction.action.Enable();
            }

            if (stopUsingAction.action.WasPressedThisFrame()) {
                StopUse();
            }
        }

        private void OnEnable() {
            computer.InitializedStateReady += HandleComputerInitialized;
            computer.PoweredOn += RefreshInteractionState;
            computer.PoweredOff += HandleComputerPoweredOff;
            computer.LoginCancelled += HandleLoginCancelled;
            GameplayEvents.Subscribe<InteractionPerformedEvent>(OnInteractionPerformed);

            if (computer.Initialized) {
                HandleComputerInitialized();
            }
        }

        private void OnDisable() {
            computer.InitializedStateReady -= HandleComputerInitialized;
            computer.PoweredOn -= RefreshInteractionState;
            computer.PoweredOff -= HandleComputerPoweredOff;
            computer.LoginCancelled -= HandleLoginCancelled;
            GameplayEvents.Unsubscribe<InteractionPerformedEvent>(OnInteractionPerformed);
        }

        private void OnDestroy() {
            if (useCameraRoutine != null) {
                StopCoroutine(useCameraRoutine);
                useCameraRoutine = null;
            }
        }

        public void PowerOn() {
            if (computer.HardwareDestroyed) {
                return;
            }

            computer.PowerOn();
        }

        public void PowerOff() {
            if (IsInUse) {
                StopUseImmediate();
            }

            computer.PowerOff();
        }

        public void BeginUse(GameObject interactor) {
            if (!computer.Initialized || computer.HardwareDestroyed || !computer.DeviceState.PoweredOn || IsInUse) {
                return;
            }

            IsInUse = true;
            currentUser = interactor;
            RefreshInteractionState();

            if (interactor == null || !interactor.CompareTag("Player")) {
                return;
            }

            PlayerController player = interactor.GetComponent<PlayerController>();
            if (player == null) {
                Debug.LogError("ComputerInteractable: Interactor has tag 'Player' but is missing PlayerController.",
                    interactor);
                return;
            }

            MenuManager.Instance.ShowComputerMenu();
            Controls.playerActionMap.Disable();
            Controls.ShowCursor();

            currentUseCamera = Camera.main;

            if (currentUseCamera != null && useCameraTarget != null) {
                if (useCameraRoutine != null) {
                    StopCoroutine(useCameraRoutine);
                }

                CacheCameraState(currentUseCamera);
                useCameraRoutine = StartCoroutine(MoveCameraToUseTargetRoutine(currentUseCamera));
            }
        }

        public void StopUse() {
            if (!IsInUse) {
                return;
            }

            if (currentUser == null) {
                FinishStopUse();
                return;
            }

            if (useCameraRoutine != null) {
                StopCoroutine(useCameraRoutine);
            }

            if (currentUseCamera != null && useCameraTarget != null) {
                useCameraRoutine = StartCoroutine(RestoreCameraFromUseTargetRoutine(currentUseCamera));
            } else {
                FinishStopUse();
            }
        }

        public void StopUseImmediate() {
            if (!IsInUse) {
                return;
            }

            if (useCameraRoutine != null) {
                StopCoroutine(useCameraRoutine);
                useCameraRoutine = null;
            }

            if (currentUser != null && currentUseCamera != null) {
                RestoreCachedCameraState(currentUseCamera);
            }

            FinishStopUse();
        }

        private void HandleComputerInitialized() {
            RefreshInteractionState();
        }

        private void OnInteractionPerformed(InteractionPerformedEvent evt) {
            if (evt.Interactable != interactable) {
                return;
            }

            string interactionId = evt.Interaction.Id;

            if (interactionId == PowerOnInteractionId) {
                PowerOn();
                return;
            }

            if (interactionId == PowerOffInteractionId) {
                PowerOff();
                return;
            }

            if (interactionId == UseInteractionId) {
                BeginUse(evt.Interactor);
            }
        }

        private void HandleComputerPoweredOff() {
            if (IsInUse) {
                StopUseImmediate();
            }

            RefreshInteractionState();
        }

        private void HandleLoginCancelled() {
            StopUse();
        }

        private void RefreshInteractionState() {
            if (interactable == null || computer == null) {
                return;
            }

            bool initialized = computer.Initialized;
            bool destroyed = computer.HardwareDestroyed;
            bool poweredOn = initialized && computer.DeviceState.PoweredOn;

            interactable.enabled = !IsInUse && !destroyed;

            if (powerOnInteraction != null) {
                powerOnInteraction.enabled = initialized && !destroyed && !poweredOn;
            }

            if (powerOffInteraction != null) {
                powerOffInteraction.enabled = initialized && !destroyed && poweredOn;
            }

            if (useInteraction != null) {
                useInteraction.enabled = initialized && !destroyed && poweredOn;
            }
        }

        private void CacheCameraState(Camera cameraToCache) {
            previousCameraParent = cameraToCache.transform.parent;
            previousCameraPosition = cameraToCache.transform.position;
            previousCameraRotation = cameraToCache.transform.rotation;
            previousCameraFieldOfView = cameraToCache.fieldOfView;
        }

        private IEnumerator MoveCameraToUseTargetRoutine(Camera cameraToMove) {
            Vector3 startPosition = cameraToMove.transform.position;
            Quaternion startRotation = cameraToMove.transform.rotation;
            float startFov = cameraToMove.fieldOfView;

            float time = 0f;

            while (time < useCameraBlendDuration) {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / Mathf.Max(0.0001f, useCameraBlendDuration));

                cameraToMove.transform.position = Vector3.Lerp(startPosition, useCameraTarget.position, t);
                cameraToMove.transform.rotation = Quaternion.Slerp(startRotation, useCameraTarget.rotation, t);
                cameraToMove.fieldOfView = Mathf.Lerp(startFov, useFieldOfView, t);

                yield return null;
            }

            cameraToMove.transform.position = useCameraTarget.position;
            cameraToMove.transform.rotation = useCameraTarget.rotation;
            cameraToMove.fieldOfView = useFieldOfView;
            useCameraRoutine = null;
        }

        private IEnumerator RestoreCameraFromUseTargetRoutine(Camera cameraToRestore) {
            Vector3 startPosition = cameraToRestore.transform.position;
            Quaternion startRotation = cameraToRestore.transform.rotation;
            float startFov = cameraToRestore.fieldOfView;

            float time = 0f;

            while (time < useCameraBlendDuration) {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / Mathf.Max(0.0001f, useCameraBlendDuration));

                cameraToRestore.transform.position = Vector3.Lerp(startPosition, previousCameraPosition, t);
                cameraToRestore.transform.rotation = Quaternion.Slerp(startRotation, previousCameraRotation, t);
                cameraToRestore.fieldOfView = Mathf.Lerp(startFov, previousCameraFieldOfView, t);

                yield return null;
            }

            RestoreCachedCameraState(cameraToRestore);
            FinishStopUse();
            useCameraRoutine = null;
        }

        private void RestoreCachedCameraState(Camera cameraToRestore) {
            if (previousCameraParent != null) {
                cameraToRestore.transform.SetParent(previousCameraParent, true);
            }

            cameraToRestore.transform.position = previousCameraPosition;
            cameraToRestore.transform.rotation = previousCameraRotation;
            cameraToRestore.fieldOfView = previousCameraFieldOfView;
        }

        private void FinishStopUse() {
            IsInUse = false;

            if (currentUser != null) {
                PlayerController player = currentUser.GetComponent<PlayerController>();

                if (player != null) {
                    MenuManager.Instance.ShowHudMenu();
                    Controls.playerActionMap.Enable();
                    Controls.HideCursor();
                }
            }

            currentUser = null;
            currentUseCamera = null;
            RefreshInteractionState();
        }
    }
}
