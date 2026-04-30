using System;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class ServiceSetting {
        public ServiceSetting(string key, string value) {
            if (string.IsNullOrWhiteSpace(key)) {
                throw new ArgumentException("Setting key cannot be null or empty.", nameof(key));
            }

            Key = key;
            Value = value ?? string.Empty;
        }

        /// <summary>
        ///     Setting name used by the service handler.
        /// </summary>
        public string Key { get; }

        /// <summary>
        ///     Raw setting value.
        /// </summary>
        public string Value { get; }
    }
}