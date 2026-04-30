// using NUnit.Framework;
// using UnityEngine;
//
// namespace Utconmaz.Computers.Tests {
//     public sealed class ComputerWorldGenerationTests {
//         [Test]
//         public void TopologyGeneration_AssignsStableDeterministicIds() {
//             UserAccount rootUser = CreateRootUser();
//
//             ComputerDevice root = ScriptableObject.CreateInstance<ComputerDevice>();
//             root.name = "root_router";
//             root.hostName = "root.local";
//             SetGenerationSeed(root, "seed_root_router");
//
//             ComputerDevice workstation = ScriptableObject.CreateInstance<ComputerDevice>();
//             workstation.name = "workstation_a";
//             workstation.hostName = "workstation-a.local";
//             SetGenerationSeed(workstation, "seed_workstation_a");
//
//             ConnectBidirectional(root, workstation, true, "uplink");
//
//             try {
//                 ComputerWorldState computerWorldA = NetworkTopologyGenerator.Generate(root, rootUser);
//                 ComputerWorldState computerWorldB = NetworkTopologyGenerator.Generate(root, rootUser);
//
//                 NetworkNodeState rootNodeA = computerWorldA.GetNodeById("node_root_router");
//                 NetworkNodeState rootNodeB = computerWorldB.GetNodeById("node_root_router");
//                 NetworkNodeState workstationNodeA = computerWorldA.GetNodeById("node_workstation_a");
//                 NetworkNodeState workstationNodeB = computerWorldB.GetNodeById("node_workstation_a");
//
//                 Assert.NotNull(rootNodeA);
//                 Assert.NotNull(rootNodeB);
//                 Assert.NotNull(workstationNodeA);
//                 Assert.NotNull(workstationNodeB);
//
//                 Assert.AreEqual(rootNodeA.Id, rootNodeB.Id);
//                 Assert.AreEqual(workstationNodeA.Id, workstationNodeB.Id);
//
//                 Assert.AreEqual(rootNodeA.Interfaces.Count, rootNodeB.Interfaces.Count);
//                 Assert.AreEqual(workstationNodeA.Interfaces.Count, workstationNodeB.Interfaces.Count);
//
//                 Assert.AreEqual(rootNodeA.Interfaces[0].Id, rootNodeB.Interfaces[0].Id);
//                 Assert.AreEqual(workstationNodeA.Interfaces[0].Id, workstationNodeB.Interfaces[0].Id);
//
//                 Assert.AreEqual(rootNodeA.Interfaces[0].MacAddress, rootNodeB.Interfaces[0].MacAddress);
//                 Assert.AreEqual(workstationNodeA.Interfaces[0].MacAddress, workstationNodeB.Interfaces[0].MacAddress);
//             } finally {
//                 Object.DestroyImmediate(root);
//                 Object.DestroyImmediate(workstation);
//                 Object.DestroyImmediate(rootUser);
//             }
//         }
//
//         [Test]
//         public void TopologyGeneration_SynthesizesMultiHopRoutesAcrossRouters() {
//             UserAccount rootUser = CreateRootUser();
//
//             ComputerDevice routerA = ScriptableObject.CreateInstance<ComputerDevice>();
//             routerA.name = "router_a";
//             routerA.hostName = "router-a.local";
//             routerA.forwardingEnabled = true;
//             SetGenerationSeed(routerA, "seed_router_a");
//
//             ComputerDevice routerB = ScriptableObject.CreateInstance<ComputerDevice>();
//             routerB.name = "router_b";
//             routerB.hostName = "router-b.local";
//             routerB.forwardingEnabled = true;
//             SetGenerationSeed(routerB, "seed_router_b");
//
//             ComputerDevice clientLeft = ScriptableObject.CreateInstance<ComputerDevice>();
//             clientLeft.name = "client_left";
//             clientLeft.hostName = "client-left.local";
//             SetGenerationSeed(clientLeft, "seed_client_left");
//
//             ComputerDevice clientRight = ScriptableObject.CreateInstance<ComputerDevice>();
//             clientRight.name = "client_right";
//             clientRight.hostName = "client-right.local";
//             SetGenerationSeed(clientRight, "seed_client_right");
//
//             ConnectBidirectional(routerA, routerB, true, "wan");
//             ConnectBidirectional(routerA, clientLeft, true, "lan_left");
//             ConnectBidirectional(routerB, clientRight, true, "lan_right");
//
//             try {
//                 ComputerWorldState computerWorld = NetworkTopologyGenerator.Generate(routerA, rootUser);
//
//                 NetworkNodeState leftNode = computerWorld.GetNodeById("node_client_left");
//                 NetworkNodeState rightNode = computerWorld.GetNodeById("node_client_right");
//                 NetworkNodeState routerANode = computerWorld.GetNodeById("node_router_a");
//                 NetworkNodeState routerBNode = computerWorld.GetNodeById("node_router_b");
//
//                 Assert.NotNull(leftNode);
//                 Assert.NotNull(rightNode);
//                 Assert.NotNull(routerANode);
//                 Assert.NotNull(routerBNode);
//
//                 IpAddress rightHostIp = GetFirstNonLoopbackIp(rightNode);
//                 RouteEntry leftToRightRoute = leftNode.ResolveRoute(rightHostIp);
//                 RouteEntry routerAToRightRoute = routerANode.ResolveRoute(rightHostIp);
//
//                 Assert.NotNull(leftToRightRoute);
//                 Assert.NotNull(routerAToRightRoute);
//
//                 Assert.AreEqual(RouteSource.Dynamic, leftToRightRoute.Source);
//                 Assert.IsFalse(leftToRightRoute.IsDirect);
//                 Assert.GreaterOrEqual(leftToRightRoute.Metric, 2);
//
//                 Assert.AreEqual(RouteSource.Dynamic, routerAToRightRoute.Source);
//                 Assert.IsFalse(routerAToRightRoute.IsDirect);
//                 Assert.GreaterOrEqual(routerAToRightRoute.Metric, 1);
//             } finally {
//                 Object.DestroyImmediate(routerA);
//                 Object.DestroyImmediate(routerB);
//                 Object.DestroyImmediate(clientLeft);
//                 Object.DestroyImmediate(clientRight);
//                 Object.DestroyImmediate(rootUser);
//             }
//         }
//
//         [Test]
//         public void TopologyGeneration_AssignsDefaultRouteToLeafNodes() {
//             UserAccount rootUser = CreateRootUser();
//
//             ComputerDevice gateway = ScriptableObject.CreateInstance<ComputerDevice>();
//             gateway.name = "gateway";
//             gateway.hostName = "gateway.local";
//             gateway.forwardingEnabled = true;
//             SetGenerationSeed(gateway, "seed_gateway");
//
//             ComputerDevice workstation = ScriptableObject.CreateInstance<ComputerDevice>();
//             workstation.name = "workstation";
//             workstation.hostName = "workstation.local";
//             SetGenerationSeed(workstation, "seed_workstation");
//
//             ConnectBidirectional(gateway, workstation, true, "edge");
//
//             try {
//                 ComputerWorldState computerWorld = NetworkTopologyGenerator.Generate(gateway, rootUser);
//
//                 NetworkNodeState workstationNode = computerWorld.GetNodeById("node_workstation");
//                 Assert.NotNull(workstationNode);
//
//                 RouteEntry defaultRoute = workstationNode.ResolveRoute(IpAddress.FromBytes(8, 8, 8, 8));
//
//                 Assert.NotNull(defaultRoute);
//                 Assert.AreEqual(RouteSource.Default, defaultRoute.Source);
//                 Assert.IsFalse(defaultRoute.IsDirect);
//             } finally {
//                 Object.DestroyImmediate(gateway);
//                 Object.DestroyImmediate(workstation);
//                 Object.DestroyImmediate(rootUser);
//             }
//         }
//
//         [Test]
//         public void TopologyGeneration_DoesNotAssignDefaultRouteToForwardingNodeWithoutUplink() {
//             UserAccount rootUser = CreateRootUser();
//
//             ComputerDevice router = ScriptableObject.CreateInstance<ComputerDevice>();
//             router.name = "isolated_router";
//             router.hostName = "isolated-router.local";
//             router.forwardingEnabled = true;
//             SetGenerationSeed(router, "seed_isolated_router");
//
//             ComputerDevice neighbor = ScriptableObject.CreateInstance<ComputerDevice>();
//             neighbor.name = "neighbor";
//             neighbor.hostName = "neighbor.local";
//             SetGenerationSeed(neighbor, "seed_neighbor");
//
//             ConnectBidirectional(router, neighbor, true, "internal");
//
//             try {
//                 ComputerWorldState computerWorld = NetworkTopologyGenerator.Generate(router, rootUser);
//
//                 NetworkNodeState routerNode = computerWorld.GetNodeById("node_isolated_router");
//                 Assert.NotNull(routerNode);
//
//                 RouteEntry resolved = routerNode.ResolveRoute(IpAddress.FromBytes(198, 51, 100, 25));
//                 Assert.IsNull(resolved);
//             } finally {
//                 Object.DestroyImmediate(router);
//                 Object.DestroyImmediate(neighbor);
//                 Object.DestroyImmediate(rootUser);
//             }
//         }
//
//         [Test]
//         public void TopologyGeneration_CreatesStableStorageDevices() {
//             UserAccount rootUser = CreateRootUser();
//
//             TextFile helloFile = ScriptableObject.CreateInstance<TextFile>();
//             helloFile.name = "hello";
//             helloFile.textContent = "hello";
//             helloFile.size = 5;
//
//             StorageDevice storage = ScriptableObject.CreateInstance<StorageDevice>();
//             storage.name = "system_disk";
//             storage.label = "SystemDisk";
//             storage.kind = StorageDeviceKind.HardDisk;
//             storage.removable = false;
//             storage.directories.Add(new DirectoryEntry {
//                 path = "/docs",
//                 owner = rootUser,
//                 entryPermissions = StorageEntryPermissions.DefaultDirectory(),
//                 encrypted = false,
//                 encryptionKey = null
//             });
//             storage.files.Add(new FileEntry {
//                 path = "/docs/hello.txt",
//                 file = helloFile,
//                 owner = rootUser,
//                 entryPermissions = StorageEntryPermissions.DefaultFile(),
//                 encrypted = false,
//                 encryptionKey = null
//             });
//
//             ComputerDevice host = ScriptableObject.CreateInstance<ComputerDevice>();
//             host.name = "storage_host";
//             host.hostName = "storage-host.local";
//             host.storageMedia.Add(storage);
//             SetGenerationSeed(host, "seed_storage_host");
//
//             try {
//                 ComputerWorldState computerWorld = NetworkTopologyGenerator.Generate(host, rootUser);
//
//                 NetworkNodeState node = computerWorld.GetNodeById("node_storage_host");
//                 Assert.NotNull(node);
//                 Assert.AreEqual(1, node.StorageDevices.Count);
//
//                 StorageDeviceState runtimeDevice = node.StorageDevices[0];
//                 Assert.NotNull(runtimeDevice);
//                 Assert.AreEqual("system_disk", runtimeDevice.Id);
//
//                 FileEntryState file = runtimeDevice.GetFile("/docs/hello.txt");
//                 Assert.NotNull(file);
//                 Assert.AreEqual("hello", (file.File as TextFile)?.textContent);
//             } finally {
//                 Object.DestroyImmediate(helloFile);
//                 Object.DestroyImmediate(storage);
//                 Object.DestroyImmediate(host);
//                 Object.DestroyImmediate(rootUser);
//             }
//         }
//
//         [Test]
//         public void WorldGeneration_AlwaysAddsLoopbackInterface() {
//             UserAccount rootUser = CreateRootUser();
//
//             ComputerDevice root = ScriptableObject.CreateInstance<ComputerDevice>();
//             root.name = "loopback_root";
//             root.hostName = "loopback-root.local";
//             SetGenerationSeed(root, "seed_loopback_root");
//
//             ComputerWorld world = ScriptableObject.CreateInstance<ComputerWorld>();
//             world.rootDevice = root;
//             world.rootUser = rootUser;
//
//             try {
//                 ComputerWorldState computerWorld = ComputerWorldGenerator.Generate(world);
//                 NetworkNodeState node = computerWorld.GetNodeById("node_loopback_root");
//
//                 Assert.NotNull(node);
//
//                 NetworkInterfaceState loopback = node.GetInterfaceById("iface_node_loopback_root_lo");
//                 Assert.NotNull(loopback);
//                 Assert.AreEqual(IpAddress.FromBytes(127, 0, 0, 1), loopback.IpAddress);
//
//                 RouteEntry loopbackRoute = node.ResolveRoute(IpAddress.FromBytes(127, 0, 0, 1));
//                 Assert.NotNull(loopbackRoute);
//                 Assert.AreEqual(RouteSource.Connected, loopbackRoute.Source);
//             } finally {
//                 Object.DestroyImmediate(world);
//                 Object.DestroyImmediate(root);
//                 Object.DestroyImmediate(rootUser);
//             }
//         }
//
//         [Test]
//         public void WorldGenerator_AutoRegistersDeviceHostnamesInDns() {
//             UserAccount rootUser = CreateRootUser();
//
//             ComputerDevice root = ScriptableObject.CreateInstance<ComputerDevice>();
//             root.name = "dns_root";
//             root.hostName = "dns-root.local";
//             SetGenerationSeed(root, "seed_dns_root");
//
//             ComputerDevice child = ScriptableObject.CreateInstance<ComputerDevice>();
//             child.name = "dns_child";
//             child.hostName = "dns-child.local";
//             SetGenerationSeed(child, "seed_dns_child");
//
//             ConnectBidirectional(root, child, true, "dns_link");
//
//             ComputerWorld world = ScriptableObject.CreateInstance<ComputerWorld>();
//             world.rootDevice = root;
//             world.rootUser = rootUser;
//
//             try {
//                 ComputerWorldState computerWorld = ComputerWorldGenerator.Generate(world);
//
//                 bool rootResolved = computerWorld.TryResolveHost("dns-root.local", out _);
//                 bool childResolved = computerWorld.TryResolveHost("dns-child.local", out _);
//
//                 Assert.IsTrue(rootResolved);
//                 Assert.IsTrue(childResolved);
//             } finally {
//                 Object.DestroyImmediate(world);
//                 Object.DestroyImmediate(root);
//                 Object.DestroyImmediate(child);
//                 Object.DestroyImmediate(rootUser);
//             }
//         }
//
//         [Test]
//         public void WorldGenerator_AllowsDevicesWithoutHostnames() {
//             UserAccount rootUser = CreateRootUser();
//
//             ComputerDevice root = ScriptableObject.CreateInstance<ComputerDevice>();
//             root.name = "unnamed_root";
//             root.hostName = string.Empty;
//             SetGenerationSeed(root, "seed_unnamed_root");
//
//             ComputerDevice child = ScriptableObject.CreateInstance<ComputerDevice>();
//             child.name = "unnamed_child";
//             child.hostName = null;
//             SetGenerationSeed(child, "seed_unnamed_child");
//
//             ConnectBidirectional(root, child, true, "unnamed_link");
//
//             try {
//                 ComputerWorldState computerWorld = NetworkTopologyGenerator.Generate(root, rootUser);
//
//                 NetworkNodeState rootNode = computerWorld.GetNodeById("node_unnamed_root");
//                 NetworkNodeState childNode = computerWorld.GetNodeById("node_unnamed_child");
//
//                 Assert.NotNull(rootNode);
//                 Assert.NotNull(childNode);
//
//                 Assert.IsTrue(string.IsNullOrEmpty(rootNode.HostName));
//                 Assert.IsTrue(string.IsNullOrEmpty(childNode.HostName));
//
//                 Assert.AreEqual(1, rootNode.Interfaces.Count);
//                 Assert.AreEqual(1, childNode.Interfaces.Count);
//                 Assert.IsFalse(rootNode.Interfaces[0].IpAddress.IsZero);
//                 Assert.IsFalse(childNode.Interfaces[0].IpAddress.IsZero);
//             } finally {
//                 Object.DestroyImmediate(root);
//                 Object.DestroyImmediate(child);
//                 Object.DestroyImmediate(rootUser);
//             }
//         }
//
//         private static UserAccount CreateRootUser() {
//             UserAccount rootUser = ScriptableObject.CreateInstance<UserAccount>();
//             rootUser.name = "root";
//             rootUser.username = "root";
//             rootUser.password = string.Empty;
//             rootUser.allowInteractiveLogin = false;
//             rootUser.root = true;
//             return rootUser;
//         }
//
//         private static void ConnectBidirectional(ComputerDevice a, ComputerDevice b, bool pointToPoint, string label) {
//             a.connections.Add(new NetworkDeviceConnection {
//                 device = b,
//                 pointToPoint = pointToPoint,
//                 segmentLabel = label
//             });
//
//             b.connections.Add(new NetworkDeviceConnection {
//                 device = a,
//                 pointToPoint = pointToPoint,
//                 segmentLabel = label
//             });
//         }
//
//         private static void SetGenerationSeed(ComputerDevice device, string seed) {
//             typeof(ComputerDevice)
//                 .GetField("generationSeed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
//                 ?.SetValue(device, seed);
//         }
//
//         private static IpAddress GetFirstNonLoopbackIp(NetworkNodeState node) {
//             for (int i = 0; i < node.Interfaces.Count; i++) {
//                 NetworkInterfaceState networkInterface = node.Interfaces[i];
//                 if (networkInterface.IpAddress.IsZero) {
//                     continue;
//                 }
//
//                 if (networkInterface.IpAddress == IpAddress.FromBytes(127, 0, 0, 1)) {
//                     continue;
//                 }
//
//                 return networkInterface.IpAddress;
//             }
//
//             throw new AssertionException("Node '" + node.Id + "' has no assigned non-loopback interface IP.");
//         }
//     }
// }

