using UnityEngine;
using UnityEngine.AI;

namespace Utconmaz.Characters {
    [CreateAssetMenu(menuName = "UTCONMAZ/Characters/AI Packages/Guard")]
    public sealed class GuardNpcAiPackage : NpcAiPackage {
        [Header("Guard")]
        [Tooltip("Reference to guard. If guard location is unset, this reference is used as the guard location.")]
        [SerializeField] private NpcAiPackageLocation guardedReference;

        [Tooltip("Within this radius, guards will react to intruding actors once trespass behavior exists.")]
        [SerializeField] private float guardRadius = 8f;

        [Tooltip("If enabled, the actor can warn and attack intruding actors once trespass behavior exists.")]
        [SerializeField] private bool warnBehavior = true;

        [Tooltip("Where the actor stands while running the guard package. If unset, the guarded reference is used.")]
        [SerializeField] private NpcAiPackageLocation guardLocation;

        [Tooltip("If greater than zero, the actor wanders within this radius around the guard location.")]
        [SerializeField] private float radius;

        [Tooltip("Delay between wander destination choices when radius is greater than zero.")]
        [SerializeField] private float wanderDelay = 3f;

        [Tooltip("Distance from the current guard destination where the actor counts as arrived.")]
        [SerializeField] private float arrivalDistance = 0.5f;

        public NpcAiPackageLocation GuardedReference => guardedReference;
        public float GuardRadius => Mathf.Max(0f, guardRadius);
        public bool WarnBehavior => warnBehavior;
        public NpcAiPackageLocation GuardLocation => guardLocation;
        public float Radius => Mathf.Max(0f, radius);
        public float WanderDelay => Mathf.Max(0.1f, wanderDelay);
        public float ArrivalDistance => Mathf.Max(0.01f, arrivalDistance);

        public override NpcAiPackageInstance CreateInstance(NpcAi ai) {
            return new GuardInstance(ai, this);
        }

        private sealed class GuardInstance : NpcAiPackageInstance {
            private readonly GuardNpcAiPackage guard;
            private Vector3 currentDestination;
            private float nextWanderTime;

            public GuardInstance(NpcAi ai, GuardNpcAiPackage package) : base(ai, package) {
                guard = package;
            }

            public override void Start() {
                currentDestination = ResolveGuardCenter();
                nextWanderTime = 0f;
            }

            public override void Tick(float deltaTime) {
                Vector3 center = ResolveGuardCenter();

                if (guard.Radius > 0f) {
                    TickWander(center);
                    return;
                }

                MoveTo(center);
            }

            private void TickWander(Vector3 center) {
                float distance = Vector3.Distance(ai.transform.position, currentDestination);

                if (Time.time < nextWanderTime && distance > guard.ArrivalDistance) {
                    ai.SetDestination(currentDestination);
                    return;
                }

                if (Time.time < nextWanderTime) {
                    ai.StopMoving();
                    return;
                }

                currentDestination = PickPointNear(center, guard.Radius);
                nextWanderTime = Time.time + guard.WanderDelay;
                ai.SetDestination(currentDestination);
            }

            private void MoveTo(Vector3 position) {
                float distance = Vector3.Distance(ai.transform.position, position);

                if (distance > guard.ArrivalDistance) {
                    ai.SetDestination(position);
                    return;
                }

                ai.StopMoving();
            }

            private Vector3 ResolveGuardCenter() {
                Transform guardLocationTransform = guard.GuardLocation.ResolveTransform(ai);

                if (guardLocationTransform != null) {
                    return guardLocationTransform.position;
                }

                Transform guardedTransform = guard.GuardedReference.ResolveTransform(ai);

                if (guardedTransform != null) {
                    return guardedTransform.position;
                }

                return ai.transform.position;
            }

            private Vector3 PickPointNear(Vector3 center, float pointRadius) {
                Vector2 randomCircle = Random.insideUnitCircle * pointRadius;
                Vector3 randomPoint = center + new Vector3(randomCircle.x, 0f, randomCircle.y);

                if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, pointRadius, NavMesh.AllAreas)) {
                    return hit.position;
                }

                return center;
            }
        }
    }
}
