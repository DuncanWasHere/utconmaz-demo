using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Utconmaz.Computers {
    public sealed partial class ComputerWorldState {
        public static ComputerWorldState Generate(ComputerWorld world) {
            if (world == null) {
                throw new ArgumentNullException(nameof(world), "Cannot generate a computer world from a null asset.");
            }

            ComputerDevice rootDevice = world.rootDevice;
            if (rootDevice == null) {
                throw new ArgumentNullException(nameof(rootDevice),
                    "Cannot generate a computer world from a null root device.");
            }

            ComputerWorldState computerWorld = new ComputerWorldState();

            Dictionary<ComputerDevice, ComputerDeviceState> generatedComputerDevices = new();
            Dictionary<ComputerDevice, NetworkNodeState> generatedNodes = new();
            Dictionary<string, GeneratedLink> generatedLinks = new(StringComparer.Ordinal);
            HashSet<ComputerDevice> queuedDevices = new();
            Queue<ComputerDevice> queue = new();

            queue.Enqueue(rootDevice);
            queuedDevices.Add(rootDevice);

            while (queue.Count > 0) {
                ComputerDevice device = queue.Dequeue();
                queuedDevices.Remove(device);

                ComputerDeviceState localDeviceState = GetOrCreateComputerDeviceState(
                    computerWorld,
                    generatedComputerDevices,
                    device
                );

                NetworkNodeState node = GetOrCreateNetworkNode(
                    computerWorld,
                    generatedNodes,
                    device,
                    localDeviceState
                );

                for (int connectionIndex = 0; connectionIndex < device.connections.Count; connectionIndex++) {
                    ComputerDeviceConnection connection = device.connections[connectionIndex];
                    if (connection == null || connection.device == null) {
                        continue;
                    }

                    ComputerDevice remoteDevice = connection.device;

                    ComputerDeviceState remoteLocalDeviceState = GetOrCreateComputerDeviceState(
                        computerWorld,
                        generatedComputerDevices,
                        remoteDevice
                    );

                    NetworkNodeState remoteNode = GetOrCreateNetworkNode(
                        computerWorld,
                        generatedNodes,
                        remoteDevice,
                        remoteLocalDeviceState
                    );

                    if (!queuedDevices.Contains(remoteDevice) && ShouldTraverseDevice(remoteDevice, generatedLinks)) {
                        queue.Enqueue(remoteDevice);
                        queuedDevices.Add(remoteDevice);
                    }

                    string segmentId = ComputerRuntimeIds.SegmentId(
                        device,
                        remoteDevice,
                        connection.pointToPoint,
                        connection.segmentLabel
                    );

                    if (!generatedLinks.TryGetValue(segmentId, out GeneratedLink generatedLink)) {
                        NetworkSegmentState segment = new NetworkSegmentState(
                            segmentId,
                            BuildSegmentName(device, remoteDevice, connection.pointToPoint, connection.segmentLabel)
                        );

                        generatedLink = new GeneratedLink(device, remoteDevice, segment, connection.pointToPoint);
                        generatedLinks.Add(segmentId, generatedLink);
                        computerWorld.AddSegment(segment);
                    }

                    EnsureInterfaceOnSegment(node, device, remoteNode, generatedLink.Segment);
                    EnsureInterfaceOnSegment(remoteNode, remoteDevice, node, generatedLink.Segment);
                }
            }

            AssignIpAddressesAndConnectedRoutes(computerWorld, generatedLinks.Values);
            SynthesizeForwardingTables(computerWorld);
            RegisterDnsRecords(computerWorld, generatedNodes);
            EnsureLocalhostLoopback(computerWorld);

            return computerWorld;
        }

        private static bool ShouldTraverseDevice(
            ComputerDevice device,
            Dictionary<string, GeneratedLink> generatedLinks
        ) {
            for (int connectionIndex = 0; connectionIndex < device.connections.Count; connectionIndex++) {
                ComputerDeviceConnection connection = device.connections[connectionIndex];
                if (connection == null || connection.device == null) {
                    continue;
                }

                string segmentId = ComputerRuntimeIds.SegmentId(
                    device,
                    connection.device,
                    connection.pointToPoint,
                    connection.segmentLabel
                );

                if (!generatedLinks.ContainsKey(segmentId)) {
                    return true;
                }
            }

            return false;
        }

        private static ComputerDeviceState GetOrCreateComputerDeviceState(
            ComputerWorldState computerWorld,
            Dictionary<ComputerDevice, ComputerDeviceState> generatedComputerDevices,
            ComputerDevice device
        ) {
            if (device == null) {
                throw new ArgumentNullException(nameof(device),
                    "Cannot get or create a computer device state from a null device.");
            }

            if (generatedComputerDevices.TryGetValue(device, out ComputerDeviceState existingDeviceState)) {
                return existingDeviceState;
            }

            ComputerDeviceState createdDeviceState = BuildComputerDeviceState(device);
            generatedComputerDevices.Add(device, createdDeviceState);
            computerWorld.AddComputerDevice(createdDeviceState);
            return createdDeviceState;
        }

        private static NetworkNodeState GetOrCreateNetworkNode(
            ComputerWorldState computerWorld,
            Dictionary<ComputerDevice, NetworkNodeState> generatedNodes,
            ComputerDevice device,
            ComputerDeviceState localDeviceState
        ) {
            if (device == null) {
                throw new ArgumentNullException(nameof(device),
                    "Cannot get or create a network node from a null device.");
            }

            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState),
                    "Cannot get or create a network node without a local computer device state.");
            }

            if (generatedNodes.TryGetValue(device, out NetworkNodeState existingNode)) {
                return existingNode;
            }

            NetworkNodeState createdNode = BuildNetworkNode(device, localDeviceState);
            generatedNodes.Add(device, createdNode);
            computerWorld.AddNode(createdNode);
            return createdNode;
        }

        private static ComputerDeviceState BuildComputerDeviceState(ComputerDevice device) {
            if (device == null) {
                throw new ArgumentNullException(nameof(device),
                    "Cannot build a computer device state from a null device.");
            }

            ComputerDeviceState localDeviceState = new ComputerDeviceState(
                device.name,
                device,
                device.hostName,
                device.onlineByDefault,
                device.forwardingEnabled
            );

            EnsureBuiltInRootAccount(localDeviceState);
            AddStorageDevicesFromAsset(device, localDeviceState);
            AddStartupProgramsFromAsset(device, localDeviceState);
            EnsureLocalFilesystemDefaults(localDeviceState);
            EnsureDefaultSshState(device, localDeviceState);

            return localDeviceState;
        }

        private static NetworkNodeState BuildNetworkNode(
            ComputerDevice device,
            ComputerDeviceState localDeviceState
        ) {
            if (device == null) {
                throw new ArgumentNullException(nameof(device), "Cannot build a network node from a null device.");
            }

            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState),
                    "Cannot build a network node without a local computer device state.");
            }

            NetworkNodeState node = new NetworkNodeState(
                ComputerRuntimeIds.NodeId(device),
                localDeviceState,
                device.hostName,
                device.forwardingEnabled
            );

            node.SetOnline(localDeviceState.PoweredOn);
            node.SetTransferProfile(device.transitRate, device.transitLatency);
            return node;
        }

        private static UserAccountState EnsureBuiltInRootAccount(ComputerDeviceState localDeviceState) {
            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState),
                    "Cannot ensure a root account on a null computer device state.");
            }

            return localDeviceState.Security.EnsureBuiltInRootAccount(localDeviceState.Id);
        }

        private static void AddStorageDevicesFromAsset(
            ComputerDevice sourceDevice,
            ComputerDeviceState localDeviceState
        ) {
            if (sourceDevice == null) {
                throw new ArgumentNullException(nameof(sourceDevice));
            }

            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState));
            }

            for (int deviceIndex = 0; deviceIndex < sourceDevice.storageMedia.Count; deviceIndex++) {
                StorageDevice storageAsset = sourceDevice.storageMedia[deviceIndex];
                if (storageAsset == null) {
                    continue;
                }

                StorageDeviceState storageState = StorageDeviceState.CreateFromAsset(
                    storageAsset,
                    localDeviceState.Id,
                    ownerAsset => ResolveOrCreateAccountId(localDeviceState, ownerAsset)
                );

                localDeviceState.AddStorageDevice(storageState);
            }
        }

        private static void AddStartupProgramsFromAsset(
            ComputerDevice sourceDevice,
            ComputerDeviceState localDeviceState
        ) {
            if (sourceDevice == null) {
                throw new ArgumentNullException(nameof(sourceDevice));
            }

            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState));
            }

            if (sourceDevice.startupPrograms == null) {
                return;
            }

            for (int programIndex = 0; programIndex < sourceDevice.startupPrograms.Count; programIndex++) {
                StartupProgramDefinition startupProgram = sourceDevice.startupPrograms[programIndex];
                if (startupProgram == null || string.IsNullOrWhiteSpace(startupProgram.programId)) {
                    continue;
                }

                localDeviceState.AddStartupProgram(startupProgram.Clone());
            }
        }

        private static string ResolveOrCreateAccountId(
            ComputerDeviceState localDeviceState,
            UserAccount ownerAsset
        ) {
            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState));
            }

            if (ownerAsset == null || string.IsNullOrWhiteSpace(ownerAsset.username)) {
                return string.Empty;
            }

            string normalizedUserName = UserAccountState.NormalizePrincipal(ownerAsset.username);

            if (!localDeviceState.Security.TryGetAccount(normalizedUserName, out UserAccountState account)) {
                account = new UserAccountState(
                    localDeviceState.Id,
                    ownerAsset,
                    false,
                    ownerAsset.root,
                    ownerAsset.allowRemoteLogin,
                    ownerAsset.groups
                );

                localDeviceState.Security.AddAccount(account);
            }

            return account.Id;
        }

        private static void EnsureLocalFilesystemDefaults(ComputerDeviceState localDeviceState) {
            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState));
            }

            if (!localDeviceState.Security.TryGetAccount("root", out UserAccountState rootAccount)) {
                throw new InvalidOperationException(
                    "Computer device state '" + localDeviceState.Id + "' is missing its built-in root account."
                );
            }

            for (int deviceIndex = 0; deviceIndex < localDeviceState.StorageDevices.Count; deviceIndex++) {
                StorageDeviceState storage = localDeviceState.StorageDevices[deviceIndex];
                if (storage == null) {
                    continue;
                }

                storage.EnsureDefaultFilesystemLayout(rootAccount.Id);

                for (int accountIndex = 0; accountIndex < localDeviceState.Security.Accounts.Count; accountIndex++) {
                    UserAccountState account = localDeviceState.Security.Accounts[accountIndex];
                    if (account == null || string.IsNullOrWhiteSpace(account.UserName) || account.IsRoot) {
                        continue;
                    }

                    storage.EnsureDefaultHomeLayout(account.Id, account.UserName);
                }
            }
        }

        private static void EnsureDefaultSshState(
            ComputerDevice sourceDevice,
            ComputerDeviceState localDeviceState
        ) {
            if (sourceDevice == null) {
                throw new ArgumentNullException(nameof(sourceDevice));
            }

            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState));
            }

            for (int deviceIndex = 0; deviceIndex < localDeviceState.StorageDevices.Count; deviceIndex++) {
                StorageDeviceState storage = localDeviceState.StorageDevices[deviceIndex];
                if (storage == null) {
                    continue;
                }

                EnsureUserSshDefaults(localDeviceState, storage);
                InstallAuthorizedSshUsers(sourceDevice, localDeviceState, storage);
            }
        }

        private static void EnsureUserSshDefaults(
            ComputerDeviceState localDeviceState,
            StorageDeviceState storage
        ) {
            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState));
            }

            if (storage == null) {
                throw new ArgumentNullException(nameof(storage));
            }

            for (int accountIndex = 0; accountIndex < localDeviceState.Security.Accounts.Count; accountIndex++) {
                UserAccountState account = localDeviceState.Security.Accounts[accountIndex];
                if (account == null) {
                    continue;
                }

                if (!storage.HasValidAccountId(account.Id)) {
                    continue;
                }

                SshKey.EnsureUserSshDirectory(storage, account);

                bool generateDefaultKeys = account.Account != null && account.Account.generateSshKeyPairByDefault;
                if (!generateDefaultKeys) {
                    continue;
                }

                SshKey.EnsureDefaultKeyPair(storage, account);
            }
        }

        private static void InstallAuthorizedSshUsers(
            ComputerDevice sourceDevice,
            ComputerDeviceState localDeviceState,
            StorageDeviceState storage
        ) {
            if (sourceDevice == null) {
                throw new ArgumentNullException(nameof(sourceDevice));
            }

            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState));
            }

            if (storage == null) {
                throw new ArgumentNullException(nameof(storage));
            }

            if (sourceDevice.authorizedSshUsers == null) {
                return;
            }

            for (int trustIndex = 0; trustIndex < sourceDevice.authorizedSshUsers.Count; trustIndex++) {
                AuthorizedSshUser trust = sourceDevice.authorizedSshUsers[trustIndex];
                if (trust == null) {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(trust.localUserName)) {
                    continue;
                }

                if (trust.trustedUser == null) {
                    continue;
                }

                UserAccountState localUser = FindLocalStorageUser(localDeviceState, storage, trust.localUserName);
                if (localUser == null) {
                    throw new InvalidOperationException(
                        "SSH trust install failed on device '" +
                        sourceDevice.name +
                        "'. Local user '" +
                        trust.localUserName +
                        "' does not exist on this storage device."
                    );
                }

                bool installed = SshKey.TryAuthorizeTrustedUser(
                    storage,
                    localUser,
                    trust.trustedUser
                );

                if (!installed && !trust.optional) {
                    throw new InvalidOperationException(
                        "SSH trust install failed on device '" +
                        sourceDevice.name +
                        "'. Trusted user '" +
                        trust.trustedUser.username +
                        "' does not have a generated SSH public key."
                    );
                }
            }
        }

        private static UserAccountState FindLocalStorageUser(
            ComputerDeviceState localDeviceState,
            StorageDeviceState storage,
            string userName
        ) {
            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState));
            }

            if (storage == null) {
                throw new ArgumentNullException(nameof(storage));
            }

            if (string.IsNullOrWhiteSpace(userName)) {
                return null;
            }

            string normalizedUserName = UserAccountState.NormalizePrincipal(userName);

            if (!localDeviceState.Security.TryGetAccount(normalizedUserName, out UserAccountState account)) {
                return null;
            }

            if (string.IsNullOrWhiteSpace(account.Id)) {
                return null;
            }

            if (!storage.HasValidAccountId(account.Id)) {
                return null;
            }

            return account;
        }

        private static void EnsureInterfaceOnSegment(
            NetworkNodeState localNode,
            ComputerDevice localDevice,
            NetworkNodeState remoteNode,
            NetworkSegmentState segment
        ) {
            if (localNode == null) {
                throw new ArgumentNullException(nameof(localNode));
            }

            if (localDevice == null) {
                throw new ArgumentNullException(nameof(localDevice));
            }

            if (remoteNode == null) {
                throw new ArgumentNullException(nameof(remoteNode));
            }

            if (segment == null) {
                throw new ArgumentNullException(nameof(segment));
            }

            string interfaceName = BuildInterfaceName(remoteNode.Id);
            string interfaceId = ComputerRuntimeIds.InterfaceIdFromNodeId(localNode.Id, interfaceName);

            if (localNode.GetInterfaceById(interfaceId) != null) {
                return;
            }

            MacAddress macAddress = GenerateMacAddress(localDevice.GenerationSeed, interfaceName);

            NetworkInterfaceState networkInterface = new NetworkInterfaceState(
                interfaceId,
                interfaceName,
                macAddress,
                default,
                24,
                segment.Id
            );

            networkInterface.SetTransferProfile(
                localDevice.downstreamRate,
                localDevice.upstreamRate,
                localDevice.interfaceLatency
            );

            localNode.AddInterface(networkInterface);
            segment.AttachInterface(networkInterface.Id);
        }

        private static void AssignIpAddressesAndConnectedRoutes(
            ComputerWorldState computerWorld,
            IEnumerable<GeneratedLink> links
        ) {
            int privateSubnetCounter = 1;
            int publicSubnetCounter = 1;

            foreach (GeneratedLink link in links) {
                NetworkNodeState nodeA = computerWorld.GetNodeById(ComputerRuntimeIds.NodeId(link.DeviceA));
                NetworkNodeState nodeB = computerWorld.GetNodeById(ComputerRuntimeIds.NodeId(link.DeviceB));

                if (nodeA == null || nodeB == null) {
                    throw new InvalidOperationException(
                        "Failed to resolve generated nodes while assigning IP addresses."
                    );
                }

                NetworkInterfaceState interfaceA = FindInterfaceOnSegment(nodeA, link.Segment.Id);
                NetworkInterfaceState interfaceB = FindInterfaceOnSegment(nodeB, link.Segment.Id);

                if (interfaceA == null || interfaceB == null) {
                    throw new InvalidOperationException(
                        "Failed to resolve generated interfaces while assigning IP addresses."
                    );
                }

                bool isPublic = link.DeviceA.prefersPublicAddress || link.DeviceB.prefersPublicAddress;
                byte secondOctet = isPublic ? (byte)100 : (byte)0;
                byte thirdOctet = isPublic ? (byte)publicSubnetCounter++ : (byte)privateSubnetCounter++;

                IpAddress networkAddress = isPublic
                    ? IpAddress.FromBytes(203, secondOctet, thirdOctet, 0)
                    : IpAddress.FromBytes(10, secondOctet, thirdOctet, 0);

                IpAddress ipA = isPublic
                    ? IpAddress.FromBytes(203, secondOctet, thirdOctet, 1)
                    : IpAddress.FromBytes(10, secondOctet, thirdOctet, 1);

                IpAddress ipB = isPublic
                    ? IpAddress.FromBytes(203, secondOctet, thirdOctet, 2)
                    : IpAddress.FromBytes(10, secondOctet, thirdOctet, 2);

                interfaceA.SetIpConfig(ipA, 24);
                interfaceB.SetIpConfig(ipB, 24);

                IpSubnet subnet = new IpSubnet(networkAddress, 24);

                nodeA.AddRoute(new RouteEntry(subnet, default, interfaceA.Id, 0, RouteSource.Connected));
                nodeB.AddRoute(new RouteEntry(subnet, default, interfaceB.Id, 0, RouteSource.Connected));
            }
        }

        private static void SynthesizeForwardingTables(ComputerWorldState computerWorld) {
            List<NetworkNodeState> nodes = new(computerWorld.NetworkNodes.Count);
            for (int i = 0; i < computerWorld.NetworkNodes.Count; i++) {
                nodes.Add(computerWorld.NetworkNodes[i]);
            }

            for (int sourceIndex = 0; sourceIndex < nodes.Count; sourceIndex++) {
                NetworkNodeState source = nodes[sourceIndex];

                Dictionary<string, string> previousNodeIds = BuildPreviousHopMap(computerWorld, source);
                Dictionary<string, int> distanceByNodeId = BuildDistanceMap(computerWorld, source);

                for (int destinationIndex = 0; destinationIndex < nodes.Count; destinationIndex++) {
                    NetworkNodeState destination = nodes[destinationIndex];
                    if (destination.Id == source.Id) {
                        continue;
                    }

                    if (!distanceByNodeId.TryGetValue(destination.Id, out int hopDistance)) {
                        continue;
                    }

                    if (hopDistance <= 1) {
                        continue;
                    }

                    string nextNodeId = FindFirstHopNodeId(source.Id, destination.Id, previousNodeIds);
                    if (string.IsNullOrWhiteSpace(nextNodeId)) {
                        continue;
                    }

                    NetworkNodeState nextHopNode = computerWorld.GetNodeById(nextNodeId);
                    if (nextHopNode == null) {
                        throw new InvalidOperationException("Could not resolve synthesized next hop node '" +
                                                            nextNodeId + "'.");
                    }

                    for (int routeIndex = 0; routeIndex < destination.Routes.Count; routeIndex++) {
                        RouteEntry destinationRoute = destination.Routes[routeIndex];
                        if (destinationRoute.Source != RouteSource.Connected) {
                            continue;
                        }

                        if (source.ResolveRoute(destinationRoute.Destination.Network) != null) {
                            continue;
                        }

                        NetworkInterfaceState egressInterface = FindInterfaceTowardNeighbor(computerWorld, source, nextHopNode);
                        if (egressInterface == null) {
                            throw new InvalidOperationException(
                                "Could not resolve egress interface between '" +
                                source.HostName +
                                "' and '" +
                                nextHopNode.HostName +
                                "'."
                            );
                        }

                        NetworkInterfaceState nextHopInterface = nextHopNode.GetInterfaceBySegment(egressInterface.SegmentId);
                        if (nextHopInterface == null) {
                            throw new InvalidOperationException(
                                "Could not resolve next hop interface on segment '" +
                                egressInterface.SegmentId +
                                "' between '" +
                                source.HostName +
                                "' and '" +
                                nextHopNode.HostName +
                                "'."
                            );
                        }

                        source.AddRoute(new RouteEntry(
                            destinationRoute.Destination,
                            nextHopInterface.IpAddress,
                            egressInterface.Id,
                            hopDistance,
                            RouteSource.Dynamic
                        ));
                    }
                }

                if (!source.ForwardingEnabled) {
                    RouteEntry defaultRoute =
                        FindBestDefaultGatewayRoute(computerWorld, source, distanceByNodeId, previousNodeIds);
                    if (defaultRoute != null && source.ResolveRoute(IpAddress.FromBytes(1, 1, 1, 1)) == null) {
                        source.AddRoute(defaultRoute);
                    }
                }
            }
        }

        private static void RegisterDnsRecords(
            ComputerWorldState computerWorld,
            Dictionary<ComputerDevice, NetworkNodeState> generatedNodes
        ) {
            foreach (KeyValuePair<ComputerDevice, NetworkNodeState> pair in generatedNodes) {
                ComputerDevice device = pair.Key;
                NetworkNodeState node = pair.Value;

                if (device == null || node == null) {
                    continue;
                }

                IpAddress publishIp = GetPrimaryPublishedIp(computerWorld, node);
                if (publishIp.IsZero) {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(device.hostName)) {
                    computerWorld.SetDnsRecord(device.hostName, publishIp);
                }

                for (int i = 0; i < device.dnsHostNames.Count; i++) {
                    string dnsHostName = device.dnsHostNames[i];
                    if (string.IsNullOrWhiteSpace(dnsHostName)) {
                        continue;
                    }

                    computerWorld.SetDnsRecord(dnsHostName, publishIp);
                }
            }
        }

        private static IpAddress GetPrimaryPublishedIp(ComputerWorldState computerWorld, NetworkNodeState node) {
            NetworkInterfaceState bestPublic = null;
            NetworkInterfaceState bestTransit = null;
            NetworkInterfaceState bestFallback = null;

            for (int i = 0; i < node.Interfaces.Count; i++) {
                NetworkInterfaceState networkInterface = node.Interfaces[i];
                if (networkInterface == null) {
                    continue;
                }

                if (networkInterface.IpAddress.IsZero || networkInterface.IpAddress.IsLoopback) {
                    continue;
                }

                if (!networkInterface.IsUp) {
                    continue;
                }

                if (bestFallback == null) {
                    bestFallback = networkInterface;
                }

                if (!networkInterface.IpAddress.IsPrivate) {
                    if (bestPublic == null) {
                        bestPublic = networkInterface;
                    }

                    continue;
                }

                NetworkSegmentState segment = computerWorld.GetSegmentById(networkInterface.SegmentId);
                if (segment == null) {
                    continue;
                }

                if (segment.AttachedInterfaceIds.Count == 2 && bestTransit == null) {
                    bestTransit = networkInterface;
                }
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

        private static RouteEntry FindBestDefaultGatewayRoute(
            ComputerWorldState computerWorld,
            NetworkNodeState source,
            Dictionary<string, int> distanceByNodeId,
            Dictionary<string, string> previousNodeIds
        ) {
            NetworkNodeState bestGateway = null;
            int bestDistance = int.MaxValue;

            for (int i = 0; i < computerWorld.NetworkNodes.Count; i++) {
                NetworkNodeState candidate = computerWorld.NetworkNodes[i];
                if (!candidate.ForwardingEnabled) {
                    continue;
                }

                if (candidate.Id == source.Id) {
                    continue;
                }

                if (!distanceByNodeId.TryGetValue(candidate.Id, out int distance)) {
                    continue;
                }

                if (distance < bestDistance) {
                    bestDistance = distance;
                    bestGateway = candidate;
                }
            }

            if (bestGateway == null) {
                return null;
            }

            string nextNodeId = FindFirstHopNodeId(source.Id, bestGateway.Id, previousNodeIds);
            if (string.IsNullOrWhiteSpace(nextNodeId)) {
                return null;
            }

            NetworkNodeState nextHopNode = computerWorld.GetNodeById(nextNodeId);
            if (nextHopNode == null) {
                return null;
            }

            NetworkInterfaceState egressInterface = FindInterfaceTowardNeighbor(computerWorld, source, nextHopNode);
            if (egressInterface == null) {
                return null;
            }

            NetworkInterfaceState nextHopInterface = nextHopNode.GetInterfaceBySegment(egressInterface.SegmentId);
            if (nextHopInterface == null) {
                return null;
            }

            return new RouteEntry(
                new IpSubnet(IpAddress.FromBytes(0, 0, 0, 0), 0),
                nextHopInterface.IpAddress,
                egressInterface.Id,
                bestDistance,
                RouteSource.Default
            );
        }

        private static Dictionary<string, string> BuildPreviousHopMap(
            ComputerWorldState computerWorld,
            NetworkNodeState source
        ) {
            Dictionary<string, string> previousByNodeId = new(StringComparer.Ordinal);
            Queue<NetworkNodeState> queue = new();
            HashSet<string> visited = new(StringComparer.Ordinal);

            queue.Enqueue(source);
            visited.Add(source.Id);

            while (queue.Count > 0) {
                NetworkNodeState current = queue.Dequeue();

                List<NetworkNodeState> neighbors = GetNeighbors(computerWorld, current);
                for (int i = 0; i < neighbors.Count; i++) {
                    NetworkNodeState neighbor = neighbors[i];
                    if (!visited.Add(neighbor.Id)) {
                        continue;
                    }

                    previousByNodeId[neighbor.Id] = current.Id;
                    queue.Enqueue(neighbor);
                }
            }

            return previousByNodeId;
        }

        private static Dictionary<string, int> BuildDistanceMap(
            ComputerWorldState computerWorld,
            NetworkNodeState source
        ) {
            Dictionary<string, int> distanceByNodeId = new(StringComparer.Ordinal);
            Queue<NetworkNodeState> queue = new();

            queue.Enqueue(source);
            distanceByNodeId[source.Id] = 0;

            while (queue.Count > 0) {
                NetworkNodeState current = queue.Dequeue();
                int currentDistance = distanceByNodeId[current.Id];

                List<NetworkNodeState> neighbors = GetNeighbors(computerWorld, current);
                for (int i = 0; i < neighbors.Count; i++) {
                    NetworkNodeState neighbor = neighbors[i];
                    if (distanceByNodeId.ContainsKey(neighbor.Id)) {
                        continue;
                    }

                    distanceByNodeId[neighbor.Id] = currentDistance + 1;
                    queue.Enqueue(neighbor);
                }
            }

            return distanceByNodeId;
        }

        private static string FindFirstHopNodeId(
            string sourceNodeId,
            string destinationNodeId,
            Dictionary<string, string> previousNodeIds
        ) {
            string current = destinationNodeId;
            string previous = null;

            while (previousNodeIds.TryGetValue(current, out string nextPrevious)) {
                previous = current;
                current = nextPrevious;

                if (current == sourceNodeId) {
                    return previous;
                }
            }

            return null;
        }

        private static List<NetworkNodeState> GetNeighbors(
            ComputerWorldState computerWorld,
            NetworkNodeState node
        ) {
            List<NetworkNodeState> neighbors = new();

            for (int interfaceIndex = 0; interfaceIndex < node.Interfaces.Count; interfaceIndex++) {
                NetworkInterfaceState networkInterface = node.Interfaces[interfaceIndex];
                NetworkSegmentState segment = computerWorld.GetSegmentById(networkInterface.SegmentId);
                if (segment == null) {
                    continue;
                }

                for (int attachedIndex = 0; attachedIndex < segment.AttachedInterfaceIds.Count; attachedIndex++) {
                    string interfaceId = segment.AttachedInterfaceIds[attachedIndex];
                    if (interfaceId == networkInterface.Id) {
                        continue;
                    }

                    for (int nodeIndex = 0; nodeIndex < computerWorld.NetworkNodes.Count; nodeIndex++) {
                        NetworkNodeState candidate = computerWorld.NetworkNodes[nodeIndex];
                        if (candidate.GetInterfaceById(interfaceId) == null) {
                            continue;
                        }

                        if (candidate.Id == node.Id) {
                            continue;
                        }

                        bool alreadyPresent = false;
                        for (int existingIndex = 0; existingIndex < neighbors.Count; existingIndex++) {
                            if (neighbors[existingIndex].Id == candidate.Id) {
                                alreadyPresent = true;
                                break;
                            }
                        }

                        if (!alreadyPresent) {
                            neighbors.Add(candidate);
                        }
                    }
                }
            }

            return neighbors;
        }

        private static NetworkInterfaceState FindInterfaceTowardNeighbor(
            ComputerWorldState computerWorld,
            NetworkNodeState source,
            NetworkNodeState neighbor
        ) {
            for (int sourceInterfaceIndex = 0; sourceInterfaceIndex < source.Interfaces.Count; sourceInterfaceIndex++) {
                NetworkInterfaceState sourceInterface = source.Interfaces[sourceInterfaceIndex];
                NetworkSegmentState segment = computerWorld.GetSegmentById(sourceInterface.SegmentId);
                if (segment == null) {
                    continue;
                }

                for (int attachedIndex = 0; attachedIndex < segment.AttachedInterfaceIds.Count; attachedIndex++) {
                    string interfaceId = segment.AttachedInterfaceIds[attachedIndex];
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

        private static NetworkInterfaceState FindInterfaceOnSegment(NetworkNodeState node, string segmentId) {
            for (int i = 0; i < node.Interfaces.Count; i++) {
                if (string.Equals(node.Interfaces[i].SegmentId, segmentId, StringComparison.Ordinal)) {
                    return node.Interfaces[i];
                }
            }

            return null;
        }

        private static string BuildInterfaceName(string remoteNodeId) {
            if (string.IsNullOrWhiteSpace(remoteNodeId)) {
                throw new ArgumentException("Remote node ID cannot be null or empty.", nameof(remoteNodeId));
            }

            return "if_" + ComputerRuntimeIds.Sanitize(remoteNodeId);
        }

        private static string BuildSegmentName(
            ComputerDevice deviceA,
            ComputerDevice deviceB,
            bool pointToPoint,
            string segmentLabel
        ) {
            if (!pointToPoint) {
                if (string.IsNullOrWhiteSpace(segmentLabel)) {
                    throw new ArgumentException("Non point-to-point segments require an authored segment label.",
                        nameof(segmentLabel));
                }

                return segmentLabel.Trim();
            }

            if (deviceA == null) {
                throw new ArgumentNullException(nameof(deviceA),
                    "Cannot build a point-to-point segment name with a null endpoint.");
            }

            if (deviceB == null) {
                throw new ArgumentNullException(nameof(deviceB),
                    "Cannot build a point-to-point segment name with a null endpoint.");
            }

            string left = GetDeviceDisplayName(deviceA);
            string right = GetDeviceDisplayName(deviceB);

            if (string.CompareOrdinal(left, right) > 0) {
                string temp = left;
                left = right;
                right = temp;
            }

            if (string.IsNullOrWhiteSpace(segmentLabel)) {
                return left + " <-> " + right;
            }

            return left + " <-> " + right + " (" + segmentLabel.Trim() + ")";
        }

        private static string GetDeviceDisplayName(ComputerDevice device) {
            if (!string.IsNullOrWhiteSpace(device.hostName)) {
                return device.hostName.Trim();
            }

            return device.name;
        }

        private static MacAddress GenerateMacAddress(string seed, string interfaceName) {
            using SHA256 sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes((seed ?? string.Empty) + "|" + interfaceName));

            ulong value =
                ((ulong)bytes[0] << 40) |
                ((ulong)bytes[1] << 32) |
                ((ulong)bytes[2] << 24) |
                ((ulong)bytes[3] << 16) |
                ((ulong)bytes[4] << 8) |
                bytes[5];

            value &= 0xFCFFFFFFFFFFUL;
            value |= 0x020000000000UL;

            return new MacAddress(value);
        }

        private static void EnsureLocalhostLoopback(ComputerWorldState computerWorld) {
            if (computerWorld == null) {
                throw new ArgumentNullException(nameof(computerWorld), "Computer world state cannot be null.");
            }

            for (int nodeIndex = 0; nodeIndex < computerWorld.NetworkNodes.Count; nodeIndex++) {
                NetworkNodeState node = computerWorld.NetworkNodes[nodeIndex];
                bool hasLoopback = false;

                for (int interfaceIndex = 0; interfaceIndex < node.Interfaces.Count; interfaceIndex++) {
                    NetworkInterfaceState networkInterface = node.Interfaces[interfaceIndex];
                    if (networkInterface.IpAddress == IpAddress.FromBytes(127, 0, 0, 1)) {
                        hasLoopback = true;
                        break;
                    }
                }

                if (hasLoopback) {
                    continue;
                }

                string interfaceName = "lo";
                string interfaceId = ComputerRuntimeIds.InterfaceIdFromNodeId(node.Id, interfaceName);

                if (node.GetInterfaceById(interfaceId) != null) {
                    continue;
                }

                NetworkInterfaceState loopback = new NetworkInterfaceState(
                    interfaceId,
                    interfaceName,
                    new MacAddress(0),
                    IpAddress.FromBytes(127, 0, 0, 1),
                    8,
                    "loopback"
                );

                loopback.SetDhcpEnabled(false);

                node.AddInterface(loopback);
                node.AddRoute(new RouteEntry(
                    new IpSubnet(IpAddress.FromBytes(127, 0, 0, 0), 8),
                    default,
                    loopback.Id,
                    0,
                    RouteSource.Connected
                ));
            }
        }

        private sealed class GeneratedLink {
            public GeneratedLink(
                ComputerDevice deviceA,
                ComputerDevice deviceB,
                NetworkSegmentState segment,
                bool pointToPoint
            ) {
                DeviceA = deviceA;
                DeviceB = deviceB;
                Segment = segment;
                PointToPoint = pointToPoint;
            }

            public ComputerDevice DeviceA { get; }
            public ComputerDevice DeviceB { get; }
            public NetworkSegmentState Segment { get; }
            public bool PointToPoint { get; }
        }
    }
}
