using System;
using System.Collections.Generic;
using UnityEngine;
using Utconmaz.Core;
using Utconmaz.Items;
using Random = UnityEngine.Random;

namespace Utconmaz.Characters {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Actor))]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(CharacterController))]
    public sealed class ActorMotor : MonoBehaviour {
        [Header("Movement")]
        [Tooltip("Maximum horizontal movement speed.")]
        [SerializeField] private float moveSpeed = 4f;

        [Tooltip("How quickly movement accelerates while grounded.")]
        [SerializeField] private float groundAcceleration = 20f;

        [Tooltip("How quickly movement accelerates while in the air.")]
        [SerializeField] private float airAcceleration = 8f;

        [Tooltip("How quickly horizontal movement slows down when there is no input.")]
        [SerializeField] private float deceleration = 16f;

        [Tooltip("Upward velocity applied when jumping.")]
        [SerializeField] private float jumpForce = 5f;

        [Tooltip("Gravity applied every frame.")]
        [SerializeField] private float gravity = 20f;

        [Tooltip("Extra downward force to help keep the controller grounded.")]
        [SerializeField] private float groundedForce = 2f;

        [Header("Audio")]
        [Tooltip("Maximum distance below the actor used to find the surface for footstep and landing sounds.")]
        [SerializeField] private float footstepSurfaceDistance = 0.75f;

        [Tooltip("Volume used for footstep animation events.")]
        [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.5f;

        [Tooltip("Volume used for landing animation events.")]
        [SerializeField, Range(0f, 1f)] private float landingVolume = 0.7f;

        [Header("Pushing")]
        [Tooltip("Whether this actor can push other living actors.")]
        [SerializeField] private bool canPushActors = true;

        [Tooltip("Whether this actor can be pushed by other living actors.")]
        [SerializeField] private bool canBePushedByActors = true;

        [Tooltip("Whether this actor can push non-kinematic rigidbodies.")]
        [SerializeField] private bool canPushRigidbodies = true;

        [Tooltip("Velocity added to another actor when this actor pushes them.")]
        [SerializeField] private float actorPushStrength = 0.4f;

        [Tooltip("Impulse applied to non-kinematic rigidbodies pushed by this actor.")]
        [SerializeField] private float rigidbodyPushStrength = 0.8f;

        [Tooltip("How quickly external push velocity fades.")]
        [SerializeField] private float externalVelocityRecovery = 8f;

        [Header("Ragdoll")]
        [Tooltip("Impulse multiplier applied to the closest ragdoll body when this actor enters ragdoll from a hit.")]
        [SerializeField] private float ragdollImpulse = 18f;

        [Tooltip("Upward impulse added when this actor enters ragdoll from a hit.")]
        [SerializeField] private float upwardRagdollImpulse = 1.5f;

        private readonly List<Rigidbody> ragdollBodies = new();
        private readonly List<Collider> ragdollColliders = new();

        private Actor actor;
        private Animator animator;
        private CharacterController characterController;
        private AudioSource audioSource;
        private Rigidbody primaryRagdollBody;
        private ActorMotorState motorState = ActorMotorState.Locomotion;
        private Vector3 desiredHorizontalVelocity;
        private Vector3 horizontalVelocity;
        private Vector3 externalVelocity;
        private Vector3 lastHitPoint;
        private Vector3 lastHitDirection;
        private float verticalVelocity;
        private bool hasDesiredVelocity;
        private bool hasLastHit;
        private bool jumpRequested;
        private bool crouched;
        private bool grounded;

        public ActorMotorState MotorState => motorState;
        public float MoveSpeed => moveSpeed;
        public Vector3 HorizontalVelocity => horizontalVelocity;
        public Vector3 ExternalVelocity => externalVelocity;
        public Vector3 Velocity => characterController.enabled ? characterController.velocity : Vector3.zero;
        public bool IsGrounded => characterController.enabled && grounded;
        public bool CanBePushedByActors => canBePushedByActors;
        public bool IsLocomotion => motorState == ActorMotorState.Locomotion;
        public bool IsScripted => motorState == ActorMotorState.Scripted;
        public bool IsRagdoll => motorState == ActorMotorState.Ragdoll;
        public bool IsCrouched => crouched;
        public bool HasLastHit => hasLastHit;
        public Vector3 LastHitPoint => lastHitPoint;
        public Vector3 LastHitDirection => lastHitDirection;

        public event Action<bool> CrouchedChanged;

        private void Awake() {
            actor = GetComponent<Actor>();
            animator = GetComponent<Animator>();
            characterController = GetComponent<CharacterController>();
            audioSource = GetComponent<AudioSource>();

            CacheRagdollParts();
            ApplyMotorState();
        }

        private void OnEnable() {
            actor.Died += OnActorDied;
            GameplayEvents.Subscribe<HitEvent>(OnHit);
        }

        private void OnDisable() {
            actor.Died -= OnActorDied;
            GameplayEvents.Unsubscribe<HitEvent>(OnHit);
        }

        private void LateUpdate() {
            if (motorState != ActorMotorState.Locomotion || actor.IsDead || !characterController.enabled) {
                ClearFrameInput();
                return;
            }

            float deltaTime = Time.deltaTime;

            if (deltaTime <= 0f) {
                ClearFrameInput();
                return;
            }

            grounded = characterController.isGrounded;
            float acceleration = grounded ? groundAcceleration : airAcceleration;

            horizontalVelocity = hasDesiredVelocity
                ? Vector3.MoveTowards(horizontalVelocity, desiredHorizontalVelocity, acceleration * deltaTime)
                : Vector3.MoveTowards(horizontalVelocity, Vector3.zero, deceleration * deltaTime);

            if (grounded) {
                if (verticalVelocity < 0f) {
                    verticalVelocity = -groundedForce;
                }

                if (jumpRequested) {
                    verticalVelocity = jumpForce;
                }
            } else {
                verticalVelocity -= gravity * deltaTime;
            }

            Vector3 velocity = horizontalVelocity + externalVelocity;
            velocity.y += verticalVelocity;

            CollisionFlags collisionFlags = characterController.Move(velocity * deltaTime);
            grounded = (collisionFlags & CollisionFlags.Below) != 0;

            externalVelocity =
                Vector3.MoveTowards(externalVelocity, Vector3.zero, externalVelocityRecovery * deltaTime);

            ClearFrameInput();
        }

        private void OnControllerColliderHit(ControllerColliderHit hit) {
            if (motorState != ActorMotorState.Locomotion) {
                return;
            }

            TryPushActor(hit);
            TryPushRigidbody(hit);
        }

        public void SetMotorState(ActorMotorState state) {
            if (motorState == state) {
                return;
            }

            motorState = state;
            ApplyMotorState();
        }

        public void SetCrouched(bool value) {
            if (crouched == value) {
                return;
            }

            crouched = value;
            CrouchedChanged?.Invoke(crouched);
        }

        public void ToggleCrouched() {
            SetCrouched(!crouched);
        }

        public void SetLocalMoveInput(Vector2 moveInput, Transform movementBasis) {
            Vector3 moveDirection = movementBasis.right * moveInput.x + movementBasis.forward * moveInput.y;
            moveDirection.y = 0f;

            SetWorldMoveInput(moveDirection);
        }

        public void SetWorldMoveInput(Vector3 moveInput) {
            if (motorState != ActorMotorState.Locomotion) {
                return;
            }

            moveInput.y = 0f;

            if (moveInput.sqrMagnitude <= 0.0001f) {
                desiredHorizontalVelocity = Vector3.zero;
                hasDesiredVelocity = true;
                return;
            }

            float magnitude = Mathf.Clamp01(moveInput.magnitude);
            desiredHorizontalVelocity = moveInput.normalized * moveSpeed * magnitude;
            hasDesiredVelocity = true;
        }

        public void SetWorldMoveVelocity(Vector3 velocity) {
            if (motorState != ActorMotorState.Locomotion) {
                return;
            }

            velocity.y = 0f;
            desiredHorizontalVelocity = Vector3.ClampMagnitude(velocity, moveSpeed);
            hasDesiredVelocity = true;
        }

        public void RequestJump() {
            if (motorState != ActorMotorState.Locomotion) {
                return;
            }

            jumpRequested = true;
        }

        public void AddExternalVelocity(Vector3 velocity) {
            if (motorState != ActorMotorState.Locomotion || actor.IsDead) {
                return;
            }

            externalVelocity += velocity;
        }

        public void MoveScripted(Vector3 displacement) {
            if (motorState != ActorMotorState.Scripted) {
                return;
            }

            transform.position += displacement;
        }

        public void SetScriptedPosition(Vector3 position) {
            if (motorState != ActorMotorState.Scripted) {
                return;
            }

            transform.position = position;
        }

        public void StopMovement() {
            desiredHorizontalVelocity = Vector3.zero;
            horizontalVelocity = Vector3.zero;
            externalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            hasDesiredVelocity = false;
            jumpRequested = false;
        }

        public void ApplyRagdollImpulse(Vector3 point, Vector3 direction, float impulse, float upwardImpulse) {
            if (motorState != ActorMotorState.Ragdoll) {
                return;
            }

            Rigidbody targetBody = GetClosestRagdollBody(point);

            if (targetBody == null) {
                return;
            }

            Vector3 forceDirection = direction.normalized + Vector3.up * upwardImpulse;
            targetBody.AddForceAtPosition(forceDirection * impulse, point, ForceMode.Impulse);
        }

        public void OnFootstep() {
            PlaySurfaceSound(false);
        }

        public void OnFootstep(AnimationEvent animationEvent) {
            if (animationEvent.animatorClipInfo.weight > 0.5f) {
                PlaySurfaceSound(false);
            }
        }

        public void OnLand() {
            PlaySurfaceSound(true);
        }

        public void OnLand(AnimationEvent animationEvent) {
            if (animationEvent.animatorClipInfo.weight > 0.5f) {
                PlaySurfaceSound(true);
            }
        }

        private void ApplyMotorState() {
            StopMovement();

            switch (motorState) {
                case ActorMotorState.Locomotion:
                    SetRagdollBodiesKinematic(true);
                    SetRagdollCollidersEnabled(false);
                    characterController.enabled = true;
                    animator.enabled = true;
                    grounded = characterController.isGrounded;
                    return;

                case ActorMotorState.Scripted:
                    SetRagdollBodiesKinematic(true);
                    SetRagdollCollidersEnabled(false);
                    characterController.enabled = true;
                    animator.enabled = true;
                    grounded = characterController.isGrounded;
                    return;

                case ActorMotorState.Ragdoll:
                    if (ragdollBodies.Count == 0) {
                        Debug.LogWarning("ActorMotor on '" + name + "' has no ragdoll rigidbodies. Add rigidbodies and joints to the actor skeleton.", this);
                    }

                    animator.enabled = false;
                    characterController.enabled = false;
                    SetRagdollBodiesKinematic(false);
                    SetRagdollCollidersEnabled(true);
                    return;
            }
        }

        private void PlaySurfaceSound(bool landing) {
            if (!TryGetGroundSurface(out ImpactSurface surface, out Vector3 point)) {
                return;
            }

            AudioClip[] sounds = landing ? surface.landingSounds : surface.footstepSounds;

            if (sounds == null || sounds.Length == 0) {
                return;
            }

            AudioClip sound = sounds[Random.Range(0, sounds.Length)];

            if (sound == null) {
                return;
            }

            float volume = landing ? landingVolume : footstepVolume;

            if (audioSource != null) {
                audioSource.PlayOneShot(sound, volume);
                return;
            }

            AudioSource.PlayClipAtPoint(sound, point, volume);
        }

        private bool TryGetGroundSurface(out ImpactSurface surface, out Vector3 point) {
            surface = null;
            point = transform.position;

            Vector3 origin = transform.position + Vector3.up * 0.1f;

            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, footstepSurfaceDistance, ~0, QueryTriggerInteraction.Ignore)) {
                return false;
            }

            point = hit.point;
            return ImpactSurfaceManager.TryGetSurface(hit.collider, out surface);
        }

        private void CacheRagdollParts() {
            ragdollBodies.Clear();
            ragdollColliders.Clear();
            primaryRagdollBody = null;

            Rigidbody[] bodies = GetComponentsInChildren<Rigidbody>(true);

            for (int i = 0; i < bodies.Length; i++) {
                if (bodies[i] == null || bodies[i].GetComponentInParent<ItemComponent>() != null) {
                    continue;
                }

                ragdollBodies.Add(bodies[i]);

                if (primaryRagdollBody == null || bodies[i].GetComponent<CharacterJoint>() == null) {
                    primaryRagdollBody = bodies[i];
                }
            }

            Collider[] colliders = GetComponentsInChildren<Collider>(true);

            for (int i = 0; i < colliders.Length; i++) {
                if (colliders[i] == null || colliders[i] == characterController || colliders[i].GetComponentInParent<ItemComponent>() != null) {
                    continue;
                }

                if (colliders[i].attachedRigidbody == null || !ragdollBodies.Contains(colliders[i].attachedRigidbody)) {
                    continue;
                }

                ragdollColliders.Add(colliders[i]);
            }
        }

        private void OnHit(HitEvent hitEvent) {
            if (hitEvent.collider == null || !hitEvent.collider.transform.IsChildOf(transform)) {
                return;
            }

            lastHitPoint = hitEvent.point;
            lastHitDirection = hitEvent.direction;
            hasLastHit = true;
        }

        private void OnActorDied(Actor deadActor) {
            SetMotorState(ActorMotorState.Ragdoll);

            if (hasLastHit) {
                ApplyRagdollImpulse(lastHitPoint, lastHitDirection, ragdollImpulse, upwardRagdollImpulse);
            }
        }

        private void SetRagdollBodiesKinematic(bool kinematic) {
            for (int i = 0; i < ragdollBodies.Count; i++) {
                Rigidbody ragdollBody = ragdollBodies[i];

                if (ragdollBody == null) {
                    continue;
                }

                if (kinematic && !ragdollBody.isKinematic) {
                    ragdollBody.linearVelocity = Vector3.zero;
                    ragdollBody.angularVelocity = Vector3.zero;
                }

                ragdollBody.isKinematic = kinematic;
            }
        }

        private void SetRagdollCollidersEnabled(bool enabled) {
            for (int i = 0; i < ragdollColliders.Count; i++) {
                if (ragdollColliders[i] != null) {
                    ragdollColliders[i].enabled = enabled;
                }
            }
        }

        private Rigidbody GetClosestRagdollBody(Vector3 point) {
            Rigidbody closestBody = null;
            float closestDistance = float.PositiveInfinity;

            for (int i = 0; i < ragdollBodies.Count; i++) {
                Rigidbody ragdollBody = ragdollBodies[i];

                if (ragdollBody == null || ragdollBody.isKinematic) {
                    continue;
                }

                float distance = Vector3.SqrMagnitude(ragdollBody.worldCenterOfMass - point);

                if (distance >= closestDistance) {
                    continue;
                }

                closestDistance = distance;
                closestBody = ragdollBody;
            }

            return closestBody;
        }

        private void TryPushActor(ControllerColliderHit hit) {
            if (!canPushActors) {
                return;
            }

            ActorMotor otherMotor = hit.collider.GetComponentInParent<ActorMotor>();

            if (otherMotor == null || otherMotor == this || !otherMotor.CanBePushedByActors) {
                return;
            }

            Vector3 pushDirection = hit.moveDirection;
            pushDirection.y = 0f;

            if (pushDirection.sqrMagnitude <= 0.0001f) {
                pushDirection = transform.forward;
                pushDirection.y = 0f;
            }

            otherMotor.AddExternalVelocity(pushDirection.normalized * actorPushStrength);
        }

        private void TryPushRigidbody(ControllerColliderHit hit) {
            if (!canPushRigidbodies) {
                return;
            }

            Rigidbody body = hit.collider.attachedRigidbody;

            if (body == null || body.isKinematic) {
                return;
            }

            Vector3 pushDirection = hit.moveDirection;
            pushDirection.y = 0f;

            if (pushDirection.sqrMagnitude <= 0.0001f) {
                pushDirection = transform.forward;
                pushDirection.y = 0f;
            }

            float speed = Mathf.Max(characterController.velocity.magnitude, 1f);
            body.AddForceAtPosition(pushDirection.normalized * rigidbodyPushStrength * speed, hit.point, ForceMode.Impulse);
        }

        private void ClearFrameInput() {
            desiredHorizontalVelocity = Vector3.zero;
            hasDesiredVelocity = false;
            jumpRequested = false;
        }
    }
}
