using UnityEngine;
using UnityEngine.Localization;

namespace Utconmaz.Characters {
    public enum StatusEffectDurationMode {
        Timed,
        Infinite
    }

    public enum StatusEffectStackMode {
        RefreshDuration,
        AddStack,
        IgnoreIfAlreadyPresent
    }

    [CreateAssetMenu(menuName = "UTCONMAZ/Characters/Status Effect")]
    public class StatusEffect : ScriptableObject {
        [Header("Info")]
        [Tooltip("Unique identifier for this status effect.")]
        public string id;

        [Tooltip("Localized display name shown in UI.")]
        public LocalizedString displayName;

        [Tooltip("Localized description shown in UI.")]
        public LocalizedString description;

        [Tooltip("Icon shown in the HUD/status effect tray.")]
        public Sprite icon;

        [Header("Duration")]
        [Tooltip("Whether this effect has a duration or persists until removed.")]
        public StatusEffectDurationMode durationMode = StatusEffectDurationMode.Timed;

        [Tooltip("Duration of the effect in seconds when duration mode is Timed.")]
        [Min(0f)] public float duration = 5f;

        [Tooltip("How the effect behaves when applied while already active.")]
        public StatusEffectStackMode stackMode = StatusEffectStackMode.RefreshDuration;

        [Tooltip("Maximum number of stacks this effect can reach.")]
        [Min(1)] public int maxStacks = 1;

        [Header("Static Modifiers")]
        [Tooltip("Stat modifiers applied while this effect is active.")]
        public StatModifier[] modifiers;

        [Header("Over Time")]
        [Tooltip("Stat changes applied every second while this effect is active.")]
        public StatDeltaOverTime[] deltasOverTime;

        public virtual void OnApplied(ActorStats actor, RuntimeStatusEffect instance) { }

        public virtual void OnRemoved(ActorStats actor, RuntimeStatusEffect instance) { }

        public virtual void OnTick(ActorStats actor, RuntimeStatusEffect instance, float deltaTime) {
            if (deltasOverTime == null) {
                return;
            }

            for (int i = 0; i < deltasOverTime.Length; i++) {
                StatDeltaOverTime delta = deltasOverTime[i];
                actor.ModifyCurrentValue(delta.statId, delta.amountPerSecond * deltaTime);
            }
        }
    }
}
