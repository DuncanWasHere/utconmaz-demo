using System;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public struct DnsRecordState {
        [SerializeField] private string hostName;
        [SerializeField] private IpAddress ipAddress;

        public string HostName => hostName;
        public IpAddress IpAddress => ipAddress;

        public DnsRecordState(string hostName, IpAddress ipAddress) {
            this.hostName = ComputerName.NormalizeHost(hostName);
            this.ipAddress = ipAddress;
        }
    }
}