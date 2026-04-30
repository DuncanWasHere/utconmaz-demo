using System.Collections.Generic;
using UnityEngine;
using Utconmaz.Core;

namespace Utconmaz.Characters {
    [CreateAssetMenu(menuName = "UTCONMAZ/Characters/AI Packages/Patrol")]
    public sealed class PatrolNpcAiPackage : NpcAiPackage {
        [Header("Patrol")]
        [Tooltip("How the first patrol point is found.")]
        [SerializeField] private NpcAiPackageLocation startPoint;

        [Tooltip("Distance from a patrol point where it counts as reached.")]
        [SerializeField] private float pointReachDistance = 0.75f;

        [Tooltip("If enabled, the actor repeats the route until another package evaluates.")]
        [SerializeField] private bool repeatable = true;

        public NpcAiPackageLocation StartPoint => startPoint;
        public float PointReachDistance => Mathf.Max(0.01f, pointReachDistance);
        public bool Repeatable => repeatable;

        public override NpcAiPackageInstance CreateInstance(NpcAi ai) {
            return new PatrolInstance(ai, this);
        }

        private sealed class PatrolInstance : NpcAiPackageInstance {
            private readonly PatrolNpcAiPackage patrol;
            private readonly List<Transform> route = new();

            private bool circular;
            private bool waiting;
            private bool completed;
            private int currentIndex;
            private int direction = 1;
            private float waitUntil;
            private float completedUntil;

            public PatrolInstance(NpcAi ai, PatrolNpcAiPackage package) : base(ai, package) {
                patrol = package;
            }

            public override void Start() {
                BuildRoute();

                if (route.Count == 0) {
                    completed = true;
                    return;
                }

                currentIndex = patrol.Repeatable ? FindClosestRouteIndex() : 0;
                direction = 1;
                waiting = false;
                completed = false;
            }

            public override void Tick(float deltaTime) {
                if (completed) {
                    ai.StopMoving();
                    return;
                }

                if (route.Count == 0) {
                    ai.StopMoving();
                    return;
                }

                Transform point = route[currentIndex];

                if (point == null) {
                    ai.StopMoving();
                    return;
                }

                if (waiting) {
                    ai.StopMoving();
                    FacePointIfNeeded(point);

                    if (Time.time >= waitUntil) {
                        waiting = false;
                        Advance();
                    }

                    return;
                }

                float distance = Vector3.Distance(ai.transform.position, point.position);

                if (distance > patrol.PointReachDistance) {
                    ai.SetDestination(point.position);
                    return;
                }

                BeginWait(point);
            }

            private void BuildRoute() {
                route.Clear();
                circular = false;

                Transform firstPoint = patrol.StartPoint.ResolveTransform(ai);

                if (firstPoint == null) {
                    return;
                }

                Transform point = firstPoint;

                while (point != null) {
                    if (route.Contains(point)) {
                        circular = point == firstPoint;
                        return;
                    }

                    route.Add(point);

                    LinkedSceneReference linkedReference = point.GetComponent<LinkedSceneReference>();
                    point = linkedReference != null ? linkedReference.TargetTransform : null;
                }
            }

            private int FindClosestRouteIndex() {
                int closestIndex = 0;
                float closestDistance = float.MaxValue;

                for (int i = 0; i < route.Count; i++) {
                    Transform point = route[i];

                    if (point == null) {
                        continue;
                    }

                    float distance = Vector3.SqrMagnitude(ai.transform.position - point.position);

                    if (distance >= closestDistance) {
                        continue;
                    }

                    closestDistance = distance;
                    closestIndex = i;
                }

                return closestIndex;
            }

            private void BeginWait(Transform point) {
                ai.StopMoving();
                FacePointIfNeeded(point);

                PatrolPoint patrolPoint = point.GetComponent<PatrolPoint>();
                float waitTime = patrolPoint != null ? patrolPoint.WaitTime : 0f;

                if (waitTime <= 0f) {
                    Advance();
                    return;
                }

                waiting = true;
                waitUntil = Time.time + waitTime;
            }

            private void Advance() {
                if (route.Count == 0) {
                    completed = true;
                    return;
                }

                if (!patrol.Repeatable) {
                    AdvanceNonRepeatable();
                    return;
                }

                AdvanceRepeatable();
            }

            private void AdvanceRepeatable() {
                if (route.Count <= 1) {
                    currentIndex = 0;
                    return;
                }

                if (circular) {
                    currentIndex = (currentIndex + 1) % route.Count;
                    return;
                }

                int nextIndex = currentIndex + direction;

                if (nextIndex >= route.Count) {
                    direction = -1;
                    nextIndex = route.Count - 2;
                } else if (nextIndex < 0) {
                    direction = 1;
                    nextIndex = 1;
                }

                currentIndex = Mathf.Clamp(nextIndex, 0, route.Count - 1);
            }

            private void AdvanceNonRepeatable() {
                if (currentIndex < route.Count - 1) {
                    currentIndex++;
                    return;
                }

                if (circular && route.Count > 1) {
                    currentIndex = 0;
                    circular = false;
                    return;
                }

                completed = true;
            }

            private void FacePointIfNeeded(Transform point) {
                PatrolPoint patrolPoint = point.GetComponent<PatrolPoint>();

                if (patrolPoint == null || !patrolPoint.FaceHeading) {
                    return;
                }

                Vector3 forward = point.forward;
                forward.y = 0f;

                if (forward.sqrMagnitude <= 0.0001f) {
                    return;
                }

                ai.transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
            }

            public bool IsComplete() {
                if (!completed) {
                    return false;
                }

                if (patrol.Repeatable) {
                    return false;
                }

                return Time.time >= completedUntil;
            }
        }
    }
}
