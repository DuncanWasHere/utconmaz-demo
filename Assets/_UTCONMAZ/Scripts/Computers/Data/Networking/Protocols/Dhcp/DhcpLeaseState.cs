using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class DhcpLeaseState {
        [SerializeField] private string id = ComputerId.NewId("lease");
        [SerializeField] private string serviceBindingId;
        [SerializeField] private string serverNodeId;
        [SerializeField] private string segmentId;
        [SerializeField] private string clientNodeId;
        [SerializeField] private string clientInterfaceId;
        [SerializeField] private MacAddress clientMacAddress;
        [SerializeField] private IpAddress assignedIpAddress;
        [SerializeField] [Range(0, 32)] private int prefixLength;
        [SerializeField] private IpAddress defaultGateway;
        [SerializeField] private List<IpAddress> dnsServerIps = new();
        [SerializeField] private long issuedAtTicks;
        [SerializeField] private long expiresAtTicks;
        [SerializeField] private bool publicAddress;

        public DhcpLeaseState(
            string serviceBindingId,
            string serverNodeId,
            string segmentId,
            string clientNodeId,
            string clientInterfaceId,
            MacAddress clientMacAddress,
            IpAddress assignedIpAddress,
            int prefixLength,
            IpAddress defaultGateway,
            IEnumerable<IpAddress> dnsServerIps,
            TimeSpan lifetime,
            bool publicAddress
        ) {
            if (string.IsNullOrWhiteSpace(serviceBindingId)) {
                throw new ArgumentException("Service binding ID cannot be null or empty.", nameof(serviceBindingId));
            }

            if (string.IsNullOrWhiteSpace(serverNodeId)) {
                throw new ArgumentException("Server node ID cannot be null or empty.", nameof(serverNodeId));
            }

            if (string.IsNullOrWhiteSpace(segmentId)) {
                throw new ArgumentException("Segment ID cannot be null or empty.", nameof(segmentId));
            }

            if (string.IsNullOrWhiteSpace(clientNodeId)) {
                throw new ArgumentException("Client node ID cannot be null or empty.", nameof(clientNodeId));
            }

            if (string.IsNullOrWhiteSpace(clientInterfaceId)) {
                throw new ArgumentException("Client interface ID cannot be null or empty.", nameof(clientInterfaceId));
            }

            if (prefixLength < 0 || prefixLength > 32) {
                throw new ArgumentOutOfRangeException(nameof(prefixLength), "Prefix length must be between 0 and 32.");
            }

            if (lifetime <= TimeSpan.Zero) {
                throw new ArgumentOutOfRangeException(nameof(lifetime), "Lease lifetime must be greater than zero.");
            }

            this.serviceBindingId = serviceBindingId;
            this.serverNodeId = serverNodeId;
            this.segmentId = segmentId;
            this.clientNodeId = clientNodeId;
            this.clientInterfaceId = clientInterfaceId;
            this.clientMacAddress = clientMacAddress;
            this.assignedIpAddress = assignedIpAddress;
            this.prefixLength = prefixLength;
            this.defaultGateway = defaultGateway;
            this.publicAddress = publicAddress;

            if (dnsServerIps != null) {
                foreach (IpAddress dnsServerIp in dnsServerIps) {
                    if (dnsServerIp.IsZero) {
                        continue;
                    }

                    this.dnsServerIps.Add(dnsServerIp);
                }
            }

            DateTime now = DateTime.UtcNow;
            issuedAtTicks = now.Ticks;
            expiresAtTicks = now.Add(lifetime).Ticks;
        }

        public string Id => id;
        public string ServiceBindingId => serviceBindingId;
        public string ServerNodeId => serverNodeId;
        public string SegmentId => segmentId;
        public string ClientNodeId => clientNodeId;
        public string ClientInterfaceId => clientInterfaceId;
        public MacAddress ClientMacAddress => clientMacAddress;
        public IpAddress AssignedIpAddress => assignedIpAddress;
        public int PrefixLength => prefixLength;
        public IpAddress DefaultGateway => defaultGateway;
        public IReadOnlyList<IpAddress> DnsServerIps => dnsServerIps;
        public long IssuedAtTicks => issuedAtTicks;
        public long ExpiresAtTicks => expiresAtTicks;
        public bool PublicAddress => publicAddress;
        public bool IsExpired => DateTime.UtcNow.Ticks >= expiresAtTicks;

        public bool MatchesClient(string clientNodeId, string clientInterfaceId, MacAddress clientMacAddress) {
            return string.Equals(this.clientNodeId, clientNodeId, StringComparison.Ordinal) &&
                   string.Equals(this.clientInterfaceId, clientInterfaceId, StringComparison.Ordinal) &&
                   this.clientMacAddress == clientMacAddress;
        }

        public void Renew(TimeSpan lifetime) {
            if (lifetime <= TimeSpan.Zero) {
                throw new ArgumentOutOfRangeException(nameof(lifetime), "Lease lifetime must be greater than zero.");
            }

            DateTime now = DateTime.UtcNow;
            issuedAtTicks = now.Ticks;
            expiresAtTicks = now.Add(lifetime).Ticks;
        }
    }
}
