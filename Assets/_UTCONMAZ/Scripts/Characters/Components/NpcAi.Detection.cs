using System.Collections.Generic;
using UnityEngine;
using Utconmaz.Core;

namespace Utconmaz.Characters {
    public sealed partial class NpcAi {
        private void UpdateSenses() {
            if (Time.time < nextSenseTime) {
                return;
            }

            nextSenseTime = Time.time + SenseInterval;

            if (target != null && hostileActor != null) {
                UpdateCurrentTargetAwareness();
                TryForgiveCurrentHostility();
                return;
            }

            Actor packageTarget = FindPackageHostileActor();

            if (packageTarget != null) {
                SetTarget(packageTarget, NPCCrimeFlags.Intrusion);
                return;
            }

            Actor candidate = FindBestDetectedActor();

            if (candidate == null) {
                DecayDetectionScore();
                return;
            }

            float candidateScore = CalculateDetectionScore(candidate);

            if (candidate != detectedActor) {
                detectedActor = candidate;
                detectionScore = Mathf.Min(detectionScore, AlertThreshold);
            }

            detectionScore = Mathf.MoveTowards(
                detectionScore,
                candidateScore,
                DetectionGainRate * SenseInterval
            );

            if (detectionScore >= DetectionThreshold) {
                SetTarget(candidate, GetHostilityCrimeForDetectedActor(candidate));
                return;
            }

            if (detectionScore >= AlertThreshold) {
                EnterAlert(candidate.transform.position);
            }
        }

        private void UpdateAlert() {
            if (target != null || hostileActor != null) {
                aggressionState = NPCAggressionState.Hostile;
                return;
            }

            ApplyCombatWeaponState();

            if (Time.time >= alertEndTime) {
                ClearAlert();
                return;
            }

            if (!hasLastKnownTargetPosition) {
                StopMoving();
                return;
            }

            if (agent.enabled && agent.isOnNavMesh && Time.time >= nextSearchMoveTime) {
                agent.isStopped = false;
                agent.SetDestination(lastKnownTargetPosition);
                nextSearchMoveTime = Time.time + SearchRepathInterval;
            }

            Vector3 flatOffset = lastKnownTargetPosition - transform.position;
            flatOffset.y = 0f;

            if (flatOffset.sqrMagnitude <= SearchPointTolerance * SearchPointTolerance) {
                hasLastKnownTargetPosition = false;
                StopMoving();
            }
        }

        private void EnterAlert(Vector3 position) {
            if (aggressionState == NPCAggressionState.Dead) {
                return;
            }

            target = null;
            hostileActor = null;
            activeHostilityCrimes = NPCCrimeFlags.None;
            activeAssaultCount = 0;

            aggressionState = NPCAggressionState.Alert;
            lastKnownTargetPosition = position;
            hasLastKnownTargetPosition = true;
            alertEndTime = Time.time + AlertDuration;
            nextSearchMoveTime = 0f;
            ApplyCombatWeaponState();
        }

        private void ClearAlert() {
            if (aggressionState == NPCAggressionState.Dead) {
                return;
            }

            target = null;
            hostileActor = null;
            activeHostilityCrimes = NPCCrimeFlags.None;
            activeAssaultCount = 0;
            detectedActor = null;
            detectionScore = 0f;
            hasLastKnownTargetPosition = false;
            alertEndTime = 0f;
            nextSearchMoveTime = 0f;
            aggressionState = NPCAggressionState.Idle;
            ApplyNonCombatWeaponState();
        }

        private void UpdateCurrentTargetAwareness() {
            if (hostileActor == null || hostileActor.IsDead) {
                ClearTarget();
                return;
            }

            if (CanSee(hostileActor.transform)) {
                lastKnownTargetPosition = hostileActor.transform.position;
                hasLastKnownTargetPosition = true;
                hostileLostSightEndTime = Time.time + HostileLostSightDuration;
                detectionScore = DetectionThreshold;
                return;
            }

            if (Time.time < hostileLostSightEndTime) {
                return;
            }

            EnterAlert(lastKnownTargetPosition);
        }

        private Actor FindPackageHostileActor() {
            if (package == null) {
                return null;
            }

            if (package is AmbushNpcAiPackage ambush) {
                return FindAmbushTarget(ambush);
            }

            if (package is GuardNpcAiPackage guard) {
                return FindGuardIntruder(guard);
            }

            return null;
        }

        private Actor FindAmbushTarget(AmbushNpcAiPackage ambush) {
            Transform ambushTransform = ambush.AmbushLocation.ResolveTransform(this);
            Vector3 ambushCenter = ambushTransform != null ? ambushTransform.position : ambush.AmbushLocation.ResolvePosition(this);
            float radius = Mathf.Max(0f, ambush.AmbushRadius);

            if (radius <= 0f) {
                return null;
            }

            Collider[] colliders = Physics.OverlapSphere(ambushCenter, radius, targetLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < colliders.Length; i++) {
                Actor candidate = colliders[i].GetComponentInParent<Actor>();

                if (candidate == null || candidate == actor || candidate.IsDead) {
                    continue;
                }

                if (!ambush.AmbushTarget.Matches(candidate.gameObject)) {
                    continue;
                }

                if (!ShouldBecomeHostileTo(candidate)) {
                    continue;
                }

                return candidate;
            }

            return null;
        }

        private Actor FindGuardIntruder(GuardNpcAiPackage guard) {
            if (!guard.WarnBehavior || aggressionLevel == ActorAggressionLevel.Passive) {
                return null;
            }

            Vector3 center = ResolveGuardCenter(guard);
            float radius = Mathf.Max(0f, guard.GuardRadius);

            if (radius <= 0f) {
                return null;
            }

            Collider[] colliders = Physics.OverlapSphere(center, radius, targetLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < colliders.Length; i++) {
                Actor candidate = colliders[i].GetComponentInParent<Actor>();

                if (candidate == null || candidate == actor || candidate.IsDead) {
                    continue;
                }

                if (IsFriendlyOrAllied(candidate)) {
                    continue;
                }

                return candidate;
            }

            return null;
        }

        private Vector3 ResolveGuardCenter(GuardNpcAiPackage guard) {
            Transform guardLocation = guard.GuardLocation.ResolveTransform(this);

            if (guardLocation != null) {
                return guardLocation.position;
            }

            Transform guardedReference = guard.GuardedReference.ResolveTransform(this);

            if (guardedReference != null) {
                return guardedReference.position;
            }

            return transform.position;
        }

        private Actor FindBestDetectedActor() {
            float radius = Mathf.Max(SightRange, Mathf.Max(HearingRange, aggroRadius));
            Collider[] colliders = Physics.OverlapSphere(transform.position, radius, targetLayers, QueryTriggerInteraction.Ignore);

            Actor bestCandidate = null;
            float bestScore = 0f;

            for (int i = 0; i < colliders.Length; i++) {
                Actor candidate = colliders[i].GetComponentInParent<Actor>();

                if (candidate == null || candidate == actor || candidate.IsDead) {
                    continue;
                }

                if (!ShouldBecomeHostileTo(candidate)) {
                    continue;
                }

                float score = CalculateDetectionScore(candidate);

                if (score <= bestScore) {
                    continue;
                }

                bestScore = score;
                bestCandidate = candidate;
            }

            return bestCandidate;
        }

        private void DecayDetectionScore() {
            detectionScore = Mathf.MoveTowards(
                detectionScore,
                0f,
                DetectionLossRate * SenseInterval
            );

            if (detectionScore <= 0f) {
                detectedActor = null;
            }
        }

        private float CalculateDetectionScore(Actor candidate) {
            Vector3 observerPosition = GetAttackOrigin().position;
            Vector3 targetPoint = GetTargetPoint(candidate.transform);
            Vector3 offset = targetPoint - observerPosition;
            float distance = offset.magnitude;

            if (distance <= 0.001f) {
                return DetectionThreshold;
            }

            bool canSeeCandidate = HasLineOfSight(candidate.transform, observerPosition, targetPoint, distance);
            float sightScore = canSeeCandidate ? CalculateSightScore(offset, distance) : 0f;
            float soundScore = CalculateSoundScore(candidate, distance);
            float aggroScore = CalculateAggroRadiusScore(candidate);

            return Mathf.Max(sightScore + soundScore, aggroScore);
        }

        private float CalculateSightScore(Vector3 offset, float distance) {
            if (distance > SightRange) {
                return 0f;
            }

            if (distance <= ImmediateDetectionDistance) {
                return DetectionThreshold;
            }

            Vector3 flatDirection = offset;
            flatDirection.y = 0f;

            float angleFactor = 1f;

            if (flatDirection.sqrMagnitude > 0.0001f) {
                float angle = Vector3.Angle(transform.forward, flatDirection.normalized);
                float halfFieldOfView = FieldOfView * 0.5f;

                if (angle > halfFieldOfView) {
                    return 0f;
                }

                angleFactor = Mathf.Lerp(1f, 0.35f, angle / halfFieldOfView);
            }

            float distanceFactor = 1f - Mathf.Clamp01(distance / SightRange);
            return Mathf.Lerp(15f, 125f, distanceFactor) * angleFactor;
        }

        private float CalculateSoundScore(Actor candidate, float distance) {
            if (distance > HearingRange) {
                return 0f;
            }

            ActorMotor candidateMotor = candidate.Motor;
            float speed = candidateMotor != null ? candidateMotor.Velocity.magnitude : 0f;

            if (speed <= 0.05f) {
                return 0f;
            }

            float distanceFactor = 1f - Mathf.Clamp01(distance / HearingRange);
            float movementFactor = Mathf.Clamp01(speed / 4f);
            float crouchFactor = candidateMotor != null && candidateMotor.IsCrouched ? 0.35f : 1f;

            return Mathf.Lerp(8f, 65f, distanceFactor) * movementFactor * crouchFactor;
        }

        private float CalculateAggroRadiusScore(Actor candidate) {
            if (aggroRadius <= 0f) {
                return 0f;
            }

            float distance = Vector3.Distance(transform.position, candidate.transform.position);

            if (distance > aggroRadius) {
                return 0f;
            }

            return DetectionThreshold;
        }

        private bool HasLineOfSight(Transform candidate, Vector3 origin, Vector3 targetPoint, float distance) {
            Vector3 direction = targetPoint - origin;

            if (direction.sqrMagnitude <= 0.0001f) {
                return true;
            }

            if (!Physics.Raycast(origin, direction.normalized, out RaycastHit hit, distance, obstructionLayers, QueryTriggerInteraction.Ignore)) {
                return true;
            }

            Health hitHealth = hit.collider.GetComponentInParent<Health>();
            Health candidateHealth = candidate.GetComponentInParent<Health>();

            return hitHealth == candidateHealth;
        }

        private bool ShouldBecomeHostileTo(Actor candidate) {
            switch (aggressionLevel) {
                case ActorAggressionLevel.Passive:
                case ActorAggressionLevel.Defensive:
                    return false;

                case ActorAggressionLevel.Aggressive:
                    return GetFactionStanceToward(candidate) == FactionStance.Hostile;

                case ActorAggressionLevel.VeryAggressive:
                    return !IsFriendlyOrAllied(candidate);

                case ActorAggressionLevel.Frenzied:
                    return true;

                default:
                    return false;
            }
        }

        private NPCCrimeFlags GetHostilityCrimeForDetectedActor(Actor candidate) {
            if (aggroRadius <= 0f) {
                return NPCCrimeFlags.Scripted;
            }

            float distance = Vector3.Distance(transform.position, candidate.transform.position);
            return distance <= aggroRadius ? NPCCrimeFlags.Intrusion : NPCCrimeFlags.Scripted;
        }

        private void TryForgiveCurrentHostility() {
            if (hostileActor == null || activeHostilityCrimes == NPCCrimeFlags.None) {
                return;
            }

            if ((activeHostilityCrimes & unforgivableCrimes) != 0) {
                return;
            }

            NPCCrimeFlags remainingCrimes = activeHostilityCrimes;

            if ((remainingCrimes & NPCCrimeFlags.Intrusion) != 0 && CanForgiveIntrusion(hostileActor)) {
                remainingCrimes &= ~NPCCrimeFlags.Intrusion;
            }

            if ((remainingCrimes & NPCCrimeFlags.Assault) != 0 && CanForgiveAssault(hostileActor)) {
                remainingCrimes &= ~NPCCrimeFlags.Assault;
            }

            activeHostilityCrimes = remainingCrimes;

            if (activeHostilityCrimes == NPCCrimeFlags.None) {
                ClearTarget();
            }
        }

        private bool CanForgiveIntrusion(Actor offender) {
            if ((forgivableCrimes & NPCCrimeFlags.Intrusion) == 0) {
                return false;
            }

            if (package is GuardNpcAiPackage guard) {
                return Vector3.Distance(ResolveGuardCenter(guard), offender.transform.position) > guard.GuardRadius;
            }

            if (aggroRadius <= 0f) {
                return false;
            }

            return Vector3.Distance(transform.position, offender.transform.position) > aggroRadius;
        }

        private bool CanForgiveAssault(Actor offender) {
            if ((forgivableCrimes & NPCCrimeFlags.Assault) == 0) {
                return false;
            }

            if (activeAssaultCount != 1) {
                return false;
            }

            return offender.CombatController.IsHolstered;
        }

        private bool CanSee(Transform candidate) {
            Transform attackOrigin = GetAttackOrigin();
            Vector3 origin = attackOrigin.position;
            Vector3 targetPoint = GetTargetPoint(candidate);
            Vector3 direction = targetPoint - origin;
            float distance = direction.magnitude;

            if (distance > SightRange) {
                return false;
            }

            Vector3 flatDirection = direction;
            flatDirection.y = 0f;

            if (flatDirection.sqrMagnitude > 0.0001f) {
                float angle = Vector3.Angle(transform.forward, flatDirection.normalized);

                if (angle > FieldOfView * 0.5f) {
                    return false;
                }
            }

            return HasLineOfSight(candidate, origin, targetPoint, distance);
        }

        private bool ShouldObserveCrimeAgainst(Actor victim) {
            if (victim == null || victim == actor) {
                return true;
            }

            switch (factionResponsibility) {
                case NPCFactionResponsibility.Nobody:
                    return false;

                case NPCFactionResponsibility.Allies:
                    return GetFactionStanceToward(victim) == FactionStance.Ally;

                case NPCFactionResponsibility.FriendsAndAllies:
                    FactionStance stance = GetFactionStanceToward(victim);
                    return stance == FactionStance.Ally || stance == FactionStance.Friendly;

                default:
                    return false;
            }
        }

        private FactionStance GetFactionStanceToward(Actor otherActor) {
            if (otherActor == null) {
                return FactionStance.Neutral;
            }

            IReadOnlyList<Faction> selfFactions = actor.Factions;
            IReadOnlyList<Faction> otherFactions = otherActor.Factions;

            if (selfFactions == null || otherFactions == null || selfFactions.Count == 0 || otherFactions.Count == 0) {
                return FactionStance.Neutral;
            }

            FactionStance bestStance = FactionStance.Neutral;

            for (int i = 0; i < selfFactions.Count; i++) {
                Faction selfFaction = selfFactions[i];

                if (selfFaction == null) {
                    continue;
                }

                for (int j = 0; j < otherFactions.Count; j++) {
                    Faction otherFaction = otherFactions[j];

                    if (otherFaction == null) {
                        continue;
                    }

                    FactionStance stance = selfFaction.GetRelationTo(otherFaction);

                    if (stance == FactionStance.Hostile) {
                        return FactionStance.Hostile;
                    }

                    if ((int)stance > (int)bestStance) {
                        bestStance = stance;
                    }
                }
            }

            return bestStance;
        }

        private bool IsFriendlyOrAllied(Actor otherActor) {
            FactionStance stance = GetFactionStanceToward(otherActor);
            return stance == FactionStance.Friendly || stance == FactionStance.Ally;
        }
    }
}
