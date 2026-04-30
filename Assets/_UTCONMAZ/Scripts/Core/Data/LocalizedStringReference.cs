using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
#if UNITY_WEBGL
using UnityEngine.ResourceManagement.AsyncOperations;
#endif

namespace Utconmaz.Core {
    /// <summary>
    /// Wrapper for LocalizedString that keeps a current resolved value.
    /// Uses async resolution on WebGL since WaitForCompletion is not supported on that platform.
    /// </summary>
    [Serializable]
    public sealed class LocalizedStringReference {
        [Tooltip("Localized string reference.")]
        [SerializeField] private LocalizedString localizedString;

        private string currentValue = string.Empty;
        private bool listening;

#if UNITY_WEBGL
        private AsyncOperationHandle<string> currentOperation;
#endif

        public event Action Changed;

        public LocalizedStringReference() {
            localizedString = new LocalizedString();
        }

        public LocalizedStringReference(string table, string entry) {
            localizedString = new LocalizedString();
            localizedString.SetReference(table, entry);
        }

        public LocalizedStringReference(TableReference table, TableEntryReference entry) {
            localizedString = new LocalizedString();
            localizedString.SetReference(table, entry);
        }

        public LocalizedStringReference(LocalizedString localizedString) {
            this.localizedString = localizedString;
        }

        public string GetString() {
            return currentValue;
        }

        public LocalizedString GetLocalizedString() {
            return localizedString;
        }

        public void SetLocalizedString(LocalizedString value) {
            StopListening();

            localizedString = value;

            StartListening();
        }

        public void SetReference(string table, string entry) {
            localizedString.SetReference(table, entry);
            RequestValue();
        }

        public void SetReference(TableReference table, TableEntryReference entry) {
            localizedString.SetReference(table, entry);
            RequestValue();
        }

        public void SetEntryReference(string entry) {
            localizedString.TableEntryReference = entry;
            RequestValue();
        }

        public void SetEntryReference(TableEntryReference entry) {
            localizedString.TableEntryReference = entry;
            RequestValue();
        }

        public void StartListening() {
            if (listening) {
                return;
            }

            localizedString.StringChanged += OnLocalizedStringChanged;
            listening = true;

            RequestValue();
        }

        public void StopListening() {
            if (!listening) {
                return;
            }

            localizedString.StringChanged -= OnLocalizedStringChanged;
            listening = false;

#if UNITY_WEBGL
            if (currentOperation.IsValid()) {
                currentOperation.Completed -= OnValueLoaded;
            }
#endif
        }

        private void RequestValue() {
            if (!listening) {
                return;
            }

#if UNITY_WEBGL
            RequestValueAsync();
#else
            SetCurrentValue(localizedString.GetLocalizedString());
#endif
        }

#if UNITY_WEBGL
        private void RequestValueAsync() {
            if (currentOperation.IsValid()) {
                currentOperation.Completed -= OnValueLoaded;
            }

            // WebGL cannot use GetLocalizedString because it relies on WaitForCompletion.
            currentOperation = localizedString.GetLocalizedStringAsync();

            if (currentOperation.IsDone) {
                SetCurrentValue(currentOperation.Result);
                return;
            }

            // The current value intentionally stays stale until the async load completes.
            currentOperation.Completed += OnValueLoaded;
        }

        private void OnValueLoaded(AsyncOperationHandle<string> operation) {
            SetCurrentValue(operation.Result);
        }
#endif

        private void OnLocalizedStringChanged(string value) {
            SetCurrentValue(value);
        }

        private void SetCurrentValue(string value) {
            value ??= string.Empty;

            if (currentValue == value) {
                return;
            }

            currentValue = value;
            Changed?.Invoke();
        }
    }
}
