using System;
using System.Collections.Generic;
using System.Globalization;

namespace Utconmaz.Computers {
    public sealed class DhcpServerProgramInstance : ProgramInstance {
        private const int DefaultPort = 67;
        private const int DefaultLeaseSeconds = 3600;
        private const int DefaultPrefixLength = 24;
        private const int DefaultPoolStartHost = 100;
        private const int DefaultPoolEndHost = 199;

        public DhcpServerProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) {
        }

        public int Port { get; private set; } = DefaultPort;
        public bool Started { get; private set; }

        public string PoolStart { get; private set; } = string.Empty;
        public string PoolEnd { get; private set; } = string.Empty;
        public string PublicPoolStart { get; private set; } = string.Empty;
        public string PublicPoolEnd { get; private set; } = string.Empty;
        public string Gateway { get; private set; } = string.Empty;
        public string DnsServers { get; private set; } = string.Empty;
        public int PrefixLength { get; private set; } = DefaultPrefixLength;
        public int LeaseSeconds { get; private set; } = DefaultLeaseSeconds;

        public override void Start() {
            if (Started) {
                return;
            }

            Started = true;
        }

        public override void Stop() {
            Started = false;
        }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new DhcpdCommandLineAdapter();
        }

        public override IEnumerable<PortBindingState> CreatePortBindings() {
            if (!Started) {
                yield break;
            }

            yield return new PortBindingState(
                PacketProtocol.Udp,
                Port,
                Process.Pid,
                InstalledProgram.ProgramId,
                Process.ExecutableName
            );
        }

        public bool TryIssueLease(
            NetworkNodeState clientNode,
            NetworkInterfaceState clientInterface,
            bool prefersPublicAddress,
            out DhcpLeaseState lease,
            out string errorMessage
        ) {
            if (clientNode == null) {
                throw new ArgumentNullException(nameof(clientNode));
            }

            if (clientInterface == null) {
                throw new ArgumentNullException(nameof(clientInterface));
            }

            if (!Started) {
                lease = null;
                errorMessage = "DHCP server is not running.";
                return false;
            }

            if (!TryResolveSegmentConfiguration(
                    clientInterface,
                    prefersPublicAddress,
                    out IpAddress poolStart,
                    out IpAddress poolEnd,
                    out IpAddress defaultGateway,
                    out int effectivePrefixLength,
                    out IReadOnlyList<IpAddress> dnsServerIps,
                    out string configurationError)) {
                lease = null;
                errorMessage = configurationError;
                return false;
            }

            NetworkNodeState serverNode = RuntimeContext.SourceComputerDevice.GetNetworkNodeOrThrow();
            ComputerWorldState computerWorld = RuntimeContext.ComputerWorld;
            string leaseAuthorityId = BuildLeaseAuthorityId(clientInterface.SegmentId);

            DhcpLeaseState existingLease = computerWorld.FindActiveDhcpLease(
                leaseAuthorityId,
                clientNode.Id,
                clientInterface.Id,
                clientInterface.MacAddress
            );

            if (existingLease != null) {
                lease = existingLease;
                errorMessage = string.Empty;
                return true;
            }

            for (uint value = poolStart.Value; value <= poolEnd.Value; value++) {
                IpAddress candidateIp = new IpAddress(value);

                if (candidateIp == defaultGateway) {
                    continue;
                }

                if (computerWorld.GetNodeByIp(candidateIp) != null) {
                    continue;
                }

                if (computerWorld.IsIpAddressLeased(candidateIp, leaseAuthorityId)) {
                    continue;
                }

                lease = new DhcpLeaseState(
                    leaseAuthorityId,
                    serverNode.Id,
                    clientInterface.SegmentId,
                    clientNode.Id,
                    clientInterface.Id,
                    clientInterface.MacAddress,
                    candidateIp,
                    effectivePrefixLength,
                    defaultGateway,
                    dnsServerIps,
                    TimeSpan.FromSeconds(LeaseSeconds),
                    prefersPublicAddress
                );

                computerWorld.AddOrReplaceDhcpLease(lease);
                errorMessage = string.Empty;
                return true;
            }

            lease = null;
            errorMessage = "DHCP server address pool is exhausted.";
            return false;
        }

        public override ProgramResponse HandleNetworkPacket(Packet packet) {
            return ProgramResponse.Error(
                "dhcp_direct_unsupported",
                "DHCP leases are issued through the DHCP client handshake path, not direct packet dispatch.",
                new List<string>()
            );
        }

        private void Configure(
            int port,
            string poolStart,
            string poolEnd,
            string gateway,
            int prefixLength,
            int leaseSeconds,
            string dnsServers,
            string publicPoolStart,
            string publicPoolEnd
        ) {
            if (port <= 0 || port > 65535) {
                throw new ArgumentOutOfRangeException(nameof(port), "DHCP server port must be between 1 and 65535.");
            }

            if (!string.IsNullOrWhiteSpace(poolStart) && !IpAddress.TryParse(poolStart, out _)) {
                throw new ArgumentException("DHCP pool start IP is invalid.", nameof(poolStart));
            }

            if (!string.IsNullOrWhiteSpace(poolEnd) && !IpAddress.TryParse(poolEnd, out _)) {
                throw new ArgumentException("DHCP pool end IP is invalid.", nameof(poolEnd));
            }

            if (!string.IsNullOrWhiteSpace(poolStart) != !string.IsNullOrWhiteSpace(poolEnd)) {
                throw new ArgumentException("DHCP pool start and end must either both be set or both be blank.");
            }

            if (!string.IsNullOrWhiteSpace(publicPoolStart) && !IpAddress.TryParse(publicPoolStart, out _)) {
                throw new ArgumentException("DHCP public pool start IP is invalid.", nameof(publicPoolStart));
            }

            if (!string.IsNullOrWhiteSpace(publicPoolEnd) && !IpAddress.TryParse(publicPoolEnd, out _)) {
                throw new ArgumentException("DHCP public pool end IP is invalid.", nameof(publicPoolEnd));
            }

            if (!string.IsNullOrWhiteSpace(publicPoolStart) != !string.IsNullOrWhiteSpace(publicPoolEnd)) {
                throw new ArgumentException("DHCP public pool start and end must either both be set or both be blank.");
            }

            if (!string.IsNullOrWhiteSpace(gateway) && !IpAddress.TryParse(gateway, out _)) {
                throw new ArgumentException("DHCP gateway IP is invalid.", nameof(gateway));
            }

            if (prefixLength < 0 || prefixLength > 32) {
                throw new ArgumentOutOfRangeException(nameof(prefixLength), "DHCP prefix length must be between 0 and 32.");
            }

            if (leaseSeconds <= 0) {
                throw new ArgumentOutOfRangeException(nameof(leaseSeconds), "DHCP lease duration must be greater than zero.");
            }

            if (!string.IsNullOrWhiteSpace(dnsServers)) {
                string[] dnsParts = dnsServers.Split(',');
                for (int i = 0; i < dnsParts.Length; i++) {
                    string dnsServer = dnsParts[i].Trim();
                    if (string.IsNullOrWhiteSpace(dnsServer)) {
                        continue;
                    }

                    if (!IpAddress.TryParse(dnsServer, out _)) {
                        throw new ArgumentException("DHCP DNS server IP is invalid: " + dnsServer, nameof(dnsServers));
                    }
                }
            }

            Port = port;
            PoolStart = poolStart != null ? poolStart.Trim() : string.Empty;
            PoolEnd = poolEnd != null ? poolEnd.Trim() : string.Empty;
            PublicPoolStart = publicPoolStart != null ? publicPoolStart.Trim() : string.Empty;
            PublicPoolEnd = publicPoolEnd != null ? publicPoolEnd.Trim() : string.Empty;
            Gateway = gateway != null ? gateway.Trim() : string.Empty;
            PrefixLength = prefixLength;
            LeaseSeconds = leaseSeconds;
            DnsServers = dnsServers != null ? dnsServers.Trim() : string.Empty;
        }

        private bool TryResolveSegmentConfiguration(
            NetworkInterfaceState clientInterface,
            bool prefersPublicAddress,
            out IpAddress poolStart,
            out IpAddress poolEnd,
            out IpAddress defaultGateway,
            out int effectivePrefixLength,
            out IReadOnlyList<IpAddress> dnsServerIps,
            out string errorMessage
        ) {
            poolStart = default;
            poolEnd = default;
            defaultGateway = default;
            effectivePrefixLength = DefaultPrefixLength;
            dnsServerIps = Array.Empty<IpAddress>();
            errorMessage = string.Empty;

            NetworkNodeState serverNode = RuntimeContext.SourceComputerDevice.GetNetworkNodeOrThrow();
            NetworkInterfaceState serverInterface = serverNode.GetInterfaceBySegment(clientInterface.SegmentId);

            if (serverInterface == null) {
                errorMessage = "DHCP server has no interface on client segment '" + clientInterface.SegmentId + "'.";
                return false;
            }

            if (serverInterface.IpAddress.IsZero || serverInterface.IpAddress.IsLoopback) {
                errorMessage = "DHCP server interface on segment '" + clientInterface.SegmentId + "' does not have a valid routable IP.";
                return false;
            }

            effectivePrefixLength = PrefixLength > 0 && PrefixLength <= 32
                ? PrefixLength
                : (serverInterface.PrefixLength > 0 ? serverInterface.PrefixLength : DefaultPrefixLength);

            defaultGateway = ResolveGateway(serverInterface);

            if (TryResolveConfiguredPool(
                    prefersPublicAddress,
                    out poolStart,
                    out poolEnd,
                    out string configuredPoolError)) {
                dnsServerIps = ParseDnsServers(defaultGateway);
                return true;
            }

            if (!string.IsNullOrWhiteSpace(configuredPoolError)) {
                errorMessage = configuredPoolError;
                return false;
            }

            uint mask = IpSubnet.PrefixToMask(effectivePrefixLength);
            uint network = serverInterface.IpAddress.Value & mask;
            uint broadcast = network | ~mask;

            if (!TryBuildDefaultPool(
                    network,
                    broadcast,
                    serverInterface.IpAddress.Value,
                    out poolStart,
                    out poolEnd)) {
                errorMessage =
                    "DHCP server could not derive a default pool for segment '" + clientInterface.SegmentId + "'.";
                return false;
            }

            dnsServerIps = ParseDnsServers(defaultGateway);
            return true;
        }

        private bool TryResolveConfiguredPool(
            bool prefersPublicAddress,
            out IpAddress poolStart,
            out IpAddress poolEnd,
            out string errorMessage
        ) {
            poolStart = default;
            poolEnd = default;
            errorMessage = string.Empty;

            string chosenStart = prefersPublicAddress && !string.IsNullOrWhiteSpace(PublicPoolStart)
                ? PublicPoolStart
                : PoolStart;

            string chosenEnd = prefersPublicAddress && !string.IsNullOrWhiteSpace(PublicPoolEnd)
                ? PublicPoolEnd
                : PoolEnd;

            if (string.IsNullOrWhiteSpace(chosenStart) && string.IsNullOrWhiteSpace(chosenEnd)) {
                return false;
            }

            if (string.IsNullOrWhiteSpace(chosenStart) || string.IsNullOrWhiteSpace(chosenEnd)) {
                errorMessage = "Configured DHCP pool is incomplete.";
                return false;
            }

            if (!IpAddress.TryParse(chosenStart, out poolStart) || !IpAddress.TryParse(chosenEnd, out poolEnd)) {
                errorMessage = "Configured DHCP pool contains invalid IP addresses.";
                return false;
            }

            if (poolEnd.Value < poolStart.Value) {
                errorMessage = "Configured DHCP pool end is below pool start.";
                return false;
            }

            return true;
        }

        private IpAddress ResolveGateway(NetworkInterfaceState serverInterface) {
            if (!string.IsNullOrWhiteSpace(Gateway) && IpAddress.TryParse(Gateway, out IpAddress configuredGateway)) {
                return configuredGateway;
            }

            return serverInterface.IpAddress;
        }

        private static bool TryBuildDefaultPool(
            uint network,
            uint broadcast,
            uint gateway,
            out IpAddress poolStart,
            out IpAddress poolEnd
        ) {
            poolStart = default;
            poolEnd = default;

            uint firstUsable = network + 1;
            uint lastUsable = broadcast - 1;

            if (lastUsable <= firstUsable) {
                return false;
            }

            uint desiredStart = network + DefaultPoolStartHost;
            uint desiredEnd = network + DefaultPoolEndHost;

            uint start = Math.Max(firstUsable, desiredStart);
            uint end = Math.Min(lastUsable, desiredEnd);

            if (gateway >= start && gateway <= end) {
                if (gateway == start) {
                    start++;
                } else if (gateway == end) {
                    end--;
                }
            }

            if (end <= start) {
                start = firstUsable;
                end = lastUsable;

                if (gateway == start) {
                    start++;
                } else if (gateway == end) {
                    end--;
                }
            }

            if (end <= start) {
                return false;
            }

            poolStart = new IpAddress(start);
            poolEnd = new IpAddress(end);
            return true;
        }

        private string BuildLeaseAuthorityId(string segmentId) {
            return "dhcp:" + RuntimeContext.SourceComputerDevice.Id + ":" + Process.Pid + ":" + segmentId;
        }

        private IReadOnlyList<IpAddress> ParseDnsServers(IpAddress fallbackServerIp) {
            List<IpAddress> dnsServerIps = new();

            if (!string.IsNullOrWhiteSpace(DnsServers)) {
                string[] dnsParts = DnsServers.Split(',');
                for (int i = 0; i < dnsParts.Length; i++) {
                    string value = dnsParts[i].Trim();
                    if (string.IsNullOrWhiteSpace(value)) {
                        continue;
                    }

                    if (IpAddress.TryParse(value, out IpAddress dnsIp)) {
                        dnsServerIps.Add(dnsIp);
                    }
                }
            }

            if (dnsServerIps.Count == 0 && !fallbackServerIp.IsZero) {
                dnsServerIps.Add(fallbackServerIp);
            }

            return dnsServerIps;
        }

        private sealed class DhcpdCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "dhcpd";
            public string HelpText =>
                "dhcpd [pool_start] [pool_end] [gateway] [prefix_length] [lease_seconds] [dns_servers] [public_pool_start] [public_pool_end] [port]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                if (context == null) {
                    throw new ArgumentNullException(nameof(context));
                }

                if (instance is not DhcpServerProgramInstance dhcpd) {
                    throw new InvalidOperationException(
                        "DHCP server command adapter requires a DhcpServerProgramInstance."
                    );
                }

                if (context.Arguments.Length == 0) {
                    dhcpd.Start();
                    return ShellCommandResult.Ok(
                        "dhcpd listening on udp/" +
                        dhcpd.Port +
                        " with per-segment automatic defaults"
                    );
                }

                if (context.Arguments.Length > 9) {
                    return ShellCommandResult.Error(
                        "dhcpd: usage: dhcpd [pool_start] [pool_end] [gateway] [prefix_length] [lease_seconds] [dns_servers] [public_pool_start] [public_pool_end] [port]"
                    );
                }

                string poolStart = context.Arguments.Length > 0 ? context.Arguments[0] : string.Empty;
                string poolEnd = context.Arguments.Length > 1 ? context.Arguments[1] : string.Empty;
                string gateway = context.Arguments.Length > 2 ? context.Arguments[2] : string.Empty;
                int prefixLength = DefaultPrefixLength;
                int leaseSeconds = DefaultLeaseSeconds;
                string dnsServers = context.Arguments.Length > 5 ? context.Arguments[5] : string.Empty;
                string publicPoolStart = context.Arguments.Length > 6 ? context.Arguments[6] : string.Empty;
                string publicPoolEnd = context.Arguments.Length > 7 ? context.Arguments[7] : string.Empty;
                int port = DefaultPort;

                if (context.Arguments.Length > 3 && !int.TryParse(context.Arguments[3], out prefixLength)) {
                    return ShellCommandResult.Error("dhcpd: invalid prefix length '" + context.Arguments[3] + "'");
                }

                if (context.Arguments.Length > 4 && !int.TryParse(context.Arguments[4], out leaseSeconds)) {
                    return ShellCommandResult.Error("dhcpd: invalid lease duration '" + context.Arguments[4] + "'");
                }

                if (context.Arguments.Length > 8 && !int.TryParse(context.Arguments[8], out port)) {
                    return ShellCommandResult.Error("dhcpd: invalid port '" + context.Arguments[8] + "'");
                }

                try {
                    dhcpd.Configure(
                        port,
                        poolStart,
                        poolEnd,
                        gateway,
                        prefixLength,
                        leaseSeconds,
                        dnsServers,
                        publicPoolStart,
                        publicPoolEnd
                    );
                } catch (Exception exception) {
                    return ShellCommandResult.Error("dhcpd: " + exception.Message);
                }

                dhcpd.Start();

                return ShellCommandResult.Ok(
                    "dhcpd listening on udp/" +
                    dhcpd.Port +
                    " " +
                    (string.IsNullOrWhiteSpace(dhcpd.PoolStart) || string.IsNullOrWhiteSpace(dhcpd.PoolEnd)
                        ? "with per-segment automatic defaults"
                        : ("pool " + dhcpd.PoolStart + "-" + dhcpd.PoolEnd)) +
                    " lease=" +
                    dhcpd.LeaseSeconds.ToString(CultureInfo.InvariantCulture) +
                    "s"
                );
            }
        }
    }
}
