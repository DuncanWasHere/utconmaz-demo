using System;
using UnityEngine;
using UnityEngine.AI;
using Utconmaz.Core;

namespace Utconmaz.Characters {
    [Flags]
    public enum SandboxAllowedBehavior {
        None = 0,
        Eating = 1 << 0,
        Sleeping = 1 << 1,
        Conversation = 1 << 2,
        IdleMarkers = 1 << 3,
        Furniture = 1 << 4,
        Wandering = 1 << 5,
        All = Eating | Sleeping | Conversation | IdleMarkers | Furniture | Wandering
    }

    [CreateAssetMenu(menuName = "UTCONMAZ/Characters/AI Packages/Sandbox")]
    public sealed class SandboxNpcAiPackage : NpcAiPackage {
        [Header("Starting Location")]
        [Tooltip("Starting location for sandbox behavior. If this starts a linked patrol route, the actor can sandbox point by point.")]
        [SerializeField] private NpcAiPackageLocation startingLocation;

        [Tooltip("How close the actor has to get to the current linked sandbox point.")]
        [SerializeField] private float startingLocationRadius = 0.75f;

        [Tooltip("Time to idle at each linked patrol point before moving to the next linked location.")]
        [SerializeField] private float patrolIdleTime = 3f;

        [Header("Wander Location")]
        [Tooltip("Location the actor wanders near.")]
        [SerializeField] private NpcAiPackageLocation wanderLocation;

        [Tooltip("Maximum wander distance from the wander location.")]
        [SerializeField] private float wanderRadius = 6f;

        [Tooltip("Delay between wander destination choices.")]
        [SerializeField] private float wanderDelay = 3f;

        [Header("Allowed Behavior")]
        [Tooltip("Allowed sandbox behaviors.")]
        [SerializeField] private SandboxAllowedBehavior allowedBehavior = SandboxAllowedBehavior.All;

        public NpcAiPackageLocation StartingLocation => startingLocation;
        public float StartingLocationRadius => Mathf.Max(0.01f, startingLocationRadius);
        public float PatrolIdleTime => Mathf.Max(0f, patrolIdleTime);
        public NpcAiPackageLocation WanderLocation => wanderLocation;
        public float Radius => Mathf.Max(0f, wanderRadius);
        public float WanderDelay => Mathf.Max(0.1f, wanderDelay);
        public SandboxAllowedBehavior AllowedBehavior => allowedBehavior;

        public bool Allows(SandboxAllowedBehavior behavior) {
            return (allowedBehavior & behavior) != 0;
        }

        public override NpcAiPackageInstance CreateInstance(NpcAi ai) {
            return new SandboxInstance(ai, this);
        }

        private sealed class SandboxInstance : NpcAiPackageInstance {
            private readonly SandboxNpcAiPackage sandbox;
            private Transform currentLinkedPoint;
            private float nextMoveTime;
            private float waitUntil;

            public SandboxInstance(NpcAi ai, SandboxNpcAiPackage package) : base(ai, package) {
                sandbox = package;
            }

            public override void Start() {
                currentLinkedPoint = sandbox.StartingLocation.ResolveTransform(ai);
                nextMoveTime = 0f;
                waitUntil = 0f;
            }

            public override void Tick(float deltaTime) {
                if (currentLinkedPoint != null) {
                    TickLinkedSandboxRoute();
                    return;
                }

                if (sandbox.Allows(SandboxAllowedBehavior.Wandering)) {
                    TickWander();
                    return;
                }

                ai.StopMoving();
            }

            private void TickLinkedSandboxRoute() {
                if (Time.time < waitUntil) {
                    ai.StopMoving();
                    return;
                }

                float distance = Vector3.Distance(ai.transform.position, currentLinkedPoint.position);

                if (distance > sandbox.StartingLocationRadius) {
                    ai.SetDestination(currentLinkedPoint.position);
                    return;
                }

                waitUntil = Time.time + sandbox.PatrolIdleTime;

                LinkedSceneReference linkedReference = currentLinkedPoint.GetComponent<LinkedSceneReference>();
                currentLinkedPoint = linkedReference != null ? linkedReference.TargetTransform : null;
            }

            private void TickWander() {
                if (Time.time < nextMoveTime) {
                    return;
                }

                nextMoveTime = Time.time + sandbox.WanderDelay;

                Vector3 centerPosition = ResolveWanderCenter();
                Vector2 randomCircle = UnityEngine.Random.insideUnitCircle * sandbox.Radius;
                Vector3 randomPoint = centerPosition + new Vector3(randomCircle.x, 0f, randomCircle.y);

                if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, sandbox.Radius, NavMesh.AllAreas)) {
                    ai.SetDestination(hit.position);
                }
            }

            private Vector3 ResolveWanderCenter() {
                Transform wanderTransform = sandbox.WanderLocation.ResolveTransform(ai);

                if (wanderTransform != null) {
                    return wanderTransform.position;
                }

                Transform startingTransform = sandbox.StartingLocation.ResolveTransform(ai);

                if (startingTransform != null) {
                    return startingTransform.position;
                }

                return ai.transform.position;
            }
        }
    }
}
