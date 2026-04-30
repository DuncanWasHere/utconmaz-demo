using UnityEngine;
using UnityEngine.AI;

namespace Utconmaz.Characters {
    [CreateAssetMenu(menuName = "UTCONMAZ/Characters/AI Packages/Ambush")]
    public sealed class AmbushNpcAiPackage : NpcAiPackage {
        [Header("Ambush Location")]
        [Tooltip("Location the target must enter before this actor should aggro once ambush detection exists.")]
        [SerializeField] private NpcAiPackageLocation ambushLocation;

        [Tooltip("Radius around the ambush location used as the trigger area.")]
        [SerializeField] private float ambushRadius = 5f;

        [Header("Wait Location")]
        [Tooltip("Location where the actor waits while running the ambush package.")]
        [SerializeField] private NpcAiPackageLocation waitLocation;

        [Tooltip("If greater than zero, the actor wanders within this radius around the wait location.")]
        [SerializeField] private float waitRadius;

        [Tooltip("Delay between wander destination choices when wait radius is greater than zero.")]
        [SerializeField] private float wanderDelay = 3f;

        [Tooltip("Distance from the current wait destination where the actor counts as arrived.")]
        [SerializeField] private float arrivalDistance = 0.5f;

        [Header("Ambush Target")]
        [Tooltip("Required target. The actor waits to ambush this specific persistent target or actors with this tag.")]
        [SerializeField]
        private TargetReference ambushTarget;
        
        [Header("Package Flags")]
        [Tooltip("If enabled, the actor should seek cover within the wait location radius while waiting for the ambush trigger.")]
        [SerializeField] private bool hideWhileAmbushing = true;

        public NpcAiPackageLocation AmbushLocation => ambushLocation;
        public float AmbushRadius => Mathf.Max(0f, ambushRadius);
        public NpcAiPackageLocation WaitLocation => waitLocation;
        public float WaitRadius => Mathf.Max(0f, waitRadius);
        public float WanderDelay => Mathf.Max(0.1f, wanderDelay);
        public float ArrivalDistance => Mathf.Max(0.01f, arrivalDistance);
        public TargetReference AmbushTarget => ambushTarget;
        public bool HideWhileAmbushing => hideWhileAmbushing;

        public override NpcAiPackageInstance CreateInstance(NpcAi ai) {
            return new AmbushInstance(ai, this);
        }

        private sealed class AmbushInstance : NpcAiPackageInstance {
            private readonly AmbushNpcAiPackage ambush;
            private Transform resolvedPersistentTarget;
            private Vector3 currentWaitDestination;
            private float nextWanderTime;

            public AmbushInstance(NpcAi ai, AmbushNpcAiPackage package) : base(ai, package) {
                ambush = package;
            }

            public override void Start() {
                resolvedPersistentTarget = ambush.AmbushTarget.ResolveTransform();
                currentWaitDestination = ResolveWaitCenter();
                nextWanderTime = 0f;
            }

            public override void Tick(float deltaTime) {
                Vector3 waitCenter = ResolveWaitCenter();

                if (ambush.WaitRadius > 0f) {
                    TickWaitWander(waitCenter);
                    return;
                }

                MoveTo(waitCenter);
            }

            private void TickWaitWander(Vector3 waitCenter) {
                float distance = Vector3.Distance(ai.transform.position, currentWaitDestination);

                if (Time.time < nextWanderTime && distance > ambush.ArrivalDistance) {
                    ai.SetDestination(currentWaitDestination);
                    return;
                }

                if (Time.time < nextWanderTime) {
                    ai.StopMoving();
                    return;
                }

                currentWaitDestination = PickPointNear(waitCenter, ambush.WaitRadius);
                nextWanderTime = Time.time + ambush.WanderDelay;
                ai.SetDestination(currentWaitDestination);
            }

            private void MoveTo(Vector3 position) {
                float distance = Vector3.Distance(ai.transform.position, position);

                if (distance > ambush.ArrivalDistance) {
                    ai.SetDestination(position);
                    return;
                }

                ai.StopMoving();
            }

            private Vector3 ResolveWaitCenter() {
                Transform waitTransform = ambush.WaitLocation.ResolveTransform(ai);

                if (waitTransform != null) {
                    return waitTransform.position;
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
