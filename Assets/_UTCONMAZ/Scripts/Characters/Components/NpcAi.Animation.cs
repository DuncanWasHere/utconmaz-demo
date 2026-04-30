using UnityEngine;
using Utconmaz.Items;

namespace Utconmaz.Characters {
    public sealed partial class NpcAi {
        private void ResolveAnimator() {
            animator = GetComponent<Animator>();

            if (animator == null) {
                animator = GetComponentInChildren<Animator>(true);
            }

            if (animator == null) {
                MissingReferenceException exception = new($"{nameof(NpcAi)} on '{name}' requires an Animator on the NPC root or a child object.");
                Debug.LogException(exception, this);
                throw exception;
            }

            animator.applyRootMotion = false;
        }

        private void UpdateAnimation() {
            float speed = actorMotor.HorizontalVelocity.magnitude;
            bool grounded = actorMotor.IsGrounded || !agent.enabled;
            bool hostile = aggressionState == NPCAggressionState.Hostile;
            bool weaponUnholstered = combatController.IsWeaponUnholstered;
            bool crouched = actorMotor.IsCrouched;
            WeaponType weaponType = combatController.GetAnimationWeaponType();

            animator.SetFloat(speedParameter, speed);
            animator.SetFloat(motionSpeedParameter, actorMotor.MoveSpeed > 0f ? speed / actorMotor.MoveSpeed : 0f);
            animator.SetInteger(weaponTypeParameter, (int)weaponType);
            animator.SetBool(weaponUnholsteredParameter, weaponUnholstered);
            animator.SetBool(aimingParameter, hostile && weaponUnholstered);
            animator.SetBool(crouchedParameter, crouched);
            animator.SetBool(groundedParameter, grounded);
            animator.SetBool(freeFallParameter, !grounded);

            if (crouched && !previousCrouched) {
                animator.SetTrigger(crouchParameter);
            }

            previousCrouched = crouched;
        }

        private void TriggerAttackAnimation() {
            animator.ResetTrigger(attackParameter);
            animator.SetTrigger(attackParameter);
        }

        private void TriggerDeathAnimation() {
            if (dieAnimationTriggered) {
                return;
            }

            dieAnimationTriggered = true;

            animator.SetTrigger(dieParameter);

            if (HasLastHitFromFront()) {
                animator.SetTrigger(hitFrontParameter);
            } else {
                animator.SetTrigger(hitBackParameter);
            }
        }

        private bool HasLastHitFromFront() {
            if (!actorMotor.HasLastHit) {
                return false;
            }

            Vector3 incomingDirection = -actorMotor.LastHitDirection;
            incomingDirection.y = 0f;

            if (incomingDirection.sqrMagnitude <= 0.0001f) {
                return false;
            }

            return Vector3.Dot(transform.forward, incomingDirection.normalized) > 0f;
        }
    }
}
