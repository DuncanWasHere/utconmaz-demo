using UnityEngine;
using Utconmaz.Characters;
using Utconmaz.Core;

namespace Utconmaz.Player {
    [RequireComponent(typeof(Actor))]
    [RequireComponent(typeof(ActorMotor))]
    [RequireComponent(typeof(ActorCombatController))]
    [DisallowMultipleComponent]
    public class PlayerController : MonoBehaviour {
        private const float RecoilKickSpeed = 80f;
        private const float RecoilReturnSpeed = 14f;
        private const float RecoilReturnDelay = 0.04f;

        private static readonly int AttackParameter = Animator.StringToHash("Attack");
        private static readonly int AttackSideParameter = Animator.StringToHash("AttackSide");
        private static readonly int WeaponTypeParameter = Animator.StringToHash("WeaponType");
        private static readonly int HolsterParameter = Animator.StringToHash("Holster");
        private static readonly int UnholsterParameter = Animator.StringToHash("Unholster");

        [Header("Toggles")]
        [Tooltip("Whether to hide and lock the cursor on enable.")]
        public bool hideCursorOnEnable = true;

        [Tooltip("Whether interaction is enabled.")]
        public bool interactionEnabled = true;

        [Header("Interaction")]
        [Tooltip("Maximum distance in world units for interactable detection.")]
        public float interactionDistance = 3f;

        [Tooltip("Physics layers considered when searching for interactables.")]
        public LayerMask interactionLayers = ~0;

        [Header("Look")]
        [Tooltip("Horizontal look sensitivity.")]
        public float lookSensitivityX = 0.1f;

        [Tooltip("Vertical look sensitivity.")]
        public float lookSensitivityY = 0.1f;

        [Tooltip("Minimum vertical look angle.")]
        public float minPitch = -85f;

        [Tooltip("Maximum vertical look angle.")]
        public float maxPitch = 85f;

        private Actor actor;
        private ActorMotor actorMotor;
        private ActorCombatController combatController;
        private Transform firstPerson;
        private Transform firstPersonCamera;
        private Animator firstPersonAnimator;
        private Interactable currentInteractable;
        private float pitch;
        private float recoilPitchOffset;
        private float recoilPitchKickRemaining;
        private float recoilReturnDelay;
        private int attackSide;
        private bool deathHandled;
        private bool reloadPressPending;
        private bool reloadConsumedByHolster;

        private void Awake() {
            actor = GetComponent<Actor>();
            actorMotor = GetComponent<ActorMotor>();
            combatController = GetComponent<ActorCombatController>();

            firstPerson = FindChildByName(transform, "FirstPerson");
            firstPersonCamera = FindChildByName(firstPerson, "FirstPersonCamera");
            firstPersonAnimator = FindChildByName(firstPerson, "Skeleton").GetComponent<Animator>();

            if (firstPersonAnimator == null) {
                MissingReferenceException exception = new($"{nameof(PlayerController)} requires an Animator on FirstPerson/Skeleton.");
                Debug.LogException(exception, this);
                throw exception;
            }

            pitch = firstPerson.localEulerAngles.x;

            if (pitch > 180f) {
                pitch -= 360f;
            }

            ApplyPitchRotation();
        }

        private void Start() {
            SyncFirstPersonWeaponType();
        }

        private void OnEnable() {
            Controls.playerActionMap.Enable();
            GameplayEvents.Subscribe<AttackEvent>(OnAttack);
            actor.Died += OnActorDied;
            combatController.HolsterChanged += OnHolsterChanged;

            if (hideCursorOnEnable) {
                Controls.HideCursor();
            }
        }

        private void OnDisable() {
            Controls.playerActionMap.Disable();
            Controls.ShowCursor();
            GameplayEvents.Unsubscribe<AttackEvent>(OnAttack);
            actor.Died -= OnActorDied;
            combatController.HolsterChanged -= OnHolsterChanged;
            SetCurrentInteractable(null);
        }

        private void Update() {
            if (deathHandled) {
                return;
            }

            float deltaTime = Time.deltaTime;

            UpdateLook();
            UpdateMovement();
            UpdateCombat();
            UpdateRecoil(deltaTime);
            UpdateCurrentInteractable();
        }

        private void OnActorDied(Actor deadActor) {
            if (deathHandled) {
                return;
            }

            deathHandled = true;

            SetCurrentInteractable(null);
            recoilPitchKickRemaining = 0f;
            recoilPitchOffset = 0f;
            reloadPressPending = false;
            reloadConsumedByHolster = false;

            actorMotor.StopMovement();
            Controls.playerActionMap.Disable();
            Controls.ShowCursor();
        }

        private void UpdateLook() {
            Vector2 lookInput = Controls.lookAction.ReadValue<Vector2>();

            transform.Rotate(0f, lookInput.x * lookSensitivityX, 0f);

            pitch -= lookInput.y * lookSensitivityY;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            ApplyPitchRotation();
        }

        private void UpdateMovement() {
            Vector2 moveInput = Controls.moveAction.ReadValue<Vector2>();
            actorMotor.SetLocalMoveInput(moveInput, transform);

            if (Controls.jumpAction.WasPressedThisFrame()) {
                actorMotor.RequestJump();
            }

            if (Controls.crouchAction.WasPressedThisFrame()) {
                actorMotor.ToggleCrouched();
            }
        }

        private void UpdateCombat() {
            if (Controls.reloadAction.WasPressedThisFrame()) {
                reloadPressPending = true;
                reloadConsumedByHolster = false;
            }

            if (Controls.holsterAction.WasPerformedThisFrame()) {
                reloadConsumedByHolster = reloadPressPending;
                combatController.ToggleHolstered();
                return;
            }

            if (Controls.reloadAction.WasReleasedThisFrame()) {
                if (reloadPressPending && !reloadConsumedByHolster && combatController.CanReloadCurrentWeapon()) {
                    combatController.TryReload();
                }

                reloadPressPending = false;
                reloadConsumedByHolster = false;
                return;
            }

            if (Controls.attackAction.IsPressed() && combatController.TryAttack(firstPersonCamera)) {
                PlayFirstPersonAttackAnimation();
            }
        }

        private void UpdateRecoil(float deltaTime) {
            if (recoilPitchKickRemaining > 0f) {
                float kick = Mathf.Min(recoilPitchKickRemaining, RecoilKickSpeed * deltaTime);
                recoilPitchKickRemaining -= kick;
                recoilPitchOffset -= kick;
                recoilReturnDelay = RecoilReturnDelay;
                ApplyPitchRotation();
                return;
            }

            if (recoilReturnDelay > 0f) {
                recoilReturnDelay -= deltaTime;
                return;
            }

            if (Mathf.Approximately(recoilPitchOffset, 0f)) {
                recoilPitchOffset = 0f;
                return;
            }

            recoilPitchOffset = Mathf.MoveTowards(recoilPitchOffset, 0f, RecoilReturnSpeed * deltaTime);
            ApplyPitchRotation();
        }

        private void ApplyPitchRotation() {
            float visualPitch = Mathf.Clamp(pitch + recoilPitchOffset, minPitch, maxPitch);
            firstPerson.localRotation = Quaternion.Euler(visualPitch, 0f, 0f);
        }

        private void UpdateCurrentInteractable() {
            if (!interactionEnabled) {
                SetCurrentInteractable(null);
                return;
            }

            Interactable nextInteractable = null;
            Ray ray = new(firstPersonCamera.position, firstPersonCamera.forward);

            if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactionLayers, QueryTriggerInteraction.Collide)) {
                nextInteractable = hit.collider.GetComponentInParent<Interactable>();

                if (nextInteractable != null && !nextInteractable.isActiveAndEnabled) {
                    nextInteractable = null;
                }
            }

            if (nextInteractable == currentInteractable) {
                return;
            }

            SetCurrentInteractable(nextInteractable);
        }

        private void SetCurrentInteractable(Interactable nextInteractable) {
            if (currentInteractable != null) {
                currentInteractable.NotifyFocusExited();
                currentInteractable = null;
            }

            if (nextInteractable != null) {
                currentInteractable = nextInteractable;
                currentInteractable.NotifyFocusEntered();
            }
        }

        private void OnAttack(AttackEvent attackEvent) {
            if (deathHandled || attackEvent.attacker != gameObject) {
                return;
            }

            float recoil = attackEvent.weapon != null
                ? attackEvent.weapon.recoil
                : combatController.BuiltInWeapon.Recoil;

            recoilPitchKickRemaining += recoil;
            recoilReturnDelay = RecoilReturnDelay;
        }

        private void OnHolsterChanged(bool holstered) {
            SyncFirstPersonWeaponType();

            if (holstered) {
                firstPersonAnimator.SetTrigger(HolsterParameter);
                return;
            }

            firstPersonAnimator.SetTrigger(UnholsterParameter);
        }

        private void PlayFirstPersonAttackAnimation() {
            SyncFirstPersonWeaponType();

            firstPersonAnimator.SetInteger(AttackSideParameter, attackSide);
            firstPersonAnimator.SetTrigger(AttackParameter);

            attackSide = 1 - attackSide;
        }

        private void SyncFirstPersonWeaponType() {
            firstPersonAnimator.SetInteger(WeaponTypeParameter, (int)combatController.GetAnimationWeaponType());
        }

        private Transform FindChildByName(Transform parent, string childName) {
            Transform[] children = parent.GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < children.Length; i++) {
                if (children[i].name == childName) {
                    return children[i];
                }
            }

            MissingReferenceException exception = new($"{nameof(PlayerController)} requires child object named {childName} under {parent.name}.");
            Debug.LogException(exception, this);
            throw exception;
        }
    }
}
