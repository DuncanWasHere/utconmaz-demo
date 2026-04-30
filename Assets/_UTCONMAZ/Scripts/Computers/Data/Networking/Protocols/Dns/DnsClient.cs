using System;

namespace Utconmaz.Computers {
    public sealed class DnsClient {
        private readonly int dnsPort;

        public DnsClient(ProgramRuntimeContext runtimeContext, string dnsHostName, int dnsPort = 53) {
            RuntimeContext = runtimeContext ?? throw new ArgumentNullException(nameof(runtimeContext));

            if (string.IsNullOrWhiteSpace(dnsHostName)) {
                throw new ArgumentException("DNS host name cannot be null or empty.", nameof(dnsHostName));
            }

            if (dnsPort <= 0 || dnsPort > 65535) {
                throw new ArgumentOutOfRangeException(nameof(dnsPort), "DNS port must be between 1 and 65535.");
            }

            DnsHostName = ComputerName.NormalizeHost(dnsHostName);
            this.dnsPort = dnsPort;
        }

        public ProgramRuntimeContext RuntimeContext { get; }
        public string DnsHostName { get; }

        public DnsLookupResult Resolve(string hostName) {
            if (string.IsNullOrWhiteSpace(hostName)) {
                throw new ArgumentException("DNS query host name cannot be null or empty.", nameof(hostName));
            }

            string normalizedHost = ComputerName.NormalizeHost(hostName);

            if (string.Equals(normalizedHost, "localhost", StringComparison.OrdinalIgnoreCase)) {
                return DnsLookupResult.Ok(normalizedHost, IpAddress.FromBytes(127, 0, 0, 1), Array.Empty<string>());
            }

            if (!RuntimeContext.ComputerWorld.TryResolveHost(DnsHostName, out IpAddress dnsIp)) {
                return DnsLookupResult.Error(
                    "dns_server_unreachable",
                    "Could not resolve DNS server '" + DnsHostName + "'.",
                    Array.Empty<string>()
                );
            }

            ProgramResponse response = SendPacket(
                RuntimeContext,
                dnsIp,
                dnsPort,
                PacketProtocol.Udp,
                "lookup",
                normalizedHost
            );

            if (!response.Success) {
                return DnsLookupResult.Error(response.Status, response.Payload, response.Hops);
            }

            if (!IpAddress.TryParse(response.Payload, out IpAddress resolvedIp)) {
                throw new InvalidOperationException("DNS service returned an invalid IP address payload: " +
                                                    response.Payload);
            }

            return DnsLookupResult.Ok(normalizedHost, resolvedIp, response.Hops);
        }

        private static ProgramResponse SendPacket(
            ProgramRuntimeContext runtimeContext,
            IpAddress destinationIp,
            int destinationPort,
            PacketProtocol protocol,
            string requestType,
            string payload
        ) {
            NetworkNodeState sourceNode = runtimeContext.SourceComputerDevice.GetNetworkNodeOrThrow();
            int sourcePort = ResolveEphemeralPort(runtimeContext.SourceProcessId);

            Packet packet = new Packet(
                ResolveSourceIp(sourceNode, destinationIp),
                destinationIp,
                protocol,
                sourcePort,
                destinationPort,
                requestType,
                payload
            );

            if (IsLocalAddress(sourceNode, destinationIp)) {
                RouteEntry localRoute = sourceNode.ResolveRoute(destinationIp);
                string ingressInterfaceId = localRoute != null ? localRoute.InterfaceId : string.Empty;
                return sourceNode.ReceivePacket(packet, ingressInterfaceId);
            }

            return sourceNode.SendPacket(packet);
        }

        private static bool IsLocalAddress(NetworkNodeState sourceNode, IpAddress destinationIp) {
            if (destinationIp.IsLoopback) {
                return true;
            }

            return sourceNode.GetInterfaceByIp(destinationIp) != null;
        }

        private static IpAddress ResolveSourceIp(NetworkNodeState sourceNode, IpAddress destinationIp) {
            if (destinationIp.IsLoopback) {
                return IpAddress.FromBytes(127, 0, 0, 1);
            }

            RouteEntry route = sourceNode.ResolveRoute(destinationIp);
            if (route != null) {
                NetworkInterfaceState egress = sourceNode.GetInterfaceById(route.InterfaceId);
                if (egress != null && !egress.IpAddress.IsZero) {
                    return egress.IpAddress;
                }
            }

            for (int i = 0; i < sourceNode.Interfaces.Count; i++) {
                NetworkInterfaceState networkInterface = sourceNode.Interfaces[i];
                if (networkInterface != null && !networkInterface.IpAddress.IsZero && !networkInterface.IpAddress.IsLoopback) {
                    return networkInterface.IpAddress;
                }
            }

            return IpAddress.FromBytes(127, 0, 0, 1);
        }

        private static int ResolveEphemeralPort(int processId) {
            int safeProcessId = Math.Max(1, processId);
            return 32768 + (safeProcessId % 28232);
        }
    }
}
