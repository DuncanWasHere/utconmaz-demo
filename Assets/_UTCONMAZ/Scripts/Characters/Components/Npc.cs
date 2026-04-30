using UnityEngine;

namespace Utconmaz.Characters {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Actor))]
    public sealed class Npc : MonoBehaviour {
        [Header("Persistence")]
        [Tooltip("Whether this NPC can reset to its editor state after enough unloaded time has passed.")]
        [SerializeField]
        private bool respawningEnabled;

        [Tooltip("Whether this NPC's corpse can be removed from the loaded scene after enough time has passed.")]
        [SerializeField]
        private bool corpseCleanupEnabled = true;

        private Actor actor;

        public Actor Actor => actor;
        public bool RespawningEnabled => respawningEnabled;
        public bool CorpseCleanupEnabled => corpseCleanupEnabled;

        private void Awake() {
            actor = GetComponent<Actor>();
        }

        public bool ShouldRespawn() {
            return respawningEnabled;
        }

        public bool ShouldCleanupCorpse() {
            return !respawningEnabled && corpseCleanupEnabled;
        }
    }
}
