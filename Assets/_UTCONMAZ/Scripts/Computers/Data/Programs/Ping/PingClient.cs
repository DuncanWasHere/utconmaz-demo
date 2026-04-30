using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class PingClient {
        private const string DefaultDnsHostName = "dns";

        public PingClient(ProgramRuntimeContext runtimeContext) {
            RuntimeContext = runtimeContext ?? throw new ArgumentNullException(nameof(runtimeContext));
            DnsClient = new DnsClient(runtimeContext, DefaultDnsHostName);
        }

        public ProgramRuntimeContext RuntimeContext { get; }
        public DnsClient DnsClient { get; }

        public PingResult PingHost(string hostName) {
            if (string.IsNullOrWhiteSpace(hostName)) {
                throw new ArgumentException("Ping host name cannot be null or empty.", nameof(hostName));
            }

            string normalizedHost = ComputerName.NormalizeHost(hostName);

            if (string.Equals(normalizedHost, "localhost", StringComparison.OrdinalIgnoreCase)) {
                return PingIp(IpAddress.FromBytes(127, 0, 0, 1));
            }

            DnsLookupResult dnsResult = ResolveHostName(normalizedHost);
            if (!dnsResult.Success) {
                return PingResult.Error(dnsResult.Status, dnsResult.Message, dnsResult.Hops);
            }

            PingResult pingResult = PingIp(dnsResult.IpAddress);
            if (!pingResult.Success) {
                return PingResult.Error(
                    pingResult.Status,
                    pingResult.Message,
                    CombineHops(dnsResult.Hops, pingResult.Hops)
                );
            }

            return PingResult.Ok(
                "Reply from " + dnsResult.QueriedHostName + " (" + dnsResult.IpAddress + ")",
                CombineHops(dnsResult.Hops, pingResult.Hops)
            );
        }

        public PingResult PingIp(IpAddress ipAddress) {
            ComputerWorldState world = RuntimeContext.ComputerWorld;
            NetworkNodeState sourceNode = RuntimeContext.SourceComputerDevice.GetNetworkNodeOrThrow();

            if (!sourceNode.Online) {
                return PingResult.Error("source_offline", "Source node is offline.", Array.Empty<string>());
            }

            if (ipAddress.IsLoopback || sourceNode.GetInterfaceByIp(ipAddress) != null) {
                return PingResult.Ok("time<1ms", new[] { sourceNode.Id });
            }

            if (!TryTraceRoute(world, sourceNode, ipAddress, out List<string> hops, out string status, out string message)) {
                return PingResult.Error(status, message, hops);
            }

            return PingResult.Ok("time<1ms", hops);
        }

        private DnsLookupResult ResolveHostName(string hostName) {
            DnsLookupResult primaryResult = DnsClient.Resolve(hostName);
            if (primaryResult.Success) {
                return primaryResult;
            }

            if (!hostName.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) {
                return primaryResult;
            }

            string fallbackHost = hostName.Substring(4);
            if (string.IsNullOrWhiteSpace(fallbackHost)) {
                return primaryResult;
            }

            DnsLookupResult fallbackResult = DnsClient.Resolve(fallbackHost);
            if (fallbackResult.Success) {
                return fallbackResult;
            }

            return primaryResult;
        }

        private static bool TryTraceRoute(
            ComputerWorldState world,
            NetworkNodeState startNode,
            IpAddress destinationIp,
            out List<string> hops,
            out string status,
            out string message
        ) {
            hops = new List<string>();
            status = string.Empty;
            message = string.Empty;

            HashSet<string> visited = new(StringComparer.Ordinal);
            NetworkNodeState currentNode = startNode;
            int ttl = 32;

            while (ttl-- > 0) {
                if (currentNode == null) {
                    status = "route_failed";
                    message = "Routing failed because the current node was null.";
                    return false;
                }

                if (!currentNode.Online) {
                    status = "offline";
                    message = "Encountered an offline node during routing.";
                    return false;
                }

                if (!visited.Add(currentNode.Id)) {
                    status = "route_loop";
                    message = "Routing loop detected.";
                    return false;
                }

                hops.Add(currentNode.Id);

                NetworkNodeState destinationNode = world.GetNodeByIp(destinationIp);
                if (destinationNode != null &&
                    string.Equals(destinationNode.Id, currentNode.Id, StringComparison.Ordinal)) {
                    return true;
                }

                RouteEntry route = currentNode.ResolveRoute(destinationIp);
                if (route == null) {
                    status = "no_route";
                    message = "No route to host " + destinationIp + ".";
                    return false;
                }

                NetworkInterfaceState egress = currentNode.GetInterfaceById(route.InterfaceId);
                if (egress == null) {
                    throw new InvalidOperationException(
                        "Route references missing interface '" + route.InterfaceId + "' on node '" + currentNode.HostName + "'."
                    );
                }

                if (!egress.IsUp) {
                    status = "egress_down";
                    message = "Encountered a down interface during routing.";
                    return false;
                }

                NetworkSegmentState segment = world.GetSegmentById(egress.SegmentId);
                if (segment == null) {
                    status = "segment_missing";
                    message = "Missing network segment '" + egress.SegmentId + "'.";
                    return false;
                }

                IpAddress nextHopIp = route.IsDirect ? destinationIp : route.NextHop;
                NetworkNodeState nextNode = null;

                for (int i = 0; i < segment.AttachedInterfaceIds.Count; i++) {
                    string interfaceId = segment.AttachedInterfaceIds[i];
                    if (!world.TryGetNodeByInterfaceId(interfaceId, out NetworkNodeState candidateNode, out NetworkInterfaceState candidateInterface)) {
                        continue;
                    }

                    if (!candidateInterface.IsUp) {
                        continue;
                    }

                    if (candidateInterface.IpAddress != nextHopIp) {
                        continue;
                    }

                    if (string.Equals(candidateNode.Id, currentNode.Id, StringComparison.Ordinal)) {
                        continue;
                    }

                    nextNode = candidateNode;
                    break;
                }

                if (nextNode == null) {
                    status = "next_hop_unreachable";
                    message = "Next hop could not be resolved.";
                    return false;
                }

                currentNode = nextNode;
            }

            status = "ttl_expired";
            message = "Routing TTL expired before delivery.";
            return false;
        }

        private static IReadOnlyList<string> CombineHops(IReadOnlyList<string> first, IReadOnlyList<string> second) {
            if ((first == null || first.Count == 0) && (second == null || second.Count == 0)) {
                return Array.Empty<string>();
            }

            if (first == null || first.Count == 0) {
                return second ?? Array.Empty<string>();
            }

            if (second == null || second.Count == 0) {
                return first;
            }

            string[] combined = new string[first.Count + second.Count];

            for (int i = 0; i < first.Count; i++) {
                combined[i] = first[i];
            }

            for (int i = 0; i < second.Count; i++) {
                combined[first.Count + i] = second[i];
            }

            return combined;
        }
    }
}
