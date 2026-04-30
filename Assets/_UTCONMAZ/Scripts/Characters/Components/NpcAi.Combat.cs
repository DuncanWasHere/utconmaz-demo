using UnityEngine;
using Utconmaz.Core;
using Utconmaz.Items;

namespace Utconmaz.Characters {
    public sealed partial class NpcAi {
        private int activeAssaultCount;

        public void SetTarget(Actor newTarget, NPCCrimeFlags crimes = NPCCrimeFlags.Scripted) {
            if (actor.IsDead || newTarget == null || newTarget.IsDead ||
                aggressionLevel == ActorAggressionLevel.Passive) {
                return;
            }

            bool sameTarget = hostileActor == newTarget;

            target = newTarget.transform;
            hostileActor = newTarget;
            activeHostilityCrimes |= crimes;
            aggressionState = NPCAggressionState.Hostile;
            lastKnownTargetPosition = newTarget.transform.position;
            hasLastKnownTargetPosition = true;
            hostileLostSightEndTime = Time.time + HostileLostSightDuration;
            detectionScore = DetectionThreshold;
            detectedActor = newTarget;

            if ((crimes & NPCCrimeFlags.Assault) != 0) {
                activeAssaultCount = sameTarget ? activeAssaultCount + 1 : 1;
            } else if (!sameTarget) {
                activeAssaultCount = 0;
            }

            ApplyCombatWeaponState();
        }

        public void ClearTarget() {
            if (hostileActor != null) {
                lastKnownTargetPosition = hostileActor.transform.position;
                hasLastKnownTargetPosition = true;
            }

            target = null;
            hostileActor = null;
            activeHostilityCrimes = NPCCrimeFlags.None;
            activeAssaultCount = 0;

            if (aggressionState != NPCAggressionState.Dead) {
                EnterAlert(hasLastKnownTargetPosition ? lastKnownTargetPosition : transform.position);
            }
        }

        public void ReportCrime(Actor offender, Actor victim, NPCCrimeFlags crimes) {
            if (actor.IsDead || offender == null || offender == actor || offender.IsDead ||
                aggressionLevel == ActorAggressionLevel.Passive) {
                return;
            }

            if (victim != null && victim != actor && !ShouldObserveCrimeAgainst(victim)) {
                return;
            }

            SetTarget(offender, crimes);
        }

        private void UpdateHostile() {
            if (target == null || hostileActor == null) {
                ClearTarget();
                return;
            }

            if (hostileActor.IsDead) {
                ClearTarget();
                return;
            }

            TryForgiveCurrentHostility();

            if (target == null || hostileActor == null || aggressionState != NPCAggressionState.Hostile) {
                return;
            }

            ApplyCombatWeaponState();
            AimAtTarget();

            float distance = Vector3.Distance(transform.position, target.position);
            float currentAttackRange = combatController.GetCurrentAttackRange();
            bool meleeLike = combatController.IsCurrentWeaponMeleeLike();

            float desiredCombatRange = GetDesiredCombatRange(currentAttackRange, meleeLike);

            if (ShouldContinuePackageDuringCombat()) {
                packageInstance?.Tick(Time.deltaTime);
            } else if (ShouldAdvanceTowardTarget(distance, currentAttackRange, desiredCombatRange, meleeLike)) {
                if (agent.enabled && agent.isOnNavMesh) {
                    agent.isStopped = false;
                    agent.SetDestination(target.position);
                }
            } else if (ShouldBackAwayFromTarget(distance, currentAttackRange, desiredCombatRange, meleeLike)) {
                Vector3 awayDirection = transform.position - target.position;
                awayDirection.y = 0f;

                if (awayDirection.sqrMagnitude > 0.0001f) {
                    Vector3 destination = transform.position + awayDirection.normalized * Mathf.Min(2f, desiredCombatRange);

                    if (agent.enabled && agent.isOnNavMesh) {
                        agent.isStopped = false;
                        agent.SetDestination(destination);
                    }
                } else if (agent.enabled && agent.isOnNavMesh) {
                    agent.isStopped = true;
                }
            } else if (agent.enabled && agent.isOnNavMesh) {
                agent.isStopped = true;
            }

            if (TryStartReloadIfNeeded()) {
                return;
            }

            if (distance <= currentAttackRange && (meleeLike || CanSee(target))) {
                AttackTarget();
            }
        }

        private void AttackTarget() {
            if (Time.time < nextAttackAnimationTime) {
                return;
            }

            ApplyCombatWeaponState();

            if (TryStartReloadIfNeeded()) {
                return;
            }

            Quaternion accurateAimRotation = aimTransform.rotation;

            ApplyAccuracyPenalty();

            bool attackQueued = combatController.TryAttack(aimTransform);
            aimTransform.rotation = accurateAimRotation;

            if (!attackQueued) {
                TryStartReloadIfNeeded();
                return;
            }

            TriggerAttackAnimation();
            nextAttackAnimationTime = Time.time + 0.2f;
        }

        private bool TryStartReloadIfNeeded() {
            RefreshEquippedWeapon();

            if (equippedWeapon == null || equippedWeapon.WeaponAsset == null) {
                return false;
            }

            if (!equippedWeapon.NeedsAmmo) {
                return false;
            }

            return combatController.TryReload();
        }

        private void AimAtTarget() {
            Vector3 targetPoint = GetTargetPoint(target);

            Vector3 flatDirection = target.position - transform.position;
            flatDirection.y = 0f;

            if (flatDirection.sqrMagnitude > 0.0001f) {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(flatDirection.normalized, Vector3.up),
                    agent.angularSpeed * Time.deltaTime
                );
            }

            Transform attackOrigin = GetAttackOrigin();
            Vector3 aimDirection = targetPoint - attackOrigin.position;

            if (aimDirection.sqrMagnitude <= 0.0001f) {
                return;
            }

            aimTransform.position = attackOrigin.position;
            aimTransform.rotation = Quaternion.LookRotation(aimDirection.normalized, Vector3.up);
        }

        private void ApplyAccuracyPenalty() {
            if (accuracyPenaltyAngle <= 0f) {
                return;
            }

            Vector2 offset = Random.insideUnitCircle * accuracyPenaltyAngle;

            Quaternion penaltyRotation =
                Quaternion.AngleAxis(offset.x, aimTransform.up) *
                Quaternion.AngleAxis(-offset.y, aimTransform.right);

            Vector3 penalizedDirection = penaltyRotation * aimTransform.forward;

            if (penalizedDirection.sqrMagnitude <= 0.0001f) {
                return;
            }

            aimTransform.rotation = Quaternion.LookRotation(penalizedDirection.normalized, Vector3.up);
        }

        private Transform GetAttackOrigin() {
            RefreshEquippedWeapon();

            if (equippedWeapon != null && equippedWeapon.Muzzle != null) {
                return equippedWeapon.Muzzle;
            }

            return aimTransform;
        }

        private Vector3 GetTargetPoint(Transform targetTransform) {
            if (targetTransform == null) {
                Debug.LogError($"NpcAi on '{name}' tried to get a target point with no target transform.", this);
                return transform.position + Vector3.up * targetAimHeight;
            }

            Health targetHealth = targetTransform.GetComponentInParent<Health>();

            if (targetHealth != null) {
                CharacterController characterController = targetHealth.GetComponentInChildren<CharacterController>();

                if (characterController != null) {
                    return characterController.bounds.center;
                }

                Collider[] colliders = targetHealth.GetComponentsInChildren<Collider>();

                if (colliders.Length > 0) {
                    Bounds bounds = colliders[0].bounds;

                    for (int i = 1; i < colliders.Length; i++) {
                        bounds.Encapsulate(colliders[i].bounds);
                    }

                    return bounds.center;
                }
            }

            return targetTransform.position + Vector3.up * targetAimHeight;
        }

        private void OnHit(HitEvent hitEvent) {
            if (actor.IsDead || hitEvent.collider == null) {
                return;
            }

            Actor hitActor = hitEvent.collider.GetComponentInParent<Actor>();

            if (hitActor != actor) {
                return;
            }

            Actor sourceActor = hitEvent.source != null ? hitEvent.source.GetComponentInParent<Actor>() : null;

            if (sourceActor == null || sourceActor == actor || sourceActor.IsDead) {
                return;
            }

            lastKnownTargetPosition = sourceActor.transform.position;
            hasLastKnownTargetPosition = true;
            ReportCrime(sourceActor, actor, NPCCrimeFlags.Assault);
        }

        private void OnMurder(MurderEvent murderEvent) {
            if (actor.IsDead || murderEvent.victim == null || murderEvent.murderer == null ||
                murderEvent.murderer == actor) {
                return;
            }

            if (murderEvent.murderer != null) {
                lastKnownTargetPosition = murderEvent.murderer.transform.position;
                hasLastKnownTargetPosition = true;
            }

            ReportCrime(murderEvent.murderer, murderEvent.victim, NPCCrimeFlags.Murder);
        }

        private void RefreshEquippedWeapon() {
            if (equippedWeapon != null && equippedWeapon.IsEquippedVisual) {
                return;
            }

            equippedWeapon = null;

            WeaponComponent[] weaponComponents = GetComponentsInChildren<WeaponComponent>(true);

            for (int i = 0; i < weaponComponents.Length; i++) {
                if (!weaponComponents[i].IsEquippedVisual) {
                    continue;
                }

                equippedWeapon = weaponComponents[i];
                return;
            }
        }

        private float GetDesiredCombatRange(float currentAttackRange, bool meleeLike) {
            currentAttackRange = Mathf.Max(0.01f, currentAttackRange);

            if (meleeLike) {
                return Mathf.Max(0.5f, currentAttackRange * 0.75f);
            }

            float preferred = Mathf.Max(0.01f, preferredCombatRange);
            return Mathf.Clamp(preferred, Mathf.Min(1f, currentAttackRange), currentAttackRange * 0.9f);
        }

        private static bool ShouldAdvanceTowardTarget(
            float distance,
            float currentAttackRange,
            float desiredCombatRange,
            bool meleeLike
        ) {
            if (meleeLike) {
                return distance > desiredCombatRange;
            }

            return distance > currentAttackRange;
        }

        private static bool ShouldBackAwayFromTarget(
            float distance,
            float currentAttackRange,
            float desiredCombatRange,
            bool meleeLike
        ) {
            if (meleeLike) {
                return false;
            }

            return distance < desiredCombatRange * 0.65f;
        }
    }
}
