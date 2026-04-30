using UnityEngine;

namespace Utconmaz.Characters {
    public readonly struct DeathEvent {
        public readonly Actor actor;
        public readonly GameObject actorObject;

        public DeathEvent(Actor actor, GameObject actorObject) {
            this.actor = actor;
            this.actorObject = actorObject;
        }
    }
}
