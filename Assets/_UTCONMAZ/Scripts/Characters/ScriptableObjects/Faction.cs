using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

namespace Utconmaz.Characters {
    public enum FactionStance {
        Ally = 2,
        Friendly = 1,
        Neutral = 0,
        Hostile = -1
    }

    [Serializable]
    public struct FactionRelation {
        [Tooltip("Faction this relation applies to.")]
        public Faction other;

        [Tooltip("Default stance toward the other faction.")]
        public FactionStance stance;
    }

    [CreateAssetMenu(menuName = "UTCONMAZ/Characters/Faction")]
    public sealed class Faction : ScriptableObject {
        [Header("Identity")]
        [Tooltip("Display name used for this faction.")]
        [SerializeField] private LocalizedString displayName;

        [Header("Relations")]
        [Tooltip("Default faction relations authored for this faction.")]
        [SerializeField] private List<FactionRelation> relations = new();

        private Dictionary<Faction, FactionStance> relationCache;

        public LocalizedString DisplayName => displayName;
        public IReadOnlyList<FactionRelation> Relations => relations;

#if UNITY_EDITOR
        private void OnValidate() {
            RebuildCache();
        }
#endif

        public FactionStance GetRelationTo(Faction other) {
            if (other == null || other == this) {
                return FactionStance.Neutral;
            }

            EnsureCache();

            return relationCache.TryGetValue(other, out FactionStance stance)
                ? stance
                : FactionStance.Neutral;
        }

        private void EnsureCache() {
            if (relationCache == null) {
                RebuildCache();
            }
        }

        private void RebuildCache() {
            relationCache = new Dictionary<Faction, FactionStance>(relations.Count);

            for (int i = 0; i < relations.Count; i++) {
                FactionRelation relation = relations[i];

                if (relation.other == null || relation.other == this) {
                    continue;
                }

                relationCache[relation.other] = relation.stance;
            }
        }
    }
}
