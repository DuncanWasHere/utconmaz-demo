using UnityEngine;

namespace Utconmaz.Characters {
    [CreateAssetMenu(menuName = "UTCONMAZ/Characters/AI Packages/Follow")]
    public sealed class FollowNpcAiPackage : NpcAiPackage {
        [Header("Follow")] [Tooltip("Target actor or object to follow.")] [SerializeField]
        private TargetReference target;

        [Tooltip("Distance where the NPC stops following.")] [SerializeField]
        private float followDistance = 2.5f;

        public TargetReference Target => target;
        public float FollowDistance => Mathf.Max(0.01f, followDistance);

        public override NpcAiPackageInstance CreateInstance(NpcAi ai) {
            return new FollowInstance(ai, this);
        }

        private sealed class FollowInstance : NpcAiPackageInstance {
            private readonly FollowNpcAiPackage follow;

            public FollowInstance(NpcAi ai, FollowNpcAiPackage package) : base(ai, package) {
                follow = package;
            }

            public override void Tick(float deltaTime) {
                Transform followTarget = follow.Target.ResolveTransform();

                if (followTarget == null) {
                    ai.StopMoving();
                    return;
                }

                float distance = Vector3.Distance(ai.transform.position, followTarget.position);

                if (distance > follow.FollowDistance) {
                    ai.SetDestination(followTarget.position);
                    return;
                }

                ai.StopMoving();
            }
        }
    }
}
