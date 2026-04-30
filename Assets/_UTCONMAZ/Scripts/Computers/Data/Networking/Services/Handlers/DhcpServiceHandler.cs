using System;
using System.Collections.Generic;
using System.Globalization;

namespace Utconmaz.Computers {
    public sealed class DhcpServiceHandler : INetworkServiceHandler {
        public const string DhcpServiceType = "dhcp";
        public const int DefaultServerPort = 67;

        public string ServiceType => DhcpServiceType;

        public ProgramResponse Handle(IServiceExecutionContext context) {
            string payload = (context.Request.Payload ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(payload)) {
                return ProgramResponse.Error("bad_request", "DHCP request payload was empty.", new List<string>());
            }

            if (!TryParsePayload(payload, out string interfaceId, out string macAddressText, out bool prefersPublicAddress)) {
                return ProgramResponse.Error("bad_request", "DHCP request payload was malformed.", new List<string>());
            }

            if (!MacAddress.TryParse(macAddressText, out MacAddress clientMacAddress)) {
                return ProgramResponse.Error("bad_request", "DHCP request MAC address was invalid.", new List<string>());
            }

            NetworkInterfaceState clientInterface = context.SourceNode.GetInterfaceById(interfaceId);
            if (clientInterface == null) {
                return ProgramResponse.Error(
                    "bad_request",
                    "DHCP request referenced missing interface '" + interfaceId + "'.",
                    new List<string>()
                );
            }

            if (!TryIssueLease(
                    context.ComputerWorld,
                    context.SourceNode,
                    clientInterface,
                    context.TargetNode,
                    context.Binding,
                    prefersPublicAddress,
                    out DhcpLeaseState lease,
                    out string errorMessage
                )) {
                return ProgramResponse.Error("no_lease", errorMessage, new List<string>());
            }

            return ProgramResponse.Ok(SerializeLease(lease), new List<string>());
        }

        public static bool TryIssueLease(
            ComputerWorldState computerWorld,
            NetworkNodeState clientNode,
            NetworkInterfaceState clientInterface,
            NetworkNodeState serverNode,
            ServiceBindingState binding,
            bool prefersPublicAddress,
            out DhcpLeaseState lease,
            out string errorMessage
        ) {
            if (computerWorld == null) {
                throw new ArgumentNullException(nameof(computerWorld));
            }

            if (clientNode == null) {
                throw new ArgumentNullException(nameof(clientNode));
            }

            if (clientInterface == null) {
                throw new ArgumentNullException(nameof(clientInterface));
            }

            if (serverNode == null) {
                throw new ArgumentNullException(nameof(serverNode));
            }

            if (binding == null) {
                throw new ArgumentNullException(nameof(binding));
            }

            computerWorld.RemoveExpiredDhcpLeases();

            if (!TryGetSettingIp(binding, prefersPublicAddress ? "public_pool_start" : "pool_start", out IpAddress poolStart)) {
                lease = null;
                errorMessage = "DHCP service '" + binding.Id + "' is missing pool_start.";
                return false;
            }

            if (!TryGetSettingIp(binding, prefersPublicAddress ? "public_pool_end" : "pool_end", out IpAddress poolEnd)) {
                lease = null;
                errorMessage = "DHCP service '" + binding.Id + "' is missing pool_end.";
                return false;
            }

            if (!TryGetSettingInt(binding, "prefix_length", out int prefixLength)) {
                lease = null;
                errorMessage = "DHCP service '" + binding.Id + "' is missing prefix_length.";
                return false;
            }

            IpAddress defaultGateway = default;
            if (!TryGetSettingIp(binding, "gateway", out defaultGateway)) {
                NetworkInterfaceState serverInterface = serverNode.GetInterfaceBySegment(clientInterface.SegmentId);
                if (serverInterface == null) {
                    lease = null;
                    errorMessage = "DHCP service '" + binding.Id + "' has no gateway setting and no interface on the client segment.";
                    return false;
                }

                defaultGateway = serverInterface.IpAddress;
            }

            List<IpAddress> dnsServerIps = GetDnsServers(binding);

            if (computerWorld.FindActiveDhcpLease(binding.Id, clientNode.Id, clientInterface.Id, clientInterface.MacAddress) is DhcpLeaseState existingLease) {
                TryGetSettingSeconds(binding, "lease_seconds", out int leaseSeconds);
                if (leaseSeconds <= 0) {
                    leaseSeconds = 3600;
                }

                existingLease.Renew(TimeSpan.FromSeconds(leaseSeconds));
                computerWorld.AddOrReplaceDhcpLease(existingLease);

                lease = existingLease;
                errorMessage = string.Empty;
                return true;
            }

            IpAddress assignedIp = FindAvailableIpAddress(computerWorld, binding, poolStart, poolEnd);
            if (assignedIp.IsZero) {
                lease = null;
                errorMessage = "DHCP address pool is exhausted.";
                return false;
            }

            if (!TryGetSettingSeconds(binding, "lease_seconds", out int requestedLeaseSeconds)) {
                requestedLeaseSeconds = 3600;
            }

            lease = new DhcpLeaseState(
                binding.Id,
                serverNode.Id,
                clientInterface.SegmentId,
                clientNode.Id,
                clientInterface.Id,
                clientInterface.MacAddress,
                assignedIp,
                prefixLength,
                defaultGateway,
                dnsServerIps,
                TimeSpan.FromSeconds(requestedLeaseSeconds),
                prefersPublicAddress
            );

            computerWorld.AddOrReplaceDhcpLease(lease);
            errorMessage = string.Empty;
            return true;
        }

        public static bool TryDeserializeLease(string payload, out DhcpLeaseState lease, out string errorMessage) {
            lease = null;
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(payload)) {
                errorMessage = "DHCP lease payload was empty.";
                return false;
            }

            Dictionary<string, string> values = ParsePayloadLines(payload);

            if (!values.TryGetValue("service_binding_id", out string serviceBindingId) ||
                !values.TryGetValue("server_node_id", out string serverNodeId) ||
                !values.TryGetValue("segment_id", out string segmentId) ||
                !values.TryGetValue("client_node_id", out string clientNodeId) ||
                !values.TryGetValue("client_interface_id", out string clientInterfaceId) ||
                !values.TryGetValue("client_mac", out string clientMacText) ||
                !values.TryGetValue("assigned_ip", out string assignedIpText) ||
                !values.TryGetValue("prefix_length", out string prefixLengthText) ||
                !values.TryGetValue("default_gateway", out string gatewayText) ||
                !values.TryGetValue("lease_seconds", out string leaseSecondsText)) {
                errorMessage = "DHCP lease payload was missing required fields.";
                return false;
            }

            if (!MacAddress.TryParse(clientMacText, out MacAddress clientMacAddress) ||
                !IpAddress.TryParse(assignedIpText, out IpAddress assignedIpAddress) ||
                !IpAddress.TryParse(gatewayText, out IpAddress defaultGateway) ||
                !int.TryParse(prefixLengthText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int prefixLength) ||
                !int.TryParse(leaseSecondsText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int leaseSeconds)) {
                errorMessage = "DHCP lease payload contained invalid values.";
                return false;
            }

            List<IpAddress> dnsServerIps = new List<IpAddress>();
            if (values.TryGetValue("dns_servers", out string dnsServersText) && !string.IsNullOrWhiteSpace(dnsServersText)) {
                string[] dnsParts = dnsServersText.Split(',');
                for (int i = 0; i < dnsParts.Length; i++) {
                    if (!IpAddress.TryParse(dnsParts[i].Trim(), out IpAddress dnsServerIp)) {
                        errorMessage = "DHCP lease payload contained an invalid DNS server IP.";
                        return false;
                    }

                    dnsServerIps.Add(dnsServerIp);
                }
            }

            bool publicAddress = values.TryGetValue("public_address", out string publicAddressText) &&
                                 string.Equals(publicAddressText, "true", StringComparison.OrdinalIgnoreCase);

            lease = new DhcpLeaseState(
                serviceBindingId,
                serverNodeId,
                segmentId,
                clientNodeId,
                clientInterfaceId,
                clientMacAddress,
                assignedIpAddress,
                prefixLength,
                defaultGateway,
                dnsServerIps,
                TimeSpan.FromSeconds(leaseSeconds),
                publicAddress
            );

            return true;
        }

        private static string SerializeLease(DhcpLeaseState lease) {
            List<string> lines = new List<string> {
                "service_binding_id=" + lease.ServiceBindingId,
                "server_node_id=" + lease.ServerNodeId,
                "segment_id=" + lease.SegmentId,
                "client_node_id=" + lease.ClientNodeId,
                "client_interface_id=" + lease.ClientInterfaceId,
                "client_mac=" + lease.ClientMacAddress,
                "assigned_ip=" + lease.AssignedIpAddress,
                "prefix_length=" + lease.PrefixLength.ToString(CultureInfo.InvariantCulture),
                "default_gateway=" + lease.DefaultGateway,
                "lease_seconds=" + Math.Max(1, (int)TimeSpan.FromTicks(lease.ExpiresAtTicks - lease.IssuedAtTicks).TotalSeconds)
                    .ToString(CultureInfo.InvariantCulture),
                "public_address=" + (lease.PublicAddress ? "true" : "false")
            };

            if (lease.DnsServerIps.Count > 0) {
                List<string> dnsValues = new List<string>();
                for (int i = 0; i < lease.DnsServerIps.Count; i++) {
                    dnsValues.Add(lease.DnsServerIps[i].ToString());
                }

                lines.Add("dns_servers=" + string.Join(",", dnsValues));
            }

            return string.Join("\n", lines);
        }

        private static Dictionary<string, string> ParsePayloadLines(string payload) {
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] lines = payload.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < lines.Length; i++) {
                string line = lines[i];
                int separatorIndex = line.IndexOf('=');
                if (separatorIndex <= 0) {
                    continue;
                }

                string key = line.Substring(0, separatorIndex).Trim();
                string value = separatorIndex < line.Length - 1
                    ? line.Substring(separatorIndex + 1).Trim()
                    : string.Empty;

                if (!string.IsNullOrWhiteSpace(key)) {
                    values[key] = value;
                }
            }

            return values;
        }

        private static bool TryParsePayload(string payload, out string interfaceId, out string macAddressText, out bool prefersPublicAddress) {
            Dictionary<string, string> values = ParsePayloadLines(payload);

            prefersPublicAddress = values.TryGetValue("prefer_public", out string preferPublicText) &&
                                   string.Equals(preferPublicText, "true", StringComparison.OrdinalIgnoreCase);

            bool hasInterfaceId = values.TryGetValue("interface_id", out interfaceId);
            bool hasMac = values.TryGetValue("client_mac", out macAddressText);

            return hasInterfaceId && hasMac;
        }

        private static bool TryGetSettingIp(ServiceBindingState binding, string key, out IpAddress ipAddress) {
            ipAddress = default;

            if (!binding.TryGetSetting(key, out string value) || string.IsNullOrWhiteSpace(value)) {
                return false;
            }

            return IpAddress.TryParse(value.Trim(), out ipAddress);
        }

        private static bool TryGetSettingInt(ServiceBindingState binding, string key, out int value) {
            value = 0;

            if (!binding.TryGetSetting(key, out string rawValue) || string.IsNullOrWhiteSpace(rawValue)) {
                return false;
            }

            return int.TryParse(rawValue.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        private static bool TryGetSettingSeconds(ServiceBindingState binding, string key, out int value) {
            if (!TryGetSettingInt(binding, key, out value)) {
                return false;
            }

            if (value <= 0) {
                value = 0;
                return false;
            }

            return true;
        }

        private static List<IpAddress> GetDnsServers(ServiceBindingState binding) {
            List<IpAddress> dnsServerIps = new List<IpAddress>();

            if (!binding.TryGetSetting("dns_servers", out string dnsServersText) || string.IsNullOrWhiteSpace(dnsServersText)) {
                return dnsServerIps;
            }

            string[] parts = dnsServersText.Split(',');
            for (int i = 0; i < parts.Length; i++) {
                if (IpAddress.TryParse(parts[i].Trim(), out IpAddress dnsServerIp)) {
                    dnsServerIps.Add(dnsServerIp);
                }
            }

            return dnsServerIps;
        }

        private static IpAddress FindAvailableIpAddress(
            ComputerWorldState computerWorld,
            ServiceBindingState binding,
            IpAddress poolStart,
            IpAddress poolEnd
        ) {
            uint start = poolStart.Value;
            uint end = poolEnd.Value;

            if (start > end) {
                return default;
            }

            for (uint value = start; value <= end; value++) {
                IpAddress candidate = new IpAddress(value);

                if (computerWorld.GetNodeByIp(candidate) != null) {
                    continue;
                }

                if (computerWorld.IsIpAddressLeased(candidate, binding.Id)) {
                    continue;
                }

                return candidate;
            }

            return default;
        }
    }
}
