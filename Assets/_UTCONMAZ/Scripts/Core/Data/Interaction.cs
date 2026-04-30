using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;

namespace Utconmaz.Core {
    [Serializable]
    public class Interaction {
        [Tooltip("Unique ID for this interaction.")] [SerializeField]
        private string id = "use";

        [Tooltip("Whether this interaction is currently available.")]
        public bool enabled = true;

        [Tooltip("Whether this interaction should be hidden from player-facing prompts and menus.")]
        public bool hidden;

        [Tooltip("Text shown in the floating prompt.")]
        public LocalizedString label;

        [Tooltip("Input action used for this interaction.")]
        public InputActionReference action;

        [Tooltip("How long in seconds the action must be held before the interaction completes.")]
        public float holdDuration = 0.6f;

        public string Id => id;
    }
}