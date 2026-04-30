using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class NetworkInterfaceState {
        [SerializeField] private string id = ComputerId.NewId("iface");
        [SerializeField] private string name;
        [SerializeField] private MacAddress macAddress;
        [SerializeField] private IpAddress ipAddress;
        [SerializeField] [Range(0, 32)] private int prefixLength;
        [SerializeField] private string segmentId;
        [SerializeField] private bool adminUp = true;
        [SerializeField] private bool linkUp = true;
        [SerializeField] private bool dhcpEnabled = true;
        [SerializeField] private IpAddress defaultGateway;
        [SerializeField] private List<IpAddress> dnsServerIps = new();
        [SerializeField] private string dhcpLeaseId;
        [SerializeField] private long dhcpLeaseExpiresTicks;

        [Header("Link Simulation")]
        [SerializeField] private int downstreamRate = 100_000_000;
        [SerializeField] private int upstreamRate = 100_000_000;
        [SerializeField] private float latency;

        public NetworkInterfaceState(string name, MacAddress macAddress, IpAddress ipAddress, int prefixLength, string segmentId)
            : this(ComputerId.NewId("iface"), name, macAddress, ipAddress, prefixLength, segmentId) {
        }

        public NetworkInterfaceState(
            string id,
            string name,
            MacAddress macAddress,
            IpAddress ipAddress,
            int prefixLength,
            string segmentId
        ) {
            if (string.IsNullOrWhiteSpace(id)) {
                throw new ArgumentException("Interface ID cannot be null or empty.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(name)) {
                throw new ArgumentException("Interface name cannot be null or empty.", nameof(name));
            }

            if (prefixLength < 0 || prefixLength > 32) {
                throw new ArgumentOutOfRangeException(nameof(prefixLength), "Prefix length must be between 0 and 32.");
            }

            if (string.IsNullOrWhiteSpace(segmentId)) {
                throw new ArgumentException("Segment ID cannot be null or empty.", nameof(segmentId));
            }

            this.id = id;
            this.name = name;
            this.macAddress = macAddress;
            this.ipAddress = ipAddress;
            this.prefixLength = prefixLength;
            this.segmentId = segmentId;
        }

        public string Id => id;
        public string Name => name;
        public MacAddress MacAddress => macAddress;
        public IpAddress IpAddress => ipAddress;
        public int PrefixLength => prefixLength;
        public string SegmentId => segmentId;
        public bool AdminUp => adminUp;
        public bool LinkUp => linkUp;
        public bool IsUp => adminUp && linkUp;
        public IpSubnet Subnet => new(ipAddress, prefixLength);
        public int DownstreamRate => downstreamRate;
        public int UpstreamRate => upstreamRate;
        public float Latency => latency;
        public bool DhcpEnabled => dhcpEnabled;
        public IpAddress DefaultGateway => defaultGateway;
        public IReadOnlyList<IpAddress> DnsServerIps => dnsServerIps;
        public string DhcpLeaseId => dhcpLeaseId;
        public bool HasDhcpLease => !string.IsNullOrWhiteSpace(dhcpLeaseId);
        public bool DhcpLeaseExpired => HasDhcpLease && DateTime.UtcNow.Ticks >= dhcpLeaseExpiresTicks;

        public void SetIpConfig(IpAddress ipAddress, int prefixLength) {
            if (prefixLength < 0 || prefixLength > 32) {
                throw new ArgumentOutOfRangeException(nameof(prefixLength), "Prefix length must be between 0 and 32.");
            }

            this.ipAddress = ipAddress;
            this.prefixLength = prefixLength;
        }

        public void SetAdministrativeState(bool adminUp) {
            this.adminUp = adminUp;
        }

        public void SetLinkState(bool linkUp) {
            this.linkUp = linkUp;
        }

        public void MoveToSegment(string segmentId) {
            if (string.IsNullOrWhiteSpace(segmentId)) {
                throw new ArgumentException("Segment ID cannot be null or empty.", nameof(segmentId));
            }

            this.segmentId = segmentId;
        }

        public void SetTransferProfile(int downstreamRate, int upstreamRate, float latency) {
            if (downstreamRate <= 0) {
                throw new ArgumentOutOfRangeException(nameof(downstreamRate), "Downstream rate must be greater than zero.");
            }

            if (upstreamRate <= 0) {
                throw new ArgumentOutOfRangeException(nameof(upstreamRate), "Upstream rate must be greater than zero.");
            }

            if (latency < 0f) {
                throw new ArgumentOutOfRangeException(nameof(latency), "Latency cannot be negative.");
            }

            this.downstreamRate = downstreamRate;
            this.upstreamRate = upstreamRate;
            this.latency = latency;
        }

        public void SetDhcpEnabled(bool value) {
            dhcpEnabled = value;
        }

        public void SetDefaultGateway(IpAddress gateway) {
            defaultGateway = gateway;
        }

        public void SetDnsServers(IEnumerable<IpAddress> dnsServers) {
            dnsServerIps.Clear();

            if (dnsServers == null) {
                return;
            }

            foreach (IpAddress dnsServer in dnsServers) {
                if (dnsServer.IsZero) {
                    continue;
                }

                dnsServerIps.Add(dnsServer);
            }
        }

        public void ApplyDhcpLease(DhcpLeaseState lease) {
            if (lease == null) {
                throw new ArgumentNullException(nameof(lease));
            }

            if (!string.Equals(lease.ClientInterfaceId, id, StringComparison.Ordinal)) {
                throw new InvalidOperationException(
                    "Cannot apply DHCP lease '" + lease.Id + "' to interface '" + id + "' because it targets '" +
                    lease.ClientInterfaceId +
                    "'."
                );
            }

            dhcpEnabled = true;
            ipAddress = lease.AssignedIpAddress;
            prefixLength = lease.PrefixLength;
            defaultGateway = lease.DefaultGateway;
            dhcpLeaseId = lease.Id;
            dhcpLeaseExpiresTicks = lease.ExpiresAtTicks;

            dnsServerIps.Clear();
            for (int i = 0; i < lease.DnsServerIps.Count; i++) {
                dnsServerIps.Add(lease.DnsServerIps[i]);
            }
        }

        public void ClearDhcpLease() {
            dhcpLeaseId = string.Empty;
            dhcpLeaseExpiresTicks = 0;
            defaultGateway = default;
            dnsServerIps.Clear();
        }
    }
}
