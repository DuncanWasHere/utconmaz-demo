using System;
using System.Collections.Generic;
using UnityEngine;
using Utconmaz.Core;
using Utconmaz.Items;

namespace Utconmaz.Characters {
    [RequireComponent(typeof(Health))]
    public class ActorStats : MonoBehaviour {
        private const float MaxWeaponSway = 180f;
        private const float MovementWeaponSway = 100f;
        private const float LookWeaponSway = 50f;
        private const float WeaponSwayIncrease = 60f;
        private const float WeaponSwayRecovery = 5f;
        private const float WeaponRecoilSwayMultiplier = 2f;
        private const float MartialWeaponSwayReduction = 0.35f;

        private Vector3 previousWeaponSwayPosition;
        private Quaternion previousWeaponSwayRotation;
        private float currentWeaponSway;
        private float recoilWeaponSway;
        private bool hasPreviousWeaponSwayPosition;
        private bool hasPreviousWeaponSwayRotation;

        [Header("Stamina")]
        [Tooltip("Current stamina. Clamped between 0 and maximum stamina.")]
        [SerializeField] private float stamina = 100f;

        [Tooltip("Maximum stamina before status effects.")]
        [SerializeField] private float maxStamina = 100f;

        [Header("Movement")]
        [Tooltip("Base movement speed before status effects.")]
        [SerializeField] private float moveSpeed = 4f;

        [Header("Attributes And Skills")]
        [Tooltip("Base stat values before status effects. Core runtime stats are stored in dedicated fields/components.")]
        [SerializeField] private List<ActorStatValue> stats = new();

        [Header("Status Effects")]
        [Tooltip("Status effects active when this actor starts.")]
        [SerializeField] private List<StatusEffect> startingStatusEffects = new();

        private readonly List<RuntimeStatusEffect> activeStatusEffects = new();

        private Health health;

        public Health Health => health;
        public IReadOnlyList<RuntimeStatusEffect> ActiveStatusEffects => activeStatusEffects;

        public float Stamina => stamina;
        public float MaxStamina => GetValue(StatId.MaxStamina);
        public float NormalizedStamina => MaxStamina <= 0f ? 0f : Mathf.Clamp01(stamina / MaxStamina);

        public event Action StatsChanged;
        public event Action StatusEffectsChanged;

        private void Awake() {
            health = GetComponent<Health>();
            EnsureDefaultStats();
            ClampCurrentValues();
        }

        private void Start() {
            for (int i = 0; i < startingStatusEffects.Count; i++) {
                AddStatusEffect(startingStatusEffects[i]);
            }
        }

        private void Update() {
            RecoverWeaponSway(Time.deltaTime);
            TickStatusEffects(Time.deltaTime);
        }

        private void OnValidate() {
            maxStamina = Mathf.Max(1f, maxStamina);
            stamina = Mathf.Clamp(stamina, 0f, maxStamina);
            moveSpeed = Mathf.Max(0f, moveSpeed);

            EnsureDefaultStats();

            for (int i = 0; i < stats.Count; i++) {
                ActorStatValue stat = stats[i];
                stat.baseValue = Mathf.Max(0f, stat.baseValue);
                stat.wholeNumber = IsWholeNumberStat(stat.statId);
                stats[i] = stat;
            }
        }

        public float GetBaseValue(StatId statId) {
            switch (statId) {
                case StatId.Health:
                    return health.CurrentHealth;

                case StatId.MaxHealth:
                    return health.MaxHealth;

                case StatId.Stamina:
                    return stamina;

                case StatId.MaxStamina:
                    return maxStamina;

                case StatId.MoveSpeed:
                    return moveSpeed;

                default:
                    int index = GetStatIndex(statId);
                    return index >= 0 ? stats[index].baseValue : 0f;
            }
        }

        public float GetValue(StatId statId) {
            float value = GetBaseValue(statId);
            float additive = 0f;
            float multiplier = 1f;
            bool hasOverride = false;
            float overrideValue = 0f;

            for (int i = 0; i < activeStatusEffects.Count; i++) {
                RuntimeStatusEffect runtimeEffect = activeStatusEffects[i];
                StatusEffect effect = runtimeEffect.Asset;

                if (effect == null || effect.modifiers == null) {
                    continue;
                }

                for (int j = 0; j < effect.modifiers.Length; j++) {
                    StatModifier modifier = effect.modifiers[j];

                    if (modifier.statId != statId) {
                        continue;
                    }

                    float scaledValue = modifier.value * runtimeEffect.Stacks;

                    switch (modifier.operation) {
                        case StatModifierOperation.Add:
                            additive += scaledValue;
                            break;

                        case StatModifierOperation.Multiply:
                            multiplier *= Mathf.Max(0f, scaledValue);
                            break;

                        case StatModifierOperation.Override:
                            hasOverride = true;
                            overrideValue = Mathf.Max(0f, scaledValue);
                            break;
                    }
                }
            }

            value = (value + additive) * multiplier;

            if (hasOverride) {
                value = overrideValue;
            }

            return Mathf.Max(0f, value);
        }

        public int GetIntValue(StatId statId) {
            return Mathf.RoundToInt(GetValue(statId));
        }

        public int GetBaseIntValue(StatId statId) {
            return Mathf.RoundToInt(GetBaseValue(statId));
        }

        public void SetBaseValue(StatId statId, float value) {
            value = Mathf.Max(0f, value);

            switch (statId) {
                case StatId.Health:
                    health.SetCurrentHealth(value);
                    StatsChanged?.Invoke();
                    return;

                case StatId.MaxHealth:
                    health.SetMaxHealth(value, false);
                    StatsChanged?.Invoke();
                    return;

                case StatId.Stamina:
                    stamina = Mathf.Clamp(value, 0f, MaxStamina);
                    StatsChanged?.Invoke();
                    return;

                case StatId.MaxStamina:
                    maxStamina = Mathf.Max(1f, value);
                    stamina = Mathf.Clamp(stamina, 0f, MaxStamina);
                    StatsChanged?.Invoke();
                    return;

                case StatId.MoveSpeed:
                    moveSpeed = value;
                    StatsChanged?.Invoke();
                    return;
            }

            int index = GetOrCreateStatIndex(statId);
            ActorStatValue stat = stats[index];
            stat.baseValue = value;
            stat.wholeNumber = IsWholeNumberStat(statId);
            stats[index] = stat;

            StatsChanged?.Invoke();
        }

        public void ModifyBaseValue(StatId statId, float delta) {
            SetBaseValue(statId, GetBaseValue(statId) + delta);
        }

        public void ModifyCurrentValue(StatId statId, float delta) {
            switch (statId) {
                case StatId.Health:
                    if (delta < 0f) {
                        health.Damage(-delta);
                    } else {
                        health.Heal(delta);
                    }

                    StatsChanged?.Invoke();
                    return;

                case StatId.Stamina:
                    stamina = Mathf.Clamp(stamina + delta, 0f, MaxStamina);
                    StatsChanged?.Invoke();
                    return;

                default:
                    ModifyBaseValue(statId, delta);
                    return;
            }
        }

        public void UpdateWeaponSway(WeaponComponent weaponComponent, Transform aimTransform, float deltaTime) {
            if (weaponComponent == null) {
                currentWeaponSway = 0f;
                recoilWeaponSway = 0f;
                hasPreviousWeaponSwayPosition = false;
                hasPreviousWeaponSwayRotation = false;
                return;
            }

            float movementSway = GetMovementWeaponSway(deltaTime);
            float lookSway = GetLookWeaponSway(aimTransform, deltaTime);
            float martialReduction = GetValue(StatId.Martial) * MartialWeaponSwayReduction;

            float targetSway = movementSway + lookSway + recoilWeaponSway - martialReduction;
            targetSway = Mathf.Clamp(targetSway, 0f, MaxWeaponSway);

            float rate = targetSway > currentWeaponSway ? WeaponSwayIncrease : WeaponSwayRecovery;
            currentWeaponSway = Mathf.MoveTowards(currentWeaponSway, targetSway, rate * deltaTime);

            weaponComponent.SetSway(currentWeaponSway, MaxWeaponSway);
        }

        public void AddWeaponRecoil(WeaponItem weaponItem) {
            if (weaponItem == null) {
                return;
            }

            recoilWeaponSway = Mathf.Clamp(recoilWeaponSway + weaponItem.recoil * WeaponRecoilSwayMultiplier, 0f,
                MaxWeaponSway);
            StatsChanged?.Invoke();
        }

        public void AddWeaponRecoil(float recoil) {
            if (recoil <= 0f) {
                return;
            }

            recoilWeaponSway = Mathf.Clamp(recoilWeaponSway + recoil * WeaponRecoilSwayMultiplier, 0f, MaxWeaponSway);
            StatsChanged?.Invoke();
        }

        public float GetCurrentWeaponSway() {
            return currentWeaponSway;
        }

        public float GetMaxWeaponSway() {
            return MaxWeaponSway;
        }

        public void AddStatusEffect(StatusEffect effect) {
            if (effect == null) {
                Debug.LogError($"ActorStats on '{name}' tried to add a null status effect.", this);
                return;
            }

            RuntimeStatusEffect existing = GetRuntimeEffect(effect);

            if (existing != null) {
                switch (effect.stackMode) {
                    case StatusEffectStackMode.RefreshDuration:
                        existing.Refresh();
                        break;

                    case StatusEffectStackMode.AddStack:
                        existing.AddStack();
                        break;

                    case StatusEffectStackMode.IgnoreIfAlreadyPresent:
                        return;
                }

                StatsChanged?.Invoke();
                StatusEffectsChanged?.Invoke();
                return;
            }

            RuntimeStatusEffect runtimeEffect = new(effect);
            activeStatusEffects.Add(runtimeEffect);

            effect.OnApplied(this, runtimeEffect);

            StatsChanged?.Invoke();
            StatusEffectsChanged?.Invoke();
        }

        public void RemoveStatusEffect(StatusEffect effect) {
            if (effect == null) {
                return;
            }

            RuntimeStatusEffect runtimeEffect = GetRuntimeEffect(effect);

            if (runtimeEffect == null) {
                return;
            }

            activeStatusEffects.Remove(runtimeEffect);
            effect.OnRemoved(this, runtimeEffect);

            StatsChanged?.Invoke();
            StatusEffectsChanged?.Invoke();
        }

        public bool HasStatusEffect(StatusEffect effect) {
            return GetRuntimeEffect(effect) != null;
        }

        public void EnsureDefaultStats() {
            EnsureStat(StatId.MaxCarryWeight, 100f);

            EnsureStat(StatId.Websense, 0f);
            EnsureStat(StatId.Numerology, 0f);
            EnsureStat(StatId.Engineering, 0f);
            EnsureStat(StatId.Comprehension, 0f);
            EnsureStat(StatId.Inquisition, 0f);
            EnsureStat(StatId.Clairvoyance, 0f);

            EnsureStat(StatId.SilverTongue, 0f);
            EnsureStat(StatId.Astrology, 0f);
            EnsureStat(StatId.SleightOfHand, 0f);
            EnsureStat(StatId.FalseFace, 0f);
            EnsureStat(StatId.Convenance, 0f);
            EnsureStat(StatId.Puppetmastery, 0f);

            EnsureStat(StatId.Pursuance, 0f);
            EnsureStat(StatId.Animism, 0f);
            EnsureStat(StatId.Wayfare, 0f);
            EnsureStat(StatId.Remediation, 0f);
            EnsureStat(StatId.Instinct, 0f);
            EnsureStat(StatId.Vision, 0f);

            EnsureStat(StatId.Brawn, 0f);
            EnsureStat(StatId.Wildfire, 0f);
            EnsureStat(StatId.Discipline, 0f);
            EnsureStat(StatId.Martial, 0f);
            EnsureStat(StatId.Olympics, 0f);
            EnsureStat(StatId.Tango, 0f);
        }

        private RuntimeStatusEffect GetRuntimeEffect(StatusEffect effect) {
            for (int i = 0; i < activeStatusEffects.Count; i++) {
                if (activeStatusEffects[i].Asset == effect) {
                    return activeStatusEffects[i];
                }
            }

            return null;
        }

        private void TickStatusEffects(float deltaTime) {
            if (activeStatusEffects.Count == 0) {
                return;
            }

            bool removedAny = false;

            for (int i = activeStatusEffects.Count - 1; i >= 0; i--) {
                RuntimeStatusEffect runtimeEffect = activeStatusEffects[i];

                runtimeEffect.Tick(this, deltaTime);

                if (!runtimeEffect.IsExpired) {
                    continue;
                }

                activeStatusEffects.RemoveAt(i);
                runtimeEffect.Asset.OnRemoved(this, runtimeEffect);
                removedAny = true;
            }

            ClampCurrentValues();
            StatsChanged?.Invoke();

            if (removedAny) {
                StatusEffectsChanged?.Invoke();
            }
        }

        private void RecoverWeaponSway(float deltaTime) {
            if (recoilWeaponSway <= 0f) {
                return;
            }

            recoilWeaponSway = Mathf.Max(0f, recoilWeaponSway - WeaponSwayRecovery * deltaTime);
            StatsChanged?.Invoke();
        }

        private float GetMovementWeaponSway(float deltaTime) {
            if (deltaTime <= 0f) {
                return 0f;
            }

            if (!hasPreviousWeaponSwayPosition) {
                previousWeaponSwayPosition = transform.position;
                hasPreviousWeaponSwayPosition = true;
                return 0f;
            }

            Vector3 currentPosition = transform.position;
            float speed = (currentPosition - previousWeaponSwayPosition).magnitude / deltaTime;
            previousWeaponSwayPosition = currentPosition;

            float maxSpeed = Mathf.Max(0.01f, GetValue(StatId.MoveSpeed));
            float movementAmount = Mathf.Clamp01(speed / maxSpeed);

            return MovementWeaponSway * movementAmount;
        }

        private float GetLookWeaponSway(Transform aimTransform, float deltaTime) {
            if (aimTransform == null || deltaTime <= 0f) {
                return 0f;
            }

            if (!hasPreviousWeaponSwayRotation) {
                previousWeaponSwayRotation = aimTransform.rotation;
                hasPreviousWeaponSwayRotation = true;
                return 0f;
            }

            float angle = Quaternion.Angle(previousWeaponSwayRotation, aimTransform.rotation);
            previousWeaponSwayRotation = aimTransform.rotation;

            float angularSpeed = angle / deltaTime;
            float lookAmount = Mathf.Clamp01(angularSpeed / 180f);

            return LookWeaponSway * lookAmount;
        }

        private int GetStatIndex(StatId statId) {
            for (int i = 0; i < stats.Count; i++) {
                if (stats[i].statId == statId) {
                    return i;
                }
            }

            return -1;
        }

        private int GetOrCreateStatIndex(StatId statId) {
            int index = GetStatIndex(statId);

            if (index >= 0) {
                return index;
            }

            stats.Add(new ActorStatValue(statId, 0f, IsWholeNumberStat(statId)));
            return stats.Count - 1;
        }

        private static bool IsWholeNumberStat(StatId statId) {
            switch (statId) {
                case StatId.Websense:
                case StatId.Numerology:
                case StatId.Engineering:
                case StatId.Comprehension:
                case StatId.Inquisition:
                case StatId.Clairvoyance:
                case StatId.SilverTongue:
                case StatId.Astrology:
                case StatId.SleightOfHand:
                case StatId.FalseFace:
                case StatId.Convenance:
                case StatId.Puppetmastery:
                case StatId.Pursuance:
                case StatId.Animism:
                case StatId.Wayfare:
                case StatId.Remediation:
                case StatId.Instinct:
                case StatId.Vision:
                case StatId.Brawn:
                case StatId.Wildfire:
                case StatId.Discipline:
                case StatId.Martial:
                case StatId.Olympics:
                case StatId.Tango:
                    return true;

                default:
                    return false;
            }
        }

        private static bool IsAuthoredActorStat(StatId statId) {
            switch (statId) {
                case StatId.Health:
                case StatId.MaxHealth:
                case StatId.Stamina:
                case StatId.MaxStamina:
                case StatId.MoveSpeed:
                    return false;

                default:
                    return true;
            }
        }

        private void ClampCurrentValues() {
            stamina = Mathf.Clamp(stamina, 0f, MaxStamina);
        }

        private void EnsureStat(StatId statId, float defaultValue) {
            if (!IsAuthoredActorStat(statId)) {
                return;
            }

            if (GetStatIndex(statId) >= 0) {
                return;
            }

            stats.Add(new ActorStatValue(statId, defaultValue, IsWholeNumberStat(statId)));
        }
    }
}
