using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public static class NetworkTransferEstimator {
        public static TransferEstimateResult EstimateDownload(ComputerWorldState computerWorld, string sourceNodeId,
            IpAddress destinationIp, long size) {
            return Estimate(computerWorld, sourceNodeId, destinationIp, size, TransferDirection.Download);
        }

        public static TransferEstimateResult EstimateUpload(ComputerWorldState computerWorld, string sourceNodeId,
            IpAddress destinationIp, long size) {
            return Estimate(computerWorld, sourceNodeId, destinationIp, size, TransferDirection.Upload);
        }

        public static TransferEstimateResult Estimate(ComputerWorldState computerWorld, string sourceNodeId,
            IpAddress destinationIp, long size, TransferDirection direction) {
            if (computerWorld == null) {
                throw new ArgumentNullException(nameof(computerWorld), "Network state cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(sourceNodeId)) {
                throw new ArgumentException("Source node ID cannot be null or empty.", nameof(sourceNodeId));
            }

            if (size < 0) {
                throw new ArgumentOutOfRangeException(nameof(size), "Transfer size cannot be negative.");
            }

            var sourceNode = computerWorld.GetNodeById(sourceNodeId);
            if (sourceNode == null) {
                throw new InvalidOperationException("Transfer estimate source node was not found: " + sourceNodeId);
            }

            var route = TraceRoute(computerWorld, sourceNode, destinationIp);
            if (!route.Success) {
                return TransferEstimateResult.Error(route.Status, route.Message, route.Hops);
            }

            if (size == 0) {
                return TransferEstimateResult.Ok(0d, route.TotalLatency, route.Hops);
            }

            var throughput = route.Throughput;
            if (throughput <= 0d) {
                return TransferEstimateResult.Error("no_capacity", "Resolved path has no usable transfer capacity.",
                    route.Hops);
            }

            var bytesPerSecond = throughput / 8d;
            var seconds = size / bytesPerSecond;
            var totalSeconds = seconds + route.TotalLatency / 1000d;

            return TransferEstimateResult.Ok(totalSeconds, route.TotalLatency, route.Hops, throughput, direction);
        }

        private static RouteTraceResult TraceRoute(ComputerWorldState computerWorld, NetworkNodeState startNode,
            IpAddress destinationIp) {
            List<string> hops = new();
            HashSet<string> visited = new(StringComparer.Ordinal);

            var currentNode = startNode;
            var ttl = 32;
            var bottleneck = double.MaxValue;
            var totalLatency = 0f;

            while (ttl-- > 0) {
                if (currentNode == null) {
                    return RouteTraceResult.Fail("route_failed", "Routing failed because the current node was null.",
                        hops);
                }

                if (!currentNode.Online) {
                    return RouteTraceResult.Fail("offline", "Encountered an offline node during route tracing.", hops);
                }

                if (!visited.Add(currentNode.Id)) {
                    return RouteTraceResult.Fail("route_loop", "Routing loop detected during route tracing.", hops);
                }

                hops.Add(currentNode.Id);

                var destinationNode = computerWorld.GetNodeByIp(destinationIp);
                if (destinationNode != null &&
                    string.Equals(destinationNode.Id, currentNode.Id, StringComparison.Ordinal)) {
                    return RouteTraceResult.Succeed(hops, bottleneck == double.MaxValue ? 0d : bottleneck,
                        totalLatency);
                }

                var route = currentNode.ResolveRoute(destinationIp);
                if (route == null) {
                    return RouteTraceResult.Fail("no_route", "No route to host " + destinationIp + ".", hops);
                }

                var egress = currentNode.GetInterfaceById(route.InterfaceId);
                if (egress == null) {
                    throw new InvalidOperationException(
                        "Route references missing interface '" + route.InterfaceId + "' on node '" + currentNode.Id +
                        "'."
                    );
                }

                if (!egress.IsUp) {
                    return RouteTraceResult.Fail("link_down", "A required egress interface is down.", hops);
                }

                var segment = computerWorld.GetSegmentById(egress.SegmentId);
                if (segment == null) {
                    throw new InvalidOperationException(
                        "Missing network segment '" + egress.SegmentId + "' for interface '" + egress.Id + "'."
                    );
                }

                var targetHopIp = route.IsDirect ? destinationIp : route.NextHop;
                var nextNode = ResolveNextNode(computerWorld, currentNode, segment, targetHopIp, destinationIp);
                if (nextNode == null) {
                    return RouteTraceResult.Fail("next_hop_unreachable",
                        "Next hop could not be resolved while tracing route.", hops);
                }

                var ingress = nextNode.GetInterfaceByIp(targetHopIp);
                if (ingress == null) {
                    ingress = FindInterfaceTowardNode(computerWorld, nextNode, currentNode);
                }

                if (ingress == null) {
                    return RouteTraceResult.Fail("ingress_unresolved",
                        "Could not resolve ingress interface on next hop.", hops);
                }

                if (!ingress.IsUp) {
                    return RouteTraceResult.Fail("link_down", "A required ingress interface is down.", hops);
                }

                var hopCapacity = GetHopCapacity(egress, ingress, segment);
                var isTransitHop = hops.Count > 1;

                if (isTransitHop && currentNode.ForwardingEnabled && currentNode.TransitRate > 0) {
                    hopCapacity = Math.Min(hopCapacity, currentNode.TransitRate);
                    totalLatency += currentNode.TransitLatency;
                }

                bottleneck = Math.Min(bottleneck, hopCapacity);
                totalLatency += egress.Latency + segment.Latency + ingress.Latency;

                currentNode = nextNode;
            }

            return RouteTraceResult.Fail("ttl_expired", "Route tracing TTL expired before delivery.", hops);
        }

        private static double GetHopCapacity(NetworkInterfaceState egress, NetworkInterfaceState ingress,
            NetworkSegmentState segment) {
            double capacity = Math.Min(egress.UpstreamRate, ingress.DownstreamRate);

            if (segment.SharedRate > 0) {
                capacity = Math.Min(capacity, segment.SharedRate);
            }

            if (capacity <= 0d) {
                throw new InvalidOperationException(
                    "Transfer simulation resolved a non-positive hop capacity on segment '" + segment.Id + "'."
                );
            }

            return capacity;
        }

        private static NetworkNodeState ResolveNextNode(
            ComputerWorldState computerWorld,
            NetworkNodeState currentNode,
            NetworkSegmentState segment,
            IpAddress targetHopIp,
            IpAddress finalDestinationIp
        ) {
            foreach (var interfaceId in segment.AttachedInterfaceIds) {
                for (var nodeIndex = 0; nodeIndex < computerWorld.NetworkNodes.Count; nodeIndex++) {
                    var candidateNode = computerWorld.NetworkNodes[nodeIndex];
                    var candidateInterface = candidateNode.GetInterfaceById(interfaceId);

                    if (candidateInterface == null) {
                        continue;
                    }

                    if (!candidateInterface.IsUp) {
                        continue;
                    }

                    if (candidateInterface.IpAddress != targetHopIp) {
                        continue;
                    }

                    if (!string.Equals(candidateNode.Id, currentNode.Id, StringComparison.Ordinal) ||
                        targetHopIp == finalDestinationIp) {
                        return candidateNode;
                    }
                }
            }

            return null;
        }

        private static NetworkInterfaceState FindInterfaceTowardNode(ComputerWorldState computerWorld,
            NetworkNodeState source, NetworkNodeState neighbor) {
            for (var sourceInterfaceIndex = 0; sourceInterfaceIndex < source.Interfaces.Count; sourceInterfaceIndex++) {
                var sourceInterface = source.Interfaces[sourceInterfaceIndex];
                var segment = computerWorld.GetSegmentById(sourceInterface.SegmentId);
                if (segment == null) {
                    continue;
                }

                for (var attachedIndex = 0; attachedIndex < segment.AttachedInterfaceIds.Count; attachedIndex++) {
                    var interfaceId = segment.AttachedInterfaceIds[attachedIndex];
                    if (interfaceId == sourceInterface.Id) {
                        continue;
                    }

                    if (neighbor.GetInterfaceById(interfaceId) != null) {
                        return sourceInterface;
                    }
                }
            }

            return null;
        }

        private readonly struct RouteTraceResult {
            private RouteTraceResult(bool success, string status, string message, List<string> hops, double throughput,
                float totalLatency) {
                Success = success;
                Status = status;
                Message = message;
                Hops = hops;
                Throughput = throughput;
                TotalLatency = totalLatency;
            }

            public bool Success { get; }
            public string Status { get; }
            public string Message { get; }
            public List<string> Hops { get; }
            public double Throughput { get; }
            public float TotalLatency { get; }

            public static RouteTraceResult Succeed(List<string> hops, double throughput, float totalLatency) {
                return new RouteTraceResult(true, "ok", string.Empty, hops, throughput, totalLatency);
            }

            public static RouteTraceResult Fail(string status, string message, List<string> hops) {
                return new RouteTraceResult(false, status, message, hops, 0d, 0f);
            }
        }
    }

    public enum TransferDirection {
        Download,
        Upload
    }

    public sealed class TransferEstimateResult {
        private TransferEstimateResult(
            bool success,
            string status,
            string message,
            double duration,
            float latency,
            IReadOnlyList<string> hops,
            double throughput,
            TransferDirection direction
        ) {
            Success = success;
            Status = status ?? string.Empty;
            Message = message ?? string.Empty;
            Duration = duration;
            Latency = latency;
            Hops = hops ?? Array.Empty<string>();
            Throughput = throughput;
            Direction = direction;
        }

        /// <summary>
        ///     Whether the transfer estimate succeeded.
        /// </summary>
        public bool Success { get; }

        /// <summary>
        ///     Machine-readable estimate status.
        /// </summary>
        public string Status { get; }

        /// <summary>
        ///     Human-readable error message when estimation fails.
        /// </summary>
        public string Message { get; }

        /// <summary>
        ///     Estimated total transfer duration in seconds.
        /// </summary>
        public double Duration { get; }

        /// <summary>
        ///     Estimated one-way route latency in milliseconds.
        /// </summary>
        public float Latency { get; }

        /// <summary>
        ///     Resolved route hops used for the estimate.
        /// </summary>
        public IReadOnlyList<string> Hops { get; }

        /// <summary>
        ///     Effective bottleneck throughput in bits per second.
        /// </summary>
        public double Throughput { get; }

        /// <summary>
        ///     Whether the estimate was computed for a download or upload.
        /// </summary>
        public TransferDirection Direction { get; }

        public static TransferEstimateResult Ok(
            double duration,
            float latency,
            IReadOnlyList<string> hops,
            double throughput = 0d,
            TransferDirection direction = TransferDirection.Download
        ) {
            return new TransferEstimateResult(true, "ok", string.Empty, duration, latency, hops, throughput, direction);
        }

        public static TransferEstimateResult Error(string status, string message, IReadOnlyList<string> hops) {
            if (string.IsNullOrWhiteSpace(status)) {
                throw new ArgumentException("Estimate error status cannot be null or empty.", nameof(status));
            }

            return new TransferEstimateResult(false, status, message, 0d, 0f, hops, 0d, TransferDirection.Download);
        }
    }
}