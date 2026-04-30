using PixelCrushers.DialogueSystem;
using UnityEngine;
using Utconmaz.Core;
using Utconmaz.Interface;

namespace Utconmaz.Dialogue {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Interactable))]
    public sealed class Dialogue : MonoBehaviour {
        private const string TalkInteractionId = "talk";
        private const string PlayerTag = "Player";

        [Tooltip("Dialogue System conversation title started by the talk interaction.")]
        [SerializeField] private string conversationTitle;

        private Interactable interactable;

        private void Awake() {
            interactable = GetComponent<Interactable>();
        }

        private void OnEnable() {
            GameplayEvents.Subscribe<InteractionPerformedEvent>(OnInteractionPerformed);
        }

        private void OnDisable() {
            GameplayEvents.Unsubscribe<InteractionPerformedEvent>(OnInteractionPerformed);
        }

        private void OnInteractionPerformed(InteractionPerformedEvent interactionEvent) {
            if (interactionEvent.Interactable != interactable) {
                return;
            }

            if (!string.Equals(interactionEvent.Interaction.Id, TalkInteractionId, System.StringComparison.Ordinal)) {
                return;
            }

            if (!interactionEvent.Interactor.CompareTag(PlayerTag)) {
                return;
            }

            StartConversation(interactionEvent.Interactor.transform);
        }

        private void StartConversation(Transform actor) {
            MenuManager.Instance.ShowDialogueMenu();

            DialogueManager.StartConversation(conversationTitle, actor, transform);
        }

        private void OnConversationEnd(Transform actor) {
            MenuManager.Instance.ShowHudMenu();
        }
    }
}
