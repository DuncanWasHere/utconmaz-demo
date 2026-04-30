using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed partial class ComputerWorldState {
        private static ComputerWorldState instance;

        [SerializeField] private List<NetworkNodeState> networkNodes = new();
        [SerializeField] private List<NetworkSegmentState> networkSegments = new();
        [SerializeField] private List<ComputerDeviceState> computerDevices = new();
        [SerializeField] private List<DnsRecordState> dnsRecords = new();
        [SerializeField] private List<DhcpLeaseState> dhcpLeases = new();

        public static bool IsInitialized => instance != null;

        public static ComputerWorldState Instance {
            get {
                if (instance == null) {
                    throw new InvalidOperationException("ComputerWorldState has not been initialized.");
                }

                return instance;
            }
        }

        public IReadOnlyList<NetworkNodeState> NetworkNodes => networkNodes;
        public IReadOnlyList<NetworkSegmentState> NetworkSegments => networkSegments;
        public IReadOnlyList<ComputerDeviceState> ComputerDevices => computerDevices;
        public IReadOnlyList<DnsRecordState> DnsRecords => dnsRecords;
        public IReadOnlyList<DhcpLeaseState> DhcpLeases => dhcpLeases;

        public static ComputerWorldState Initialize(ComputerWorld world) {
            if (world == null) {
                throw new ArgumentNullException(nameof(world), "Cannot initialize computer world state from a null asset.");
            }

            if (instance != null) {
                throw new InvalidOperationException("ComputerWorldState singleton has already been initialized.");
            }

            instance = Generate(world);
            instance.InitializeDevicePowerStates();
            instance.RebuildDnsRecords();
            return instance;
        }

        public static void Reset() {
            instance = null;
        }

        public void AddComputerDevice(ComputerDeviceState computerDevice) {
            if (computerDevice == null) {
                throw new ArgumentNullException(nameof(computerDevice), "Cannot add a null computer device state.");
            }

            if (GetComputerDeviceById(computerDevice.Id) != null) {
                throw new InvalidOperationException("Duplicate computer device state ID: " + computerDevice.Id);
            }

            computerDevice.BindComputerWorld(this);
            computerDevices.Add(computerDevice);
        }

        public ComputerDeviceState GetComputerDeviceById(string computerDeviceId) {
            if (string.IsNullOrWhiteSpace(computerDeviceId)) {
                return null;
            }

            for (int i = 0; i < computerDevices.Count; i++) {
                ComputerDeviceState computerDevice = computerDevices[i];
                if (computerDevice == null) {
                    continue;
                }

                if (string.Equals(computerDevice.Id, computerDeviceId, StringComparison.Ordinal)) {
                    return computerDevice;
                }
            }

            return null;
        }

        public ComputerDeviceState GetComputerDeviceBySource(ComputerDevice sourceDevice) {
            if (sourceDevice == null) {
                return null;
            }

            for (int i = 0; i < computerDevices.Count; i++) {
                ComputerDeviceState computerDevice = computerDevices[i];
                if (computerDevice == null) {
                    continue;
                }

                if (computerDevice.SourceDevice == sourceDevice) {
                    return computerDevice;
                }
            }

            return null;
        }

        public void AddNode(NetworkNodeState node) {
            if (node == null) {
                throw new ArgumentNullException(nameof(node), "Cannot add a null node.");
            }

            if (GetNodeById(node.Id) != null) {
                throw new InvalidOperationException("Duplicate node ID: " + node.Id);
            }

            node.BindComputerWorld(this);
            networkNodes.Add(node);
        }

        public void AddSegment(NetworkSegmentState segment) {
            if (segment == null) {
                throw new ArgumentNullException(nameof(segment), "Cannot add a null segment.");
            }

            if (GetSegmentById(segment.Id) != null) {
                throw new InvalidOperationException("Duplicate segment ID: " + segment.Id);
            }

            networkSegments.Add(segment);
        }

        public void ClearDnsRecords() {
            dnsRecords.Clear();
        }

        public void RebuildDnsRecords() {
            dnsRecords.Clear();

            for (int i = 0; i < computerDevices.Count; i++) {
                ComputerDeviceState computerDevice = computerDevices[i];
                if (computerDevice == null || computerDevice.SourceDevice == null) {
                    continue;
                }

                NetworkNodeState node = computerDevice.GetNetworkNodeOrThrow();
                IpAddress publishIp = ResolvePublishedIp(node);
                if (publishIp.IsZero) {
                    continue;
                }

                ComputerDevice sourceDevice = computerDevice.SourceDevice;

                if (!string.IsNullOrWhiteSpace(sourceDevice.hostName)) {
                    SetDnsRecord(sourceDevice.hostName, publishIp);
                }

                if (sourceDevice.dnsHostNames == null) {
                    continue;
                }

                for (int hostIndex = 0; hostIndex < sourceDevice.dnsHostNames.Count; hostIndex++) {
                    string dnsHostName = sourceDevice.dnsHostNames[hostIndex];
                    if (string.IsNullOrWhiteSpace(dnsHostName)) {
                        continue;
                    }

                    SetDnsRecord(dnsHostName, publishIp);
                }
            }
        }

        private IpAddress ResolvePublishedIp(NetworkNodeState node) {
            NetworkInterfaceState bestDhcp = null;
            NetworkInterfaceState bestPublic = null;
            NetworkInterfaceState bestTransit = null;
            NetworkInterfaceState bestFallback = null;

            for (int i = 0; i < node.Interfaces.Count; i++) {
                NetworkInterfaceState networkInterface = node.Interfaces[i];
                if (networkInterface == null) {
                    continue;
                }

                if (!networkInterface.IsUp) {
                    continue;
                }

                if (networkInterface.IpAddress.IsZero || networkInterface.IpAddress.IsLoopback) {
                    continue;
                }

                if (bestFallback == null) {
                    bestFallback = networkInterface;
                }

                if (!networkInterface.DhcpLeaseId.IsNullOrWhiteSpace()) {
                    if (bestDhcp == null) {
                        bestDhcp = networkInterface;
                    }
                }

                if (!networkInterface.IpAddress.IsPrivate) {
                    if (bestPublic == null) {
                        bestPublic = networkInterface;
                    }
                }

                NetworkSegmentState segment = GetSegmentById(networkInterface.SegmentId);
                if (segment != null && segment.AttachedInterfaceIds.Count == 2 && bestTransit == null) {
                    bestTransit = networkInterface;
                }
            }

            if (bestDhcp != null) {
                return bestDhcp.IpAddress;
            }

            if (bestPublic != null) {
                return bestPublic.IpAddress;
            }

            if (bestTransit != null) {
                return bestTransit.IpAddress;
            }

            if (bestFallback != null) {
                return bestFallback.IpAddress;
            }

            return default;
        }

        public void SetDnsRecord(string hostName, IpAddress ipAddress) {
            string normalized = ComputerName.NormalizeHost(hostName);

            for (int i = 0; i < dnsRecords.Count; i++) {
                if (string.Equals(dnsRecords[i].HostName, normalized, StringComparison.Ordinal)) {
                    dnsRecords[i] = new DnsRecordState(normalized, ipAddress);
                    return;
                }
            }

            dnsRecords.Add(new DnsRecordState(normalized, ipAddress));
        }

        public bool TryResolveHost(string hostName, out IpAddress ipAddress) {
            string normalized = ComputerName.NormalizeHost(hostName);

            for (int i = 0; i < dnsRecords.Count; i++) {
                DnsRecordState record = dnsRecords[i];
                if (string.Equals(record.HostName, normalized, StringComparison.Ordinal)) {
                    ipAddress = record.IpAddress;
                    return true;
                }
            }

            ipAddress = default;
            return false;
        }

        public NetworkNodeState GetNodeById(string nodeId) {
            if (string.IsNullOrWhiteSpace(nodeId)) {
                return null;
            }

            for (int i = 0; i < networkNodes.Count; i++) {
                NetworkNodeState node = networkNodes[i];
                if (node == null) {
                    continue;
                }

                if (string.Equals(node.Id, nodeId, StringComparison.Ordinal)) {
                    return node;
                }
            }

            return null;
        }

        public NetworkNodeState GetNodeByIp(IpAddress ipAddress) {
            for (int i = 0; i < networkNodes.Count; i++) {
                NetworkNodeState node = networkNodes[i];
                if (node == null) {
                    continue;
                }

                for (int j = 0; j < node.Interfaces.Count; j++) {
                    NetworkInterfaceState networkInterface = node.Interfaces[j];
                    if (networkInterface.IpAddress == ipAddress) {
                        return node;
                    }
                }
            }

            return null;
        }

        public bool TryGetNodeByInterfaceId(
            string interfaceId,
            out NetworkNodeState node,
            out NetworkInterfaceState networkInterface
        ) {
            node = null;
            networkInterface = null;

            if (string.IsNullOrWhiteSpace(interfaceId)) {
                return false;
            }

            for (int i = 0; i < networkNodes.Count; i++) {
                NetworkNodeState candidateNode = networkNodes[i];
                if (candidateNode == null) {
                    continue;
                }

                NetworkInterfaceState candidateInterface = candidateNode.GetInterfaceById(interfaceId);
                if (candidateInterface == null) {
                    continue;
                }

                node = candidateNode;
                networkInterface = candidateInterface;
                return true;
            }

            return false;
        }

        public NetworkSegmentState GetSegmentById(string segmentId) {
            if (string.IsNullOrWhiteSpace(segmentId)) {
                return null;
            }

            for (int i = 0; i < networkSegments.Count; i++) {
                NetworkSegmentState segment = networkSegments[i];
                if (segment == null) {
                    continue;
                }

                if (string.Equals(segment.Id, segmentId, StringComparison.Ordinal)) {
                    return segment;
                }
            }

            return null;
        }

        public void RemoveExpiredDhcpLeases() {
            for (int i = dhcpLeases.Count - 1; i >= 0; i--) {
                DhcpLeaseState lease = dhcpLeases[i];
                if (lease == null || lease.IsExpired) {
                    dhcpLeases.RemoveAt(i);
                }
            }
        }

        public void AddOrReplaceDhcpLease(DhcpLeaseState lease) {
            if (lease == null) {
                throw new ArgumentNullException(nameof(lease));
            }

            for (int i = 0; i < dhcpLeases.Count; i++) {
                DhcpLeaseState existingLease = dhcpLeases[i];
                if (existingLease == null) {
                    continue;
                }

                if (string.Equals(existingLease.Id, lease.Id, StringComparison.Ordinal)) {
                    dhcpLeases[i] = lease;
                    return;
                }
            }

            dhcpLeases.Add(lease);
        }

        public DhcpLeaseState GetDhcpLeaseById(string leaseId) {
            if (string.IsNullOrWhiteSpace(leaseId)) {
                return null;
            }

            for (int i = 0; i < dhcpLeases.Count; i++) {
                DhcpLeaseState lease = dhcpLeases[i];
                if (lease == null) {
                    continue;
                }

                if (string.Equals(lease.Id, leaseId, StringComparison.Ordinal)) {
                    return lease;
                }
            }

            return null;
        }

        public DhcpLeaseState FindActiveDhcpLease(
            string serviceBindingId,
            string clientNodeId,
            string clientInterfaceId,
            MacAddress clientMacAddress
        ) {
            RemoveExpiredDhcpLeases();

            for (int i = 0; i < dhcpLeases.Count; i++) {
                DhcpLeaseState lease = dhcpLeases[i];
                if (lease == null) {
                    continue;
                }

                if (!string.Equals(lease.ServiceBindingId, serviceBindingId, StringComparison.Ordinal)) {
                    continue;
                }

                if (lease.MatchesClient(clientNodeId, clientInterfaceId, clientMacAddress)) {
                    return lease;
                }
            }

            return null;
        }

        public bool IsIpAddressLeased(IpAddress ipAddress, string serviceBindingId) {
            RemoveExpiredDhcpLeases();

            for (int i = 0; i < dhcpLeases.Count; i++) {
                DhcpLeaseState lease = dhcpLeases[i];
                if (lease == null) {
                    continue;
                }

                if (!string.Equals(lease.ServiceBindingId, serviceBindingId, StringComparison.Ordinal)) {
                    continue;
                }

                if (lease.AssignedIpAddress == ipAddress) {
                    return true;
                }
            }

            return false;
        }

        public void InitializeDevicePowerStates() {
            for (int i = 0; i < computerDevices.Count; i++) {
                ComputerDeviceState device = computerDevices[i];
                if (device == null) {
                    continue;
                }

                device.InitializePowerState();
            }
        }
    }

    internal static class StringExtensionsForComputerWorldState {
        public static bool IsNullOrWhiteSpace(this string value) {
            return string.IsNullOrWhiteSpace(value);
        }
    }
}
