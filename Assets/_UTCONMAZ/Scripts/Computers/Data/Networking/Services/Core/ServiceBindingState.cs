using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class ServiceBindingState {
        [SerializeField] private string id = ComputerId.NewId("svc");
        [SerializeField] private string serviceType;
        [SerializeField] private int port;
        [SerializeField] private PacketProtocol protocol;
        [SerializeField] private bool listening = true;
        [SerializeField] private List<ServiceSetting> settings = new();

        public ServiceBindingState(string serviceType, int port, PacketProtocol protocol) {
            if (string.IsNullOrWhiteSpace(serviceType)) {
                throw new ArgumentException("Service type cannot be null or empty.", nameof(serviceType));
            }

            if (port < 0 || port > 65535) {
                throw new ArgumentOutOfRangeException(nameof(port), "Port must be between 0 and 65535.");
            }

            this.serviceType = serviceType;
            this.port = port;
            this.protocol = protocol;
        }

        public string Id => id;
        public string ServiceType => serviceType;
        public int Port => port;
        public PacketProtocol Protocol => protocol;
        public bool Listening => listening;
        public IReadOnlyList<ServiceSetting> Settings => settings;

        public void SetListening(bool listening) {
            this.listening = listening;
        }

        public void SetSetting(string key, string value) {
            if (string.IsNullOrWhiteSpace(key)) {
                throw new ArgumentException("Setting key cannot be null or empty.", nameof(key));
            }

            for (var i = 0; i < settings.Count; i++) {
                if (string.Equals(settings[i].Key, key, StringComparison.OrdinalIgnoreCase)) {
                    settings[i] = new ServiceSetting(key, value);
                    return;
                }
            }

            settings.Add(new ServiceSetting(key, value));
        }

        public bool TryGetSetting(string key, out string value) {
            if (string.IsNullOrWhiteSpace(key)) {
                value = null;
                return false;
            }

            foreach (var setting in settings) {
                if (string.Equals(setting.Key, key, StringComparison.OrdinalIgnoreCase)) {
                    value = setting.Value;
                    return true;
                }
            }

            value = null;
            return false;
        }
    }
}
