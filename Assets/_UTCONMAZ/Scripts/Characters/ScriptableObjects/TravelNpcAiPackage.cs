using UnityEngine;

namespace Utconmaz.Characters {
    [CreateAssetMenu(menuName = "UTCONMAZ/Characters/AI Packages/Travel")]
    public sealed class TravelNpcAiPackage : NpcAiPackage {
        [Header("Travel")] [Tooltip("Travel destination.")] [SerializeField]
        private NpcAiPackageLocation destination;

        [Tooltip("Distance from destination where travel is considered complete.")] [SerializeField]
        private float stopDistance = 0.75f;

        public NpcAiPackageLocation Destination => destination;
        public float StopDistance => stopDistance;

        public override NpcAiPackageInstance CreateInstance(NpcAi ai) {
            return new TravelInstance(ai, this);
        }

        private sealed class TravelInstance : NpcAiPackageInstance {
            private readonly TravelNpcAiPackage travel;

            public TravelInstance(NpcAi ai, TravelNpcAiPackage package) : base(ai, package) {
                travel = package;
            }

            public override void Tick(float deltaTime) {
                Vector3 position = travel.Destination.ResolvePosition(ai);
                float distance = Vector3.Distance(ai.transform.position, position);

                if (distance > travel.StopDistance) {
                    ai.SetDestination(position);
                    return;
                }

                ai.StopMoving();
            }
        }
    }
}
