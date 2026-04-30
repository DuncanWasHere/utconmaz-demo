using System;
using UnityEngine;

namespace Utconmaz.Core {
    [DisallowMultipleComponent]
    public sealed class DisplayName : MonoBehaviour {
        [Tooltip("Localized display name for this object.")] [SerializeField]
        private LocalizedStringReference localizedName = new();

        public event Action<DisplayName> Changed;

        private void OnEnable() {
            localizedName.Changed += OnLocalizedNameChanged;
            localizedName.StartListening();
        }

        private void OnDisable() {
            localizedName.Changed -= OnLocalizedNameChanged;
            localizedName.StopListening();
        }

        public string GetName() {
            return localizedName.GetString();
        }

        public LocalizedStringReference GetLocalizedName() {
            return localizedName;
        }

        public void SetLocalizedName(LocalizedStringReference name) {
            localizedName.Changed -= OnLocalizedNameChanged;
            localizedName.StopListening();

            localizedName = name;

            localizedName.Changed += OnLocalizedNameChanged;
            localizedName.StartListening();
        }

        public void SetLocalizedName(string table, string entry) {
            localizedName.SetReference(table, entry);
        }

        public void SetLocalizedName(string entry) {
            localizedName.SetEntryReference(entry);
        }

        private void OnLocalizedNameChanged() {
            Changed?.Invoke(this);
        }
    }
}
