using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

namespace Utconmaz.Core {
    [DisallowMultipleComponent]
    public class Interactable : MonoBehaviour {
        [Tooltip("Optional transform used as the anchor for the floating interaction prompt.")]
        public Transform promptAnchor;

        [Tooltip("Offset in world units from the prompt anchor used for the floating interaction prompt.")]
        public Vector3 promptOffset = new(0f, 0.2f, 0f);

        [Tooltip("Interactions available on this interactable.")] [SerializeField]
        private List<Interaction> interactions = new();

        public IReadOnlyList<Interaction> Interactions => interactions;

        public int GetInteractionIndex(string id) {
            for (var i = 0; i < interactions.Count; i++) {
                var candidate = interactions[i];

                if (string.Equals(candidate.Id, id, StringComparison.Ordinal)) {
                    return i;
                }
            }

            return -1;
        }

        public Interaction GetInteraction(string id) {
            for (var i = 0; i < interactions.Count; i++) {
                var candidate = interactions[i];

                if (string.Equals(candidate.Id, id, StringComparison.Ordinal)) {
                    return candidate;
                }
            }

            return null;
        }

        public void NotifyFocusEntered() {
            GameplayEvents.Raise(new InteractionFocusEnteredEvent(this));
        }

        public void NotifyFocusExited() {
            GameplayEvents.Raise(new InteractionFocusExitedEvent(this));
        }

        public bool NotifyInteractionStarted(int index, GameObject interactor) {
            var interaction = interactions[index];

            if (interaction.enabled) {
                GameplayEvents.Raise(new InteractionStartedEvent(this, interaction, interactor));
                return true;
            }

            return false;
        }

        public bool NotifyInteractionCancelled(int index, GameObject interactor) {
            var interaction = interactions[index];

            if (interaction.enabled) {
                GameplayEvents.Raise(new InteractionCancelledEvent(this, interaction, interactor));
                return true;
            }

            return false;
        }

        public bool NotifyInteractionPerformed(int index, GameObject interactor) {
            var interaction = interactions[index];

            if (interaction.enabled) {
                GameplayEvents.Raise(new InteractionPerformedEvent(this, interaction, interactor));
                return true;
            }

            return false;
        }
    }
}