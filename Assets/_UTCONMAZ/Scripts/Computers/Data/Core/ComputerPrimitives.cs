using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Random = System.Random;

namespace Utconmaz.Computers {
    [Serializable]
    public struct MacAddress : IEquatable<MacAddress> {
        [SerializeField] private ulong value;

        public MacAddress(ulong value) {
            this.value = value & 0x0000FFFFFFFFFFFFUL;
        }

        public ulong Value => value;

        public static MacAddress Random(Random random) {
            if (random == null) {
                throw new ArgumentNullException(nameof(random),
                    "Cannot generate a MAC address without a random source.");
            }

            ulong upper = (ulong)(uint)random.Next(0, 1 << 24);
            ulong lower = (ulong)(uint)random.Next(0, 1 << 24);
            ulong combined = (upper << 24) | lower;

            combined &= 0x0000FCFFFFFFFFFFUL;
            combined |= 0x0000020000000000UL;

            return new MacAddress(combined);
        }

        public override string ToString() {
            return string.Format(
                "{0:X2}:{1:X2}:{2:X2}:{3:X2}:{4:X2}:{5:X2}",
                (value >> 40) & 0xFF,
                (value >> 32) & 0xFF,
                (value >> 24) & 0xFF,
                (value >> 16) & 0xFF,
                (value >> 8) & 0xFF,
                value & 0xFF
            );
        }

        public static bool TryParse(string text, out MacAddress address) {
            address = default;

            if (string.IsNullOrWhiteSpace(text)) {
                return false;
            }

            string[] parts = text.Split(':');
            if (parts.Length != 6) {
                return false;
            }

            ulong parsed = 0;
            for (int i = 0; i < parts.Length; i++) {
                if (!byte.TryParse(parts[i], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte partValue)) {
                    return false;
                }

                parsed = (parsed << 8) | partValue;
            }

            address = new MacAddress(parsed);
            return true;
        }

        public bool Equals(MacAddress other) {
            return value == other.value;
        }

        public override bool Equals(object obj) {
            return obj is MacAddress other && Equals(other);
        }

        public override int GetHashCode() {
            return value.GetHashCode();
        }

        public static bool operator ==(MacAddress left, MacAddress right) {
            return left.Equals(right);
        }

        public static bool operator !=(MacAddress left, MacAddress right) {
            return !left.Equals(right);
        }
    }

    [Serializable]
    public struct IpAddress : IEquatable<IpAddress>, IComparable<IpAddress> {
        [SerializeField] private uint value;

        public IpAddress(uint value) {
            this.value = value;
        }

        public uint Value => value;

        public byte A => (byte)(value >> 24);
        public byte B => (byte)(value >> 16);
        public byte C => (byte)(value >> 8);
        public byte D => (byte)value;

        public bool IsZero => value == 0;
        public bool IsLoopback => A == 127;

        public bool IsPrivate =>
            A == 10 ||
            (A == 172 && B >= 16 && B <= 31) ||
            (A == 192 && B == 168);

        public static IpAddress FromBytes(byte a, byte b, byte c, byte d) {
            return new IpAddress(
                ((uint)a << 24) |
                ((uint)b << 16) |
                ((uint)c << 8) |
                d
            );
        }

        public override string ToString() {
            return string.Format(CultureInfo.InvariantCulture, "{0}.{1}.{2}.{3}", A, B, C, D);
        }

        public static bool TryParse(string text, out IpAddress address) {
            address = default;

            if (string.IsNullOrWhiteSpace(text)) {
                return false;
            }

            string[] parts = text.Split('.');
            if (parts.Length != 4) {
                return false;
            }

            byte[] bytes = new byte[4];
            for (int i = 0; i < 4; i++) {
                if (!byte.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out bytes[i])) {
                    return false;
                }
            }

            address = FromBytes(bytes[0], bytes[1], bytes[2], bytes[3]);
            return true;
        }

        public bool Equals(IpAddress other) {
            return value == other.value;
        }

        public override bool Equals(object obj) {
            return obj is IpAddress other && Equals(other);
        }

        public override int GetHashCode() {
            return value.GetHashCode();
        }

        public int CompareTo(IpAddress other) {
            return value.CompareTo(other.value);
        }

        public static bool operator ==(IpAddress left, IpAddress right) {
            return left.Equals(right);
        }

        public static bool operator !=(IpAddress left, IpAddress right) {
            return !left.Equals(right);
        }
    }

    [Serializable]
    public struct IpSubnet : IEquatable<IpSubnet> {
        [SerializeField] private IpAddress network;
        [SerializeField] [Range(0, 32)] private int prefixLength;

        public IpSubnet(IpAddress address, int prefixLength) {
            if (prefixLength < 0 || prefixLength > 32) {
                throw new ArgumentOutOfRangeException(nameof(prefixLength), "Prefix length must be between 0 and 32.");
            }

            uint mask = PrefixToMask(prefixLength);
            network = new IpAddress(address.Value & mask);
            this.prefixLength = prefixLength;
        }

        public IpAddress Network => network;
        public int PrefixLength => prefixLength;
        public uint Mask => PrefixToMask(prefixLength);

        public bool Contains(IpAddress address) {
            return (address.Value & Mask) == network.Value;
        }

        public override string ToString() {
            return network + "/" + prefixLength;
        }

        public static uint PrefixToMask(int prefixLength) {
            if (prefixLength <= 0) {
                return 0;
            }

            if (prefixLength >= 32) {
                return 0xFFFFFFFF;
            }

            return 0xFFFFFFFFu << (32 - prefixLength);
        }

        public bool Equals(IpSubnet other) {
            return network == other.network && prefixLength == other.prefixLength;
        }

        public override bool Equals(object obj) {
            return obj is IpSubnet other && Equals(other);
        }

        public override int GetHashCode() {
            return HashCode.Combine(network, prefixLength);
        }

        public static bool operator ==(IpSubnet left, IpSubnet right) {
            return left.Equals(right);
        }

        public static bool operator !=(IpSubnet left, IpSubnet right) {
            return !left.Equals(right);
        }
    }

    public enum PacketProtocol {
        Unknown = 0,
        Icmp = 1,
        Tcp = 6,
        Udp = 17,
        Arp = 255
    }

    public enum FirewallDirection {
        Input = 0,
        Output = 1,
        Forward = 2
    }

    public enum FirewallAction {
        Allow = 0,
        Drop = 1,
        Reject = 2,
        LogOnly = 3
    }

    public enum RouteSource {
        Connected = 0,
        Static = 1,
        Dynamic = 2,
        Default = 3
    }

    public enum StorageDeviceKind {
        HardDisk = 0,
        FloppyDisk = 1,
        CdRom = 2,
        CdRw = 3
    }

    public static class ComputerId {
        public static string NewId(string prefix) {
            if (string.IsNullOrWhiteSpace(prefix)) {
                throw new ArgumentException("ID prefix cannot be null or empty.", nameof(prefix));
            }

            return prefix + "_" + Guid.NewGuid().ToString("N");
        }
    }

    public static class ComputerPath {
        public static string Normalize(string path) {
            if (string.IsNullOrWhiteSpace(path)) {
                throw new ArgumentException("Path cannot be null or empty.", nameof(path));
            }

            string normalized = path.Replace('\\', '/').Trim();

            if (!normalized.StartsWith("/")) {
                normalized = "/" + normalized;
            }

            while (normalized.Contains("//")) {
                normalized = normalized.Replace("//", "/");
            }

            string[] rawParts = normalized.Split('/');
            List<string> parts = new();

            for (int i = 0; i < rawParts.Length; i++) {
                string part = rawParts[i];

                if (string.IsNullOrWhiteSpace(part) || part == ".") {
                    continue;
                }

                if (part == "..") {
                    if (parts.Count > 0) {
                        parts.RemoveAt(parts.Count - 1);
                    }

                    continue;
                }

                parts.Add(part);
            }

            if (parts.Count == 0) {
                return "/";
            }

            return "/" + string.Join("/", parts);
        }

        public static string Combine(string left, string right) {
            if (string.IsNullOrWhiteSpace(left)) {
                throw new ArgumentException("Left path cannot be null or empty.", nameof(left));
            }

            if (string.IsNullOrWhiteSpace(right)) {
                throw new ArgumentException("Right path cannot be null or empty.", nameof(right));
            }

            string normalizedLeft = Normalize(left);
            string normalizedRight = right.Replace('\\', '/').Trim();

            if (normalizedRight.StartsWith("/")) {
                normalizedRight = normalizedRight.Substring(1);
            }

            if (string.IsNullOrWhiteSpace(normalizedRight)) {
                return normalizedLeft;
            }

            if (normalizedLeft == "/") {
                return Normalize("/" + normalizedRight);
            }

            return Normalize(normalizedLeft + "/" + normalizedRight);
        }

        public static string GetDirectoryName(string path) {
            string normalized = Normalize(path);

            if (normalized == "/") {
                return "/";
            }

            int lastSlashIndex = normalized.LastIndexOf('/');
            if (lastSlashIndex <= 0) {
                return "/";
            }

            return normalized.Substring(0, lastSlashIndex);
        }

        public static string GetFileName(string path) {
            string normalized = Normalize(path);

            if (normalized == "/") {
                return string.Empty;
            }

            int lastSlashIndex = normalized.LastIndexOf('/');
            if (lastSlashIndex < 0) {
                return normalized;
            }

            if (lastSlashIndex == normalized.Length - 1) {
                return string.Empty;
            }

            return normalized.Substring(lastSlashIndex + 1);
        }

        public static string GetParent(string path) {
            string normalized = Normalize(path);

            if (normalized == "/") {
                return "/";
            }

            int lastSlashIndex = normalized.LastIndexOf('/');
            if (lastSlashIndex <= 0) {
                return "/";
            }

            return normalized.Substring(0, lastSlashIndex);
        }
    }

    public static class ComputerName {
        public static string NormalizeHost(string hostName) {
            if (string.IsNullOrWhiteSpace(hostName)) {
                throw new ArgumentException("Host name cannot be null or empty.", nameof(hostName));
            }

            return hostName.Trim().ToLowerInvariant();
        }
    }

    [Serializable]
    public sealed class ArpEntry {
        [SerializeField] private IpAddress ipAddress;
        [SerializeField] private MacAddress macAddress;
        [SerializeField] private long learnedTicks;
        [SerializeField] private long expiresTicks;
        [SerializeField] private bool isStatic;

        public ArpEntry(IpAddress ipAddress, MacAddress macAddress, TimeSpan lifetime, bool isStatic) {
            this.ipAddress = ipAddress;
            this.macAddress = macAddress;
            this.isStatic = isStatic;

            DateTime now = DateTime.UtcNow;
            learnedTicks = now.Ticks;
            expiresTicks = isStatic ? DateTime.MaxValue.Ticks : now.Add(lifetime).Ticks;
        }

        public IpAddress IpAddress => ipAddress;
        public MacAddress MacAddress => macAddress;
        public bool IsStatic => isStatic;
        public bool IsExpired => !isStatic && DateTime.UtcNow.Ticks >= expiresTicks;
    }

    [Serializable]
    public sealed class RouteEntry {
        [SerializeField] private IpSubnet destination;
        [SerializeField] private IpAddress nextHop;
        [SerializeField] private string interfaceId;
        [SerializeField] private int metric;
        [SerializeField] private RouteSource source;
        [SerializeField] private bool active = true;

        public RouteEntry(IpSubnet destination, IpAddress nextHop, string interfaceId, int metric, RouteSource source) {
            if (string.IsNullOrWhiteSpace(interfaceId)) {
                throw new ArgumentException("Interface ID cannot be null or empty.", nameof(interfaceId));
            }

            this.destination = destination;
            this.nextHop = nextHop;
            this.interfaceId = interfaceId;
            this.metric = metric;
            this.source = source;
        }

        public IpSubnet Destination => destination;
        public IpAddress NextHop => nextHop;
        public string InterfaceId => interfaceId;
        public int Metric => metric;
        public RouteSource Source => source;
        public bool Active => active;
        public bool IsDirect => nextHop.IsZero;
    }

    [Serializable]
    public sealed class FirewallRule {
        [Tooltip("Traffic direction this rule applies to.")]
        [SerializeField] private FirewallDirection direction;

        [Tooltip("What to do when a packet matches this rule.")]
        [SerializeField] private FirewallAction action;

        [Tooltip("Protocol to match. Unknown means any protocol.")]
        [SerializeField] private PacketProtocol protocol;

        [Tooltip("Source port to match. Zero means any source port.")]
        [SerializeField] private int sourcePort;

        [Tooltip("Destination port to match. Zero means any destination port.")]
        [SerializeField] private int destinationPort;

        [Tooltip("Optional interface ID to match. Blank means any interface.")]
        [SerializeField] private string interfaceId;

        [Tooltip("When enabled, source subnet is ignored and any source IP matches.")]
        [SerializeField] private bool matchAnySource = true;

        [Tooltip("When enabled, destination subnet is ignored and any destination IP matches.")]
        [SerializeField] private bool matchAnyDestination = true;

        [Tooltip("Source subnet to match when Match Any Source is disabled.")]
        [SerializeField] private IpSubnet sourceSubnet;

        [Tooltip("Destination subnet to match when Match Any Destination is disabled.")]
        [SerializeField] private IpSubnet destinationSubnet;

        [Tooltip("Whether this firewall rule is active.")]
        [SerializeField] private bool enabled = true;

        public FirewallRule(
            FirewallDirection direction,
            FirewallAction action,
            PacketProtocol protocol,
            int sourcePort = 0,
            int destinationPort = 0,
            string interfaceId = "",
            bool matchAnySource = true,
            bool matchAnyDestination = true,
            IpSubnet sourceSubnet = default,
            IpSubnet destinationSubnet = default
        ) {
            this.direction = direction;
            this.action = action;
            this.protocol = protocol;
            this.sourcePort = sourcePort;
            this.destinationPort = destinationPort;
            this.interfaceId = interfaceId ?? string.Empty;
            this.matchAnySource = matchAnySource;
            this.matchAnyDestination = matchAnyDestination;
            this.sourceSubnet = sourceSubnet;
            this.destinationSubnet = destinationSubnet;
        }

        public FirewallDirection Direction => direction;
        public FirewallAction Action => action;
        public PacketProtocol Protocol => protocol;
        public int SourcePort => sourcePort;
        public int DestinationPort => destinationPort;
        public string InterfaceId => interfaceId;
        public bool Enabled => enabled;
        public bool MatchAnySource => matchAnySource;
        public bool MatchAnyDestination => matchAnyDestination;
        public IpSubnet SourceSubnet => sourceSubnet;
        public IpSubnet DestinationSubnet => destinationSubnet;

        public bool Matches(Packet packet, FirewallDirection actualDirection, string actualInterfaceId) {
            if (!enabled || direction != actualDirection) {
                return false;
            }

            if (!string.IsNullOrEmpty(interfaceId) &&
                !string.Equals(interfaceId, actualInterfaceId, StringComparison.Ordinal)) {
                return false;
            }

            if (protocol != PacketProtocol.Unknown && packet.Protocol != protocol) {
                return false;
            }

            if (sourcePort > 0 && packet.SourcePort != sourcePort) {
                return false;
            }

            if (destinationPort > 0 && packet.DestinationPort != destinationPort) {
                return false;
            }

            if (!matchAnySource && !sourceSubnet.Contains(packet.SourceIp)) {
                return false;
            }

            if (!matchAnyDestination && !destinationSubnet.Contains(packet.DestinationIp)) {
                return false;
            }

            return true;
        }
    }

    [Serializable]
    public sealed class PortBindingState {
        [SerializeField] private string id = ComputerId.NewId("portbind");
        [SerializeField] private PacketProtocol protocol;
        [SerializeField] private int port;
        [SerializeField] private bool listening = true;
        [SerializeField] private bool loopbackOnly;
        [SerializeField] private string processProgramId;
        [SerializeField] private int processId;
        [SerializeField] private string processExecutableName;

        public PortBindingState(
            PacketProtocol protocol,
            int port,
            int processId,
            string processProgramId,
            string processExecutableName,
            bool listening = true,
            bool loopbackOnly = false
        ) {
            if (protocol != PacketProtocol.Tcp && protocol != PacketProtocol.Udp) {
                throw new ArgumentException(
                    "Port bindings only support TCP or UDP.",
                    nameof(protocol)
                );
            }

            if (port <= 0 || port > 65535) {
                throw new ArgumentOutOfRangeException(nameof(port), "Port must be between 1 and 65535.");
            }

            if (processId <= 0) {
                throw new ArgumentOutOfRangeException(nameof(processId), "Process ID must be greater than zero.");
            }

            this.protocol = protocol;
            this.port = port;
            this.processId = processId;
            this.processProgramId = processProgramId ?? string.Empty;
            this.processExecutableName = processExecutableName ?? string.Empty;
            this.listening = listening;
            this.loopbackOnly = loopbackOnly;
        }

        public string Id => id;
        public PacketProtocol Protocol => protocol;
        public int Port => port;
        public bool Listening => listening;
        public bool LoopbackOnly => loopbackOnly;
        public string ProcessProgramId => processProgramId;
        public int ProcessId => processId;
        public string ProcessExecutableName => processExecutableName;
    }

    [Serializable]
    public sealed class Packet {
        [SerializeField] private string id = ComputerId.NewId("pkt");
        [SerializeField] private IpAddress sourceIp;
        [SerializeField] private IpAddress destinationIp;
        [SerializeField] private PacketProtocol protocol;
        [SerializeField] private int sourcePort;
        [SerializeField] private int destinationPort;
        [SerializeField] private int ttl = 64;
        [SerializeField] private string requestType;
        [SerializeField] private string payload;
        [SerializeField] private List<string> hopNodeIds = new();

        public Packet(
            IpAddress sourceIp,
            IpAddress destinationIp,
            PacketProtocol protocol,
            int sourcePort,
            int destinationPort,
            string requestType,
            string payload
        ) {
            this.sourceIp = sourceIp;
            this.destinationIp = destinationIp;
            this.protocol = protocol;
            this.sourcePort = sourcePort;
            this.destinationPort = destinationPort;
            this.requestType = requestType ?? string.Empty;
            this.payload = payload ?? string.Empty;
        }

        public string Id => id;
        public IpAddress SourceIp => sourceIp;
        public IpAddress DestinationIp => destinationIp;
        public PacketProtocol Protocol => protocol;
        public int SourcePort => sourcePort;
        public int DestinationPort => destinationPort;
        public int Ttl => ttl;
        public string RequestType => requestType;
        public string Payload => payload;
        public IReadOnlyList<string> HopNodeIds => hopNodeIds;

        public void AddHop(string nodeId) {
            if (string.IsNullOrWhiteSpace(nodeId)) {
                throw new ArgumentException("Hop node ID cannot be null or empty.", nameof(nodeId));
            }

            hopNodeIds.Add(nodeId);
        }

        public void DecrementTtl() {
            ttl--;
            if (ttl < 0) {
                throw new InvalidOperationException("Packet TTL went below zero.");
            }
        }

        public void RewritePayload(string value) {
            payload = value ?? string.Empty;
        }

        public void RewriteRequestType(string value) {
            requestType = value ?? string.Empty;
        }
    }
}
