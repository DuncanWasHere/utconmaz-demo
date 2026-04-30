using UnityEngine;
using UnityEngine.AI;
using Utconmaz.Core;
using Utconmaz.Items;

namespace Utconmaz.Characters {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Npc))]
    [RequireComponent(typeof(Actor))]
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(ActorMotor))]
    [RequireComponent(typeof(ActorCombatController))]
    public sealed partial class NpcAi : MonoBehaviour {
        private const float SenseInterval = 0.15f;
        private const float SightRange = 22f;
        private const float HearingRange = 11f;
        private const float FieldOfView = 220f;
        private const float ImmediateDetectionDistance = 2.25f;
        private const float DetectionThreshold = 100f;
        private const float AlertThreshold = 35f;
        private const float DetectionGainRate = 130f;
        private const float DetectionLossRate = 55f;
        private const float AlertDuration = 8f;
        private const float HostileLostSightDuration = 5f;
        private const float SearchPointTolerance = 1.2f;
        private const float SearchRepathInterval = 1f;

        [Header("Package")]
        [Tooltip("AI package used by this NPC.")]
        [SerializeField] private NpcAiPackage package;

        [Header("Processing")]
        [Tooltip("Whether this NPC can keep simulated AI state when it is not loaded in the active scene.")]
        [SerializeField] private bool persistentAiEnabled;

        [Tooltip("Current AI processing level. High is normal loaded-scene AI.")]
        [SerializeField] private NPCAIProcessingLevel processingLevel = NPCAIProcessingLevel.High;

        [Header("Aggression")]
        [Tooltip("How readily this NPC becomes hostile.")]
        [SerializeField] private ActorAggressionLevel aggressionLevel = ActorAggressionLevel.Aggressive;

        [Tooltip("Radius where this NPC can become hostile because an invalid actor is too close. Zero disables radius hostility.")]
        [SerializeField] private float aggroRadius;

        [Tooltip("Which crimes this NPC can forgive if the offender de-escalates.")]
        [SerializeField] private NPCCrimeFlags forgivableCrimes = NPCCrimeFlags.Assault | NPCCrimeFlags.Intrusion;

        [Tooltip("Which crimes this NPC never forgives.")]
        [SerializeField] private NPCCrimeFlags unforgivableCrimes = NPCCrimeFlags.Murder | NPCCrimeFlags.Scripted;

        [Tooltip("Which actors this NPC defends when observing crimes.")]
        [SerializeField] private NPCFactionResponsibility factionResponsibility = NPCFactionResponsibility.FriendsAndAllies;

        [Header("Senses")]
        [Tooltip("Layers considered valid targets.")]
        [SerializeField] private LayerMask targetLayers = ~0;

        [Tooltip("Layers that block line of sight.")]
        [SerializeField] private LayerMask obstructionLayers = ~0;

        [Header("Combat")]
        [Tooltip("Preferred distance to keep from the target.")]
        [SerializeField] private float preferredCombatRange = 9f;

        [Tooltip("Distance where the NPC stops advancing and attacks.")]
        [SerializeField] private float attackRange = 12f;

        [Tooltip("Artificial NPC accuracy penalty in degrees. This is separate from weapon sway.")]
        [SerializeField] private float accuracyPenaltyAngle = 5f;

        [Tooltip("Height offset used when aiming at a target without a better aim point.")]
        [SerializeField] private float targetAimHeight = 1.35f;

        [Header("Animation")]
        [Tooltip("Animator float parameter for movement speed.")]
        [SerializeField] private string speedParameter = "Speed";

        [Tooltip("Animator float parameter for normalized movement speed.")]
        [SerializeField] private string motionSpeedParameter = "MotionSpeed";

        [Tooltip("Animator trigger parameter used when attacking.")]
        [SerializeField] private string attackParameter = "Attack";

        [Tooltip("Animator trigger parameter used when dying.")]
        [SerializeField] private string dieParameter = "Die";

        [Tooltip("Animator trigger parameter used when dying from a front hit.")]
        [SerializeField] private string hitFrontParameter = "HitFront";

        [Tooltip("Animator trigger parameter used when dying from a back hit.")]
        [SerializeField] private string hitBackParameter = "HitBack";

        [Tooltip("Animator int parameter for equipped weapon animation type.")]
        [SerializeField] private string weaponTypeParameter = "WeaponType";

        [Tooltip("Animator bool parameter used when the equipped weapon is not holstered.")]
        [SerializeField] private string weaponUnholsteredParameter = "WeaponUnholstered";

        [Tooltip("Animator bool parameter used when this NPC is aiming a weapon.")]
        [SerializeField] private string aimingParameter = "Aiming";

        [Tooltip("Animator bool parameter used when this NPC is crouched.")]
        [SerializeField] private string crouchedParameter = "Crouched";

        [Tooltip("Animator trigger parameter used when this NPC starts crouching.")]
        [SerializeField] private string crouchParameter = "Crouch";

        [Tooltip("Animator bool parameter used when this NPC is grounded.")]
        [SerializeField] private string groundedParameter = "Grounded";

        [Tooltip("Animator bool parameter used when this NPC is falling.")]
        [SerializeField] private string freeFallParameter = "FreeFall";

        private Npc npc;
        private Actor actor;
        private NavMeshAgent agent;
        private ActorMotor actorMotor;
        private ActorCombatController combatController;
        private Animator animator;
        private NpcAiPackageInstance packageInstance;
        private Transform target;
        private Actor hostileActor;
        private NPCAggressionState aggressionState;
        private NPCCrimeFlags activeHostilityCrimes;
        private Transform aimTransform;
        private Vector3 homePosition;
        private Vector3 lastKnownTargetPosition;
        private Actor detectedActor;
        private float detectionScore;
        private float nextSenseTime;
        private float nextAttackAnimationTime;
        private float alertEndTime;
        private float hostileLostSightEndTime;
        private float nextSearchMoveTime;
        private bool hasLastKnownTargetPosition;
        private WeaponComponent equippedWeapon;
        private bool previousCrouched;
        private bool dieAnimationTriggered;

        public bool PersistentAiEnabled => persistentAiEnabled;
        public NPCAIProcessingLevel ProcessingLevel => processingLevel;
        public NPCAggressionState AggressionState => aggressionState;
        public ActorAggressionLevel AggressionLevel => aggressionLevel;
        public float AggroRadius => aggroRadius;
        public NPCFactionResponsibility FactionResponsibility => factionResponsibility;
        public Vector3 HomePosition => homePosition;
        public NavMeshAgent Agent => agent;
        public NpcAiPackage Package => package;
        public Actor Actor => actor;

        private void Awake() {
            npc = GetComponent<Npc>();
            actor = GetComponent<Actor>();
            agent = GetComponent<NavMeshAgent>();
            actorMotor = GetComponent<ActorMotor>();
            combatController = GetComponent<ActorCombatController>();
            ResolveAnimator();
            
            animator.applyRootMotion = false;

            agent.updatePosition = false;
            agent.updateRotation = false;
            agent.nextPosition = transform.position;

            actorMotor.SetMotorState(ActorMotorState.Locomotion);

            GameObject aimObject = new GameObject("RuntimeAimOrigin");
            aimObject.transform.SetParent(transform, false);
            aimObject.transform.localPosition = Vector3.up * targetAimHeight;
            aimTransform = aimObject.transform;

            homePosition = transform.position;
            aggressionState = NPCAggressionState.Idle;
            BuildPackageInstance();
        }

        private void OnEnable() {
            GameplayEvents.Subscribe<HitEvent>(OnHit);
            GameplayEvents.Subscribe<MurderEvent>(OnMurder);

            packageInstance?.Start();
            ApplyPackageStartFlags();
        }

        private void OnDisable() {
            packageInstance?.Stop();

            GameplayEvents.Unsubscribe<HitEvent>(OnHit);
            GameplayEvents.Unsubscribe<MurderEvent>(OnMurder);
        }

        private void Update() {
            if (actor.IsDead) {
                EnterDeadState();
                return;
            }

            SyncAgentToMotor();

            switch (processingLevel) {
                case NPCAIProcessingLevel.High:
                    UpdateHighProcessing();
                    break;

                case NPCAIProcessingLevel.MidHigh:
                    UpdateMidHighProcessing();
                    break;

                case NPCAIProcessingLevel.MidLow:
                case NPCAIProcessingLevel.Low:
                    UpdateLowProcessing();
                    break;
            }

            DriveMotorFromAgent();
            UpdateAnimation();
        }

        public void SetProcessingLevel(NPCAIProcessingLevel level) {
            processingLevel = level;
        }

        public void SetDestination(Vector3 destination) {
            if (!agent.enabled || !agent.isOnNavMesh) {
                return;
            }

            agent.isStopped = false;
            agent.SetDestination(destination);
        }

        public void StopMoving() {
            if (!agent.enabled) {
                return;
            }

            if (agent.isOnNavMesh) {
                agent.isStopped = true;
                agent.ResetPath();
            }

            actorMotor.SetWorldMoveVelocity(Vector3.zero);
        }

        private void UpdateHighProcessing() {
            UpdateSenses();

            switch (aggressionState) {
                case NPCAggressionState.Idle:
                    UpdatePackage();
                    break;

                case NPCAggressionState.Alert:
                    UpdateAlert();
                    break;

                case NPCAggressionState.Hostile:
                    UpdateHostile();
                    break;
            }
        }

        private void UpdateMidHighProcessing() {
            UpdateSenses();

            if (aggressionState == NPCAggressionState.Hostile && target != null) {
                agent.SetDestination(target.position);
                return;
            }

            if (aggressionState == NPCAggressionState.Alert) {
                UpdateAlert();
                return;
            }

            UpdatePackage();
        }

        private void UpdateLowProcessing() {
            if (!persistentAiEnabled) {
                return;
            }

            if (target == null || hostileActor == null || hostileActor.IsDead) {
                ClearTarget();
            }
        }

        private void DriveMotorFromAgent() {
            if (!agent.enabled || actor.IsDead || actorMotor.IsRagdoll) {
                return;
            }

            if (agent.isStopped || !agent.hasPath) {
                actorMotor.SetWorldMoveVelocity(Vector3.zero);
                return;
            }

            Vector3 desiredVelocity = agent.desiredVelocity;
            desiredVelocity.y = 0f;

            actorMotor.SetWorldMoveVelocity(desiredVelocity);

            if (aggressionState == NPCAggressionState.Hostile || desiredVelocity.sqrMagnitude <= 0.0001f) {
                return;
            }

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                Quaternion.LookRotation(desiredVelocity.normalized, Vector3.up),
                agent.angularSpeed * Time.deltaTime
            );
        }

        private void SyncAgentToMotor() {
            if (!agent.enabled) {
                return;
            }

            agent.nextPosition = transform.position;
        }

        private void EnterDeadState() {
            if (aggressionState == NPCAggressionState.Dead) {
                return;
            }

            aggressionState = NPCAggressionState.Dead;
            target = null;
            hostileActor = null;
            activeHostilityCrimes = NPCCrimeFlags.None;
            detectedActor = null;
            detectionScore = 0f;
            hasLastKnownTargetPosition = false;

            TriggerDeathAnimation();

            if (agent.enabled && agent.isOnNavMesh) {
                agent.isStopped = true;
                agent.ResetPath();
            }

            if (agent.enabled) {
                agent.enabled = false;
            }
        }
    }
}
