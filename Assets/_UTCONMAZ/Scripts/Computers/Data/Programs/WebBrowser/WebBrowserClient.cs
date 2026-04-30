using System;
using System.Collections.Generic;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class WebBrowserClient {
        private const string DefaultDnsHostName = "dns";
        private const int DefaultDnsPort = 53;

        public WebBrowserClient(ProgramRuntimeContext runtimeContext) {
            RuntimeContext = runtimeContext ?? throw new ArgumentNullException(nameof(runtimeContext));
            DnsClient = new DnsClient(runtimeContext, DefaultDnsHostName, DefaultDnsPort);
        }

        public ProgramRuntimeContext RuntimeContext { get; }
        public DnsClient DnsClient { get; }

        public WebBrowserNavigationResult Navigate(string addressText) {
            WebBrowserAddress address = WebBrowserAddress.Parse(addressText);
            return Navigate(address);
        }

        public WebBrowserNavigationResult Navigate(WebBrowserAddress address) {
            IpAddress resolvedIp;
            IReadOnlyList<string> dnsHops = Array.Empty<string>();

            if (!TryParseIpv4(address.HostName, out resolvedIp)) {
                DnsLookupResult dnsResult = ResolveHostName(address.HostName);
                if (!dnsResult.Success) {
                    return WebBrowserNavigationResult.Error(dnsResult.Status, dnsResult.Message, dnsResult.Hops);
                }

                resolvedIp = dnsResult.IpAddress;
                dnsHops = dnsResult.Hops;
            }

            ProgramResponse response = SendPacket(
                resolvedIp,
                address.Port,
                PacketProtocol.Tcp,
                "GET",
                address.Path
            );

            IReadOnlyList<string> combinedHops = CombineHops(dnsHops, response.Hops);

            if (!response.Success) {
                return WebBrowserNavigationResult.Error(response.Status, response.Payload, combinedHops);
            }

            WebResourceResponse resource;
            try {
                resource = WebResourceResponse.Deserialize(response.Payload);
            } catch (Exception exception) {
                throw new InvalidOperationException(
                    "WebBrowser failed to deserialize a web resource response from '" + address.HostName + "'.",
                    exception
                );
            }

            File file = TryResolveRemoteFile(resource);
            int byteCount = ResolveByteCount(resource, file);

            string sourceNodeId = string.Empty;
            if (RuntimeContext.SourceComputerDevice != null &&
                RuntimeContext.SourceComputerDevice.TryGetNetworkNode(out NetworkNodeState sourceNode)) {
                sourceNodeId = sourceNode.Id;
            }

            TransferEstimateResult estimate = NetworkTransferEstimator.EstimateDownload(
                RuntimeContext.ComputerWorld,
                sourceNodeId,
                resolvedIp,
                byteCount
            );

            double durationSeconds = estimate.Success ? estimate.Duration : 0.5d;
            double throughputBitsPerSecond = estimate.Success ? estimate.Throughput : 0d;
            IReadOnlyList<string> finalHops = estimate.Success ? CombineHops(dnsHops, estimate.Hops) : combinedHops;

            WebBrowserDocument document = new WebBrowserDocument(
                address,
                resolvedIp,
                resource.Title,
                resource.ContentType,
                resource.TextBody,
                resource.SourceNodeId,
                resource.SourceDeviceId,
                resource.SourceFilePath,
                file,
                byteCount,
                (float)Math.Max(0.05d, durationSeconds),
                (int)Math.Max(0d, throughputBitsPerSecond)
            );

            return WebBrowserNavigationResult.Ok(document, finalHops);
        }

        public WebBrowserNavigationResult NavigateHome(string hostName) {
            return Navigate(new WebBrowserAddress(hostName, 80, "/", false));
        }

        public WebBrowserNavigationResult NavigateSecure(string hostName, string path = "/") {
            return Navigate(new WebBrowserAddress(hostName, 443, path, true));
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

        private ProgramResponse SendPacket(
            IpAddress destinationIp,
            int destinationPort,
            PacketProtocol protocol,
            string requestType,
            string payload
        ) {
            NetworkNodeState sourceNode = RuntimeContext.SourceComputerDevice.GetNetworkNodeOrThrow();
            int sourcePort = ResolveEphemeralPort(RuntimeContext.SourceProcessId);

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
            if (sourceNode == null) {
                throw new ArgumentNullException(nameof(sourceNode));
            }

            if (destinationIp.IsLoopback) {
                return true;
            }

            return sourceNode.GetInterfaceByIp(destinationIp) != null;
        }

        private static IpAddress ResolveSourceIp(NetworkNodeState sourceNode, IpAddress destinationIp) {
            if (sourceNode == null) {
                throw new ArgumentNullException(nameof(sourceNode));
            }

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

        private File TryResolveRemoteFile(WebResourceResponse resource) {
            if (resource == null) {
                throw new ArgumentNullException(nameof(resource));
            }

            if (RuntimeContext.ComputerWorld == null) {
                throw new InvalidOperationException("WebBrowser runtime context is missing a computer world state.");
            }

            if (string.IsNullOrWhiteSpace(resource.SourceNodeId) ||
                string.IsNullOrWhiteSpace(resource.SourceDeviceId) ||
                string.IsNullOrWhiteSpace(resource.SourceFilePath)) {
                return null;
            }

            NetworkNodeState node = RuntimeContext.ComputerWorld.GetNodeById(resource.SourceNodeId);
            if (node == null) {
                return null;
            }

            ComputerDeviceState localDeviceState;
            try {
                localDeviceState = node.GetComputerDeviceOrThrow();
            } catch {
                return null;
            }

            StorageDeviceState device = null;
            for (int i = 0; i < localDeviceState.StorageDevices.Count; i++) {
                StorageDeviceState candidate = localDeviceState.StorageDevices[i];
                if (candidate != null &&
                    string.Equals(candidate.Id, resource.SourceDeviceId, StringComparison.OrdinalIgnoreCase)) {
                    device = candidate;
                    break;
                }
            }

            if (device == null) {
                return null;
            }

            FileEntryState fileEntry = device.GetFile(resource.SourceFilePath);
            if (fileEntry == null) {
                return null;
            }

            return fileEntry.File;
        }

        private int ResolveByteCount(WebResourceResponse resource, File file) {
            if (resource != null && resource.ByteCount > 0) {
                return resource.ByteCount;
            }

            if (file != null && file.size > 0) {
                return file.size;
            }

            if (resource != null && !string.IsNullOrEmpty(resource.TextBody)) {
                return Encoding.UTF8.GetByteCount(resource.TextBody);
            }

            return 0;
        }

        private static bool TryParseIpv4(string text, out IpAddress ipAddress) {
            ipAddress = default;

            if (string.IsNullOrWhiteSpace(text)) {
                return false;
            }

            string[] parts = text.Trim().Split('.');
            if (parts.Length != 4) {
                return false;
            }

            byte[] octets = new byte[4];

            for (int i = 0; i < 4; i++) {
                if (!byte.TryParse(parts[i], out octets[i])) {
                    return false;
                }
            }

            ipAddress = IpAddress.FromBytes(octets[0], octets[1], octets[2], octets[3]);
            return true;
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
