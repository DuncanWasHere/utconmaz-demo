using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class NetworkNodeState {
        [SerializeField] private string id = ComputerId.NewId("node");
        [SerializeField] private string hostName;
        [SerializeField] private bool online = true;
        [SerializeField] private bool forwardingEnabled;
        [SerializeField] private int transitRate;
        [SerializeField] private float transitLatency;
        [SerializeField] private List<NetworkInterfaceState> interfaces = new();
        [SerializeField] private List<RouteEntry> routes = new();
        [SerializeField] private List<ArpEntry> arpCache = new();
        [SerializeField] private List<FirewallRule> firewallRules = new();
        [SerializeField] private List<PortBindingState> portBindings = new();

        [NonSerialized] private ComputerDeviceState computerDevice;
        [NonSerialized] private ComputerWorldState computerWorld;

        public NetworkNodeState(ComputerDeviceState computerDevice, string hostName, bool forwardingEnabled)
            : this(ComputerId.NewId("node"), computerDevice, hostName, forwardingEnabled) {
        }

        public NetworkNodeState(string id, ComputerDeviceState computerDevice, string hostName, bool forwardingEnabled) {
            if (string.IsNullOrWhiteSpace(id)) {
                throw new ArgumentException("Node ID cannot be null or empty.", nameof(id));
            }

            if (computerDevice == null) {
                throw new ArgumentNullException(nameof(computerDevice), "Network node must have a computer device.");
            }

            this.id = id;
            this.hostName = string.IsNullOrWhiteSpace(hostName) ? string.Empty : ComputerName.NormalizeHost(hostName);
            this.forwardingEnabled = forwardingEnabled;

            BindComputerDevice(computerDevice);
        }

        public string Id => id;
        public string HostName => hostName;
        public bool Online => online;
        public bool ForwardingEnabled => forwardingEnabled;
        public int TransitRate => transitRate;
        public float TransitLatency => transitLatency;
        public ComputerDeviceState ComputerDevice => computerDevice;
        public ComputerWorldState ComputerWorld => computerWorld;
        public IReadOnlyList<NetworkInterfaceState> Interfaces => interfaces;
        public IReadOnlyList<RouteEntry> Routes => routes;
        public IReadOnlyList<ArpEntry> ArpCache => arpCache;
        public IReadOnlyList<FirewallRule> FirewallRules => firewallRules;
        public IReadOnlyList<PortBindingState> PortBindings => portBindings;

        public void BindComputerWorld(ComputerWorldState world) {
            if (world == null) {
                throw new ArgumentNullException(nameof(world), "Cannot bind a null computer world.");
            }

            if (computerWorld != null && !ReferenceEquals(computerWorld, world)) {
                throw new InvalidOperationException(
                    "Network node '" + id + "' is already bound to a different computer world."
                );
            }

            computerWorld = world;

            if (computerDevice != null) {
                computerDevice.BindComputerWorld(world);
            }
        }

        public ComputerWorldState GetComputerWorldOrThrow() {
            if (computerWorld != null) {
                return computerWorld;
            }

            throw new InvalidOperationException("Network node '" + id + "' is not bound to a computer world.");
        }

        public void BindComputerDevice(ComputerDeviceState device) {
            if (device == null) {
                throw new ArgumentNullException(nameof(device), "Cannot bind a null computer device.");
            }

            if (computerDevice != null && !ReferenceEquals(computerDevice, device)) {
                throw new InvalidOperationException(
                    "Network node '" + id + "' is already bound to computer device '" + computerDevice.Id + "'."
                );
            }

            computerDevice = device;

            if (!ReferenceEquals(device.NetworkNode, this)) {
                device.BindNetworkNode(this);
            }

            if (computerWorld != null) {
                device.BindComputerWorld(computerWorld);
            }
        }

        public void UnbindComputerDevice(ComputerDeviceState device = null) {
            if (computerDevice == null) {
                return;
            }

            if (device != null && !ReferenceEquals(computerDevice, device)) {
                return;
            }

            ComputerDeviceState boundDevice = computerDevice;
            computerDevice = null;

            if (ReferenceEquals(boundDevice.NetworkNode, this)) {
                boundDevice.UnbindNetworkNode(this);
            }
        }

        public ComputerDeviceState GetComputerDeviceOrThrow() {
            if (computerDevice != null) {
                return computerDevice;
            }

            throw new InvalidOperationException("Network node '" + id + "' is not bound to a computer device.");
        }

        public void SetHostName(string value) {
            hostName = string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : ComputerName.NormalizeHost(value);
        }

        public void SetOnline(bool value) {
            online = value;
        }

        public void SetForwardingEnabled(bool value) {
            forwardingEnabled = value;
        }

        public void SetTransferProfile(int transitRate, float transitLatency) {
            if (transitRate < 0) {
                throw new ArgumentOutOfRangeException(nameof(transitRate), "Transit rate cannot be negative.");
            }

            if (transitLatency < 0f) {
                throw new ArgumentOutOfRangeException(nameof(transitLatency), "Transit latency cannot be negative.");
            }

            this.transitRate = transitRate;
            this.transitLatency = transitLatency;
        }

        public void AddInterface(NetworkInterfaceState networkInterface) {
            if (networkInterface == null) {
                throw new ArgumentNullException(nameof(networkInterface), "Cannot add a null interface.");
            }

            for (int i = 0; i < interfaces.Count; i++) {
                NetworkInterfaceState existing = interfaces[i];
                if (string.Equals(existing.Name, networkInterface.Name, StringComparison.OrdinalIgnoreCase)) {
                    throw new InvalidOperationException(
                        "Duplicate interface name on node '" +
                        (string.IsNullOrWhiteSpace(hostName) ? id : hostName) +
                        "': " +
                        networkInterface.Name
                    );
                }
            }

            interfaces.Add(networkInterface);
        }

        public bool RemoveInterface(string interfaceId) {
            if (string.IsNullOrWhiteSpace(interfaceId)) {
                return false;
            }

            for (int i = 0; i < interfaces.Count; i++) {
                if (!string.Equals(interfaces[i].Id, interfaceId, StringComparison.Ordinal)) {
                    continue;
                }

                interfaces.RemoveAt(i);
                return true;
            }

            return false;
        }

        public void AddRoute(RouteEntry route) {
            if (route == null) {
                throw new ArgumentNullException(nameof(route), "Cannot add a null route.");
            }

            routes.Add(route);
        }

        public bool RemoveRoute(RouteEntry route) {
            if (route == null) {
                return false;
            }

            return routes.Remove(route);
        }

        public void ClearRoutes() {
            routes.Clear();
        }

        public void RemoveAutomaticRoutesForInterface(string interfaceId) {
            if (string.IsNullOrWhiteSpace(interfaceId)) {
                return;
            }

            for (int i = routes.Count - 1; i >= 0; i--) {
                RouteEntry route = routes[i];
                if (route == null) {
                    continue;
                }

                if (!string.Equals(route.InterfaceId, interfaceId, StringComparison.Ordinal)) {
                    continue;
                }

                if (route.Source != RouteSource.Connected &&
                    route.Source != RouteSource.Dynamic &&
                    route.Source != RouteSource.Default) {
                    continue;
                }

                routes.RemoveAt(i);
            }
        }

        public void ApplyDhcpLease(NetworkInterfaceState networkInterface, DhcpLeaseState lease) {
            if (networkInterface == null) {
                throw new ArgumentNullException(nameof(networkInterface));
            }

            if (lease == null) {
                throw new ArgumentNullException(nameof(lease));
            }

            networkInterface.ApplyDhcpLease(lease);
            RemoveAutomaticRoutesForInterface(networkInterface.Id);

            AddRoute(new RouteEntry(
                new IpSubnet(networkInterface.IpAddress, networkInterface.PrefixLength),
                default,
                networkInterface.Id,
                0,
                RouteSource.Connected
            ));

            if (!networkInterface.DefaultGateway.IsZero) {
                AddRoute(new RouteEntry(
                    new IpSubnet(default, 0),
                    networkInterface.DefaultGateway,
                    networkInterface.Id,
                    1,
                    RouteSource.Default
                ));
            }
        }

        public void AddFirewallRule(FirewallRule rule) {
            if (rule == null) {
                throw new ArgumentNullException(nameof(rule), "Cannot add a null firewall rule.");
            }

            firewallRules.Add(rule);
        }

        public bool RemoveFirewallRule(FirewallRule rule) {
            if (rule == null) {
                return false;
            }

            return firewallRules.Remove(rule);
        }

        public void AddPortBinding(PortBindingState binding) {
            if (binding == null) {
                throw new ArgumentNullException(nameof(binding), "Cannot add a null port binding.");
            }

            for (int i = 0; i < portBindings.Count; i++) {
                PortBindingState existing = portBindings[i];
                if (existing.Port == binding.Port && existing.Protocol == binding.Protocol) {
                    throw new InvalidOperationException(
                        "Port already bound on node '" +
                        (string.IsNullOrWhiteSpace(hostName) ? id : hostName) +
                        "': " +
                        binding.Port +
                        "/" +
                        binding.Protocol
                    );
                }
            }

            portBindings.Add(binding);
        }

        public bool RemovePortBinding(PortBindingState binding) {
            if (binding == null) {
                return false;
            }

            return portBindings.Remove(binding);
        }

        public NetworkInterfaceState GetInterfaceById(string interfaceId) {
            for (int i = 0; i < interfaces.Count; i++) {
                NetworkInterfaceState networkInterface = interfaces[i];
                if (string.Equals(networkInterface.Id, interfaceId, StringComparison.Ordinal)) {
                    return networkInterface;
                }
            }

            return null;
        }

        public NetworkInterfaceState GetInterfaceByIp(IpAddress ipAddress) {
            for (int i = 0; i < interfaces.Count; i++) {
                NetworkInterfaceState networkInterface = interfaces[i];
                if (networkInterface.IpAddress == ipAddress) {
                    return networkInterface;
                }
            }

            return null;
        }

        public NetworkInterfaceState GetInterfaceBySegment(string segmentId) {
            if (string.IsNullOrWhiteSpace(segmentId)) {
                return null;
            }

            for (int i = 0; i < interfaces.Count; i++) {
                NetworkInterfaceState networkInterface = interfaces[i];
                if (string.Equals(networkInterface.SegmentId, segmentId, StringComparison.Ordinal)) {
                    return networkInterface;
                }
            }

            return null;
        }

        public bool HasInterfaceForDestination(IpAddress ipAddress) {
            return GetInterfaceByIp(ipAddress) != null;
        }

        public RouteEntry ResolveRoute(IpAddress destination) {
            RouteEntry best = null;

            for (int i = 0; i < routes.Count; i++) {
                RouteEntry route = routes[i];

                if (!route.Active || !route.Destination.Contains(destination)) {
                    continue;
                }

                if (best == null) {
                    best = route;
                    continue;
                }

                bool moreSpecific = route.Destination.PrefixLength > best.Destination.PrefixLength;
                bool lowerMetricSameSpecificity =
                    route.Destination.PrefixLength == best.Destination.PrefixLength &&
                    route.Metric < best.Metric;

                if (moreSpecific || lowerMetricSameSpecificity) {
                    best = route;
                }
            }

            return best;
        }

        public ProgramResponse SendPacket(Packet packet) {
            if (packet == null) {
                throw new ArgumentNullException(nameof(packet), "Cannot send a null packet.");
            }

            if (!online) {
                Debug.LogWarning(
                    "NetworkNodeState.SendPacket: source node '" +
                    DescribeNode() +
                    "' is offline for packet '" +
                    packet.Id +
                    "' to " +
                    packet.DestinationIp +
                    "."
                );
                return ProgramResponse.Error("source_offline", "Source node is offline.", new List<string>());
            }

            RouteEntry route = ResolveRoute(packet.DestinationIp);
            if (route == null) {
                Debug.LogWarning(
                    "NetworkNodeState.SendPacket: no route from '" +
                    DescribeNode() +
                    "' to " +
                    packet.DestinationIp +
                    ". Routes: " +
                    DescribeRoutes()
                );
                return ProgramResponse.Error("no_route", "No route to host " + packet.DestinationIp + ".", new List<string>());
            }

            NetworkInterfaceState egress = GetInterfaceById(route.InterfaceId);
            if (egress == null) {
                throw new InvalidOperationException(
                    "Route references missing interface '" + route.InterfaceId + "' on node '" + hostName + "'."
                );
            }

            Debug.Log(
                "NetworkNodeState.SendPacket: node='" +
                DescribeNode() +
                "' packet='" +
                packet.Id +
                "' destination=" +
                packet.DestinationIp +
                " route=" +
                DescribeRoute(route) +
                " egress=" +
                DescribeInterface(egress)
            );

            if (!egress.IsUp) {
                Debug.LogWarning(
                    "NetworkNodeState.SendPacket: egress interface is down. node='" +
                    DescribeNode() +
                    "' egress=" +
                    DescribeInterface(egress)
                );
                return ProgramResponse.Error("egress_down", "Egress interface is down.", new List<string>());
            }

            ProgramResponse outputFirewallResponse = ApplyFirewall(packet, FirewallDirection.Output, egress.Id);
            if (outputFirewallResponse != null) {
                return outputFirewallResponse;
            }

            return ForwardPacket(packet, route, egress);
        }

        public ProgramResponse ReceivePacket(Packet packet, string ingressInterfaceId) {
            if (packet == null) {
                throw new ArgumentNullException(nameof(packet), "Cannot receive a null packet.");
            }

            if (!online) {
                Debug.LogWarning(
                    "NetworkNodeState.ReceivePacket: node='" +
                    DescribeNode() +
                    "' is offline for packet '" +
                    packet.Id +
                    "'."
                );
                return ProgramResponse.Error("offline", "Destination node is offline.", CloneHops(packet));
            }

            packet.AddHop(id);

            Debug.Log(
                "NetworkNodeState.ReceivePacket: node='" +
                DescribeNode() +
                "' packet='" +
                packet.Id +
                "' ingressInterfaceId='" +
                ingressInterfaceId +
                "' destination=" +
                packet.DestinationIp +
                " source=" +
                packet.SourceIp
            );

            ProgramResponse inputFirewallResponse = ApplyFirewall(packet, FirewallDirection.Input, ingressInterfaceId);
            if (inputFirewallResponse != null) {
                return inputFirewallResponse;
            }

            if (HasInterfaceForDestination(packet.DestinationIp)) {
                Debug.Log(
                    "NetworkNodeState.ReceivePacket: packet '" +
                    packet.Id +
                    "' reached local destination on node '" +
                    DescribeNode() +
                    "'."
                );

                ProgramResponse localResponse = GetComputerDeviceOrThrow().DispatchLocalPacket(packet);
                return AttachHops(localResponse, packet);
            }

            if (!forwardingEnabled) {
                Debug.LogWarning(
                    "NetworkNodeState.ReceivePacket: node '" +
                    DescribeNode() +
                    "' is not forwarding packet '" +
                    packet.Id +
                    "' for " +
                    packet.DestinationIp +
                    "."
                );
                return ProgramResponse.Error(
                    "not_forwarding",
                    "Node '" + DescribeNode() + "' is not forwarding packets.",
                    CloneHops(packet)
                );
            }

            ProgramResponse forwardFirewallResponse = ApplyFirewall(packet, FirewallDirection.Forward, ingressInterfaceId);
            if (forwardFirewallResponse != null) {
                return forwardFirewallResponse;
            }

            packet.DecrementTtl();
            if (packet.Ttl <= 0) {
                Debug.LogWarning(
                    "NetworkNodeState.ReceivePacket: TTL expired for packet '" +
                    packet.Id +
                    "' on node '" +
                    DescribeNode() +
                    "'."
                );
                return ProgramResponse.Error("ttl_expired", "Routing TTL expired before delivery.", CloneHops(packet));
            }

            RouteEntry route = ResolveRoute(packet.DestinationIp);
            if (route == null) {
                Debug.LogWarning(
                    "NetworkNodeState.ReceivePacket: no route from node '" +
                    DescribeNode() +
                    "' to " +
                    packet.DestinationIp +
                    ". Routes: " +
                    DescribeRoutes()
                );
                return ProgramResponse.Error("no_route", "No route to host " + packet.DestinationIp + ".", CloneHops(packet));
            }

            NetworkInterfaceState egress = GetInterfaceById(route.InterfaceId);
            if (egress == null) {
                throw new InvalidOperationException(
                    "Route references missing interface '" + route.InterfaceId + "' on node '" + DescribeNode() + "'."
                );
            }

            Debug.Log(
                "NetworkNodeState.ReceivePacket: forwarding packet='" +
                packet.Id +
                "' on node='" +
                DescribeNode() +
                "' route=" +
                DescribeRoute(route) +
                " egress=" +
                DescribeInterface(egress)
            );

            if (!egress.IsUp) {
                Debug.LogWarning(
                    "NetworkNodeState.ReceivePacket: forwarding interface is down. node='" +
                    DescribeNode() +
                    "' egress=" +
                    DescribeInterface(egress)
                );
                return ProgramResponse.Error("egress_down", "Forwarding interface is down.", CloneHops(packet));
            }

            ProgramResponse outputFirewallResponse = ApplyFirewall(packet, FirewallDirection.Output, egress.Id);
            if (outputFirewallResponse != null) {
                return outputFirewallResponse;
            }

            return ForwardPacket(packet, route, egress);
        }

        private ProgramResponse ForwardPacket(Packet packet, RouteEntry route, NetworkInterfaceState egress) {
            ComputerWorldState world = GetComputerWorldOrThrow();
            NetworkSegmentState segment = world.GetSegmentById(egress.SegmentId);
            if (segment == null) {
                throw new InvalidOperationException(
                    "Missing network segment '" + egress.SegmentId + "' for interface '" + egress.Name + "'."
                );
            }

            IpAddress nextHopIp = route.IsDirect ? packet.DestinationIp : route.NextHop;

            Debug.Log(
                "NetworkNodeState.ForwardPacket: node='" +
                DescribeNode() +
                "' packet='" +
                packet.Id +
                "' destination=" +
                packet.DestinationIp +
                " nextHop=" +
                nextHopIp +
                " direct=" +
                route.IsDirect +
                " egress=" +
                DescribeInterface(egress) +
                " route=" +
                DescribeRoute(route) +
                " candidates=[" +
                DescribeSegmentCandidates(world, segment, id) +
                "]"
            );

            foreach (string interfaceId in segment.AttachedInterfaceIds) {
                if (!world.TryGetNodeByInterfaceId(interfaceId, out NetworkNodeState nextNode, out NetworkInterfaceState nextInterface)) {
                    continue;
                }

                if (!nextInterface.IsUp) {
                    continue;
                }

                if (nextInterface.IpAddress != nextHopIp) {
                    continue;
                }

                if (string.Equals(nextNode.Id, id, StringComparison.Ordinal)) {
                    continue;
                }

                Debug.Log(
                    "NetworkNodeState.ForwardPacket: resolved next hop for packet '" +
                    packet.Id +
                    "' from node '" +
                    DescribeNode() +
                    "' to node '" +
                    nextNode.DescribeNode() +
                    "' via interface " +
                    DescribeInterface(nextInterface)
                );

                return nextNode.ReceivePacket(packet, nextInterface.Id);
            }

            Debug.LogError(
                "NetworkNodeState.ForwardPacket: next hop unresolved. node='" +
                DescribeNode() +
                "' packet='" +
                packet.Id +
                "' destination=" +
                packet.DestinationIp +
                " nextHop=" +
                nextHopIp +
                " egress=" +
                DescribeInterface(egress) +
                " route=" +
                DescribeRoute(route) +
                " routes=[" +
                DescribeRoutes() +
                "] candidates=[" +
                DescribeSegmentCandidates(world, segment, id) +
                "]"
            );

            return ProgramResponse.Error("next_hop_unreachable", "Next hop could not be resolved.", CloneHops(packet));
        }

        private ProgramResponse ApplyFirewall(Packet packet, FirewallDirection direction, string interfaceId) {
            for (int i = 0; i < firewallRules.Count; i++) {
                FirewallRule rule = firewallRules[i];
                if (rule == null || !rule.Matches(packet, direction, interfaceId)) {
                    continue;
                }

                switch (rule.Action) {
                    case FirewallAction.Allow:
                        return null;

                    case FirewallAction.Drop:
                        return ProgramResponse.Error(
                            "firewall_drop",
                            "Packet dropped by firewall on node '" + DescribeNode() + "'.",
                            CloneHops(packet)
                        );

                    case FirewallAction.Reject:
                        return ProgramResponse.Error(
                            "firewall_reject",
                            "Packet rejected by firewall on node '" + DescribeNode() + "'.",
                            CloneHops(packet)
                        );

                    case FirewallAction.LogOnly:
                        Debug.Log(
                            "NetworkNodeState: Firewall log match on node '" +
                            DescribeNode() +
                            "' for packet '" +
                            packet.Id +
                            "' direction=" +
                            direction +
                            " iface=" +
                            interfaceId +
                            "."
                        );
                        continue;
                }
            }

            return null;
        }

        private static ProgramResponse AttachHops(ProgramResponse response, Packet packet) {
            if (response == null) {
                return ProgramResponse.Error("null_response", "Packet handling returned a null response.", CloneHops(packet));
            }

            if (response.Hops != null && response.Hops.Count > 0) {
                return response;
            }

            if (response.Success) {
                return ProgramResponse.Ok(response.Payload, CloneHops(packet));
            }

            return ProgramResponse.Error(response.Status, response.Payload, CloneHops(packet));
        }

        private static List<string> CloneHops(Packet packet) {
            List<string> hops = new();

            if (packet == null || packet.HopNodeIds == null) {
                return hops;
            }

            for (int i = 0; i < packet.HopNodeIds.Count; i++) {
                hops.Add(packet.HopNodeIds[i]);
            }

            return hops;
        }

        private static string DescribeRoute(RouteEntry route) {
            if (route == null) {
                return "(null)";
            }

            return "{dest=" +
                   route.Destination +
                   ", nextHop=" +
                   route.NextHop +
                   ", iface=" +
                   route.InterfaceId +
                   ", metric=" +
                   route.Metric +
                   ", source=" +
                   route.Source +
                   ", direct=" +
                   route.IsDirect +
                   "}";
        }

        private string DescribeRoutes() {
            if (routes == null || routes.Count == 0) {
                return "(none)";
            }

            StringBuilder builder = new StringBuilder();

            for (int i = 0; i < routes.Count; i++) {
                if (i > 0) {
                    builder.Append("; ");
                }

                builder.Append(DescribeRoute(routes[i]));
            }

            return builder.ToString();
        }

        private static string DescribeInterface(NetworkInterfaceState networkInterface) {
            if (networkInterface == null) {
                return "(null)";
            }

            return "{id=" +
                   networkInterface.Id +
                   ", name=" +
                   networkInterface.Name +
                   ", ip=" +
                   networkInterface.IpAddress +
                   "/" +
                   networkInterface.PrefixLength +
                   ", segment=" +
                   networkInterface.SegmentId +
                   ", up=" +
                   networkInterface.IsUp +
                   "}";
        }

        private static string DescribeSegmentCandidates(
            ComputerWorldState world,
            NetworkSegmentState segment,
            string currentNodeId
        ) {
            if (segment == null) {
                return "(no segment)";
            }

            StringBuilder builder = new StringBuilder();

            for (int i = 0; i < segment.AttachedInterfaceIds.Count; i++) {
                string interfaceId = segment.AttachedInterfaceIds[i];

                if (i > 0) {
                    builder.Append("; ");
                }

                if (!world.TryGetNodeByInterfaceId(interfaceId, out NetworkNodeState node, out NetworkInterfaceState networkInterface)) {
                    builder.Append("{iface=").Append(interfaceId).Append(", unresolved}");
                    continue;
                }

                builder.Append("{node=")
                    .Append(node.DescribeNode())
                    .Append(", current=")
                    .Append(string.Equals(node.Id, currentNodeId, StringComparison.Ordinal))
                    .Append(", iface=")
                    .Append(networkInterface.Id)
                    .Append(", name=")
                    .Append(networkInterface.Name)
                    .Append(", ip=")
                    .Append(networkInterface.IpAddress)
                    .Append("/")
                    .Append(networkInterface.PrefixLength)
                    .Append(", up=")
                    .Append(networkInterface.IsUp)
                    .Append(", segment=")
                    .Append(networkInterface.SegmentId)
                    .Append("}");
            }

            return builder.ToString();
        }

        private string DescribeNode() {
            if (!string.IsNullOrWhiteSpace(hostName)) {
                return hostName;
            }

            return id;
        }
    }
}
