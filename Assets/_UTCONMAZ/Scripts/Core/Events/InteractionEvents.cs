using UnityEngine;

namespace Utconmaz.Core {
    public readonly struct InteractionStartedEvent {
        public readonly Interactable Interactable;
        public readonly Interaction Interaction;
        public readonly GameObject Interactor;

        public InteractionStartedEvent(Interactable interactable, Interaction interaction, GameObject interactor) {
            Interactable = interactable;
            Interaction = interaction;
            Interactor = interactor;
        }
    }

    public readonly struct InteractionCancelledEvent {
        public readonly Interactable Interactable;
        public readonly Interaction Interaction;
        public readonly GameObject Interactor;

        public InteractionCancelledEvent(Interactable interactable, Interaction interaction, GameObject interactor) {
            Interactable = interactable;
            Interaction = interaction;
            Interactor = interactor;
        }
    }

    public readonly struct InteractionPerformedEvent {
        public readonly Interactable Interactable;
        public readonly Interaction Interaction;
        public readonly GameObject Interactor;

        public InteractionPerformedEvent(Interactable interactable, Interaction interaction, GameObject interactor) {
            Interactable = interactable;
            Interaction = interaction;
            Interactor = interactor;
        }
    }

    public readonly struct InteractionFocusEnteredEvent {
        public readonly Interactable Interactable;

        public InteractionFocusEnteredEvent(Interactable interactable) {
            Interactable = interactable;
        }
    }

    public readonly struct InteractionFocusExitedEvent {
        public readonly Interactable Interactable;

        public InteractionFocusExitedEvent(Interactable interactable) {
            Interactable = interactable;
        }
    }
}