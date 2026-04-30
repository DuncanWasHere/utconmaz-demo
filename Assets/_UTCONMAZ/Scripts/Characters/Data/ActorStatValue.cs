using System;
using UnityEngine;

namespace Utconmaz.Characters {
    [Serializable]
    public struct ActorStatValue {
        [Tooltip("Stat represented by this entry.")]
        public StatId statId;

        [Tooltip("Base value before status effects are applied.")]
        public float baseValue;

        [Tooltip("Whether this stat should be read as a whole number by integer getter helpers.")]
        public bool wholeNumber;

        public ActorStatValue(StatId statId, float baseValue, bool wholeNumber) {
            this.statId = statId;
            this.baseValue = Mathf.Max(0f, baseValue);
            this.wholeNumber = wholeNumber;
        }
    }
}
