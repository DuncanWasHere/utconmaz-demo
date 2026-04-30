using System;
using UnityEngine;

namespace Utconmaz.Characters {
    public enum StatModifierOperation {
        Add,
        Multiply,
        Override
    }

    [Serializable]
    public struct StatModifier {
        [Tooltip("Stat affected by this modifier.")]
        public StatId statId;

        [Tooltip("How this modifier changes the stat.")]
        public StatModifierOperation operation;

        [Tooltip(
            "Modifier value. Add uses raw stat points, Multiply uses a multiplier, Override replaces the final value.")]
        public float value;
    }

    [Serializable]
    public struct StatDeltaOverTime {
        [Tooltip("Stat changed every second while the status effect is active.")]
        public StatId statId;

        [Tooltip("Amount applied per second. Negative values drain, positive values restore.")]
        public float amountPerSecond;
    }
}
