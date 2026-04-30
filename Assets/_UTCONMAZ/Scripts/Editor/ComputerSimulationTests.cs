// using System;
// using NUnit.Framework;
// using UnityEngine;
//
// namespace Utconmaz.Computers.Tests {
//     public sealed class ComputersSimulationTests {
//         [Test]
//         public void BrowserClient_ReturnsRouteHopsAndSourcePath() {
//             TestNetworkFixture fixture = CreateBasicLanFixture();
//
//             try {
//                 WebBrowserClient webBrowser = new WebBrowserClient(
//                     fixture.Simulator,
//                     new ProgramRuntimeContext(fixture.ComputerWorld, fixture.Client.Id, fixture.ClientSecurityContext)
//                 );
//
//                 WebBrowserNavigationResult result = webBrowser.Navigate("http://intranet.local/");
//
//                 Assert.IsTrue(result.Success);
//                 Assert.NotNull(result.Document);
//                 Assert.AreEqual("Home", result.Document.Title);
//                 Assert.AreEqual("/www/index.html", result.Document.SourceFilePath);
//                 Assert.AreEqual(fixture.WebServer.StorageDevices[0].Id, result.Document.SourceDeviceId);
//                 Assert.AreEqual(2, result.Hops.Count);
//                 Assert.AreEqual(fixture.Client.Id, result.Hops[0]);
//                 Assert.AreEqual(fixture.WebServer.Id, result.Hops[1]);
//             } finally {
//                 fixture.Dispose();
//             }
//         }
//
//         [Test]
//         public void BrowserClient_Fails_When_HostHasNoHttpService() {
//             TestNetworkFixture fixture = CreateBasicLanFixture();
//
//             try {
//                 WebBrowserClient webBrowser = new WebBrowserClient(
//                     fixture.Simulator,
//                     new ProgramRuntimeContext(fixture.ComputerWorld, fixture.Client.Id, fixture.ClientSecurityContext)
//                 );
//
//                 WebBrowserNavigationResult result = webBrowser.Navigate("http://dns.local/");
//
//                 Assert.IsFalse(result.Success);
//                 Assert.AreEqual("port_closed", result.Status);
//                 StringAssert.Contains("No listening service on destination port.", result.Message);
//             } finally {
//                 fixture.Dispose();
//             }
//         }
//
//         [Test]
//         public void DnsClient_Fails_For_UnknownHost() {
//             TestNetworkFixture fixture = CreateBasicLanFixture();
//
//             try {
//                 DnsClient dnsClient = new DnsClient(
//                     fixture.Simulator,
//                     new ProgramRuntimeContext(fixture.ComputerWorld, fixture.Client.Id, fixture.ClientSecurityContext),
//                     "dns.local"
//                 );
//
//                 DnsLookupResult result = dnsClient.Resolve("doesnotexist.local");
//
//                 Assert.IsFalse(result.Success);
//                 Assert.AreEqual("not_found", result.Status);
//                 StringAssert.Contains("Host not found", result.Message);
//             } finally {
//                 fixture.Dispose();
//             }
//         }
//
//         [Test]
//         public void Ping_Fails_When_NoRouteExists() {
//             TestNetworkFixture fixture = CreateBasicLanFixture();
//
//             try {
//                 PingClient pingClient = new PingClient(
//                     fixture.Simulator,
//                     new ProgramRuntimeContext(fixture.ComputerWorld, fixture.Client.Id, fixture.ClientSecurityContext)
//                 );
//
//                 IpAddress unreachableIp = IpAddress.FromBytes(203, 0, 113, 77);
//                 PingResult result = pingClient.PingIp(unreachableIp);
//
//                 Assert.IsFalse(result.Success);
//                 Assert.AreEqual("no_route", result.Status);
//                 StringAssert.Contains("No route to host", result.Message);
//             } finally {
//                 fixture.Dispose();
//             }
//         }
//
//         [Test]
//         public void TransportRequest_Fails_When_ServiceTypeDoesNotMatch() {
//             TestNetworkFixture fixture = CreateBasicLanFixture();
//
//             try {
//                 ProgramRequest request = new ProgramRequest(
//                     fixture.ComputerWorld,
//                     fixture.Client.Id,
//                     fixture.ClientSecurityContext,
//                     fixture.WebInterface.IpAddress,
//                     80,
//                     PacketProtocol.Tcp,
//                     "dns",
//                     "GET",
//                     "/"
//                 );
//
//                 ProgramResponse response = fixture.Simulator.Send(request);
//
//                 Assert.IsFalse(response.Success);
//                 Assert.AreEqual("service_mismatch", response.Status);
//                 StringAssert.Contains("Destination service type does not match request.", response.Payload);
//             } finally {
//                 fixture.Dispose();
//             }
//         }
//
//         [Test]
//         public void Routing_Fails_When_LoopExists() {
//             UserAccount rootUser = CreateUser("root", "pw-root");
//             UserAccount aliceUser = CreateUser("alice", "pw-alice");
//
//             try {
//                 ComputerWorldState computerWorld = new ComputerWorldState();
//                 NetworkSegmentState segmentA = new NetworkSegmentState("segment-a");
//                 NetworkSegmentState segmentB = new NetworkSegmentState("segment-b");
//                 computerWorld.AddSegment(segmentA);
//                 computerWorld.AddSegment(segmentB);
//
//                 StorageDevice emptyDiskA = CreateStorageDevice("disk_a");
//                 StorageDevice emptyDiskB = CreateStorageDevice("disk_b");
//
//                 NetworkNodeState nodeA = new NetworkNodeState("node-a.local", true);
//                 nodeA.AddStorageDevice(StorageDeviceState.CreateFromAsset(emptyDiskA, rootUser));
//                 NetworkInterfaceState nodeAIf0 = new NetworkInterfaceState(
//                     "if0_a",
//                     "if0",
//                     new MacAddress(0x0000000000A1),
//                     IpAddress.FromBytes(10, 1, 0, 1),
//                     24,
//                     segmentA.Id
//                 );
//                 NetworkInterfaceState nodeAIf1 = new NetworkInterfaceState(
//                     "if1_a",
//                     "if1",
//                     new MacAddress(0x0000000000A2),
//                     IpAddress.FromBytes(10, 2, 0, 1),
//                     24,
//                     segmentB.Id
//                 );
//                 nodeA.AddInterface(nodeAIf0);
//                 nodeA.AddInterface(nodeAIf1);
//                 computerWorld.AddNode(nodeA);
//                 segmentA.AttachInterface(nodeAIf0.Id);
//                 segmentB.AttachInterface(nodeAIf1.Id);
//
//                 NetworkNodeState nodeB = new NetworkNodeState("node-b.local", true);
//                 nodeB.AddStorageDevice(StorageDeviceState.CreateFromAsset(emptyDiskB, rootUser));
//                 NetworkInterfaceState nodeBIf0 = new NetworkInterfaceState(
//                     "if0_b",
//                     "if0",
//                     new MacAddress(0x0000000000B1),
//                     IpAddress.FromBytes(10, 1, 0, 2),
//                     24,
//                     segmentA.Id
//                 );
//                 NetworkInterfaceState nodeBIf1 = new NetworkInterfaceState(
//                     "if1_b",
//                     "if1",
//                     new MacAddress(0x0000000000B2),
//                     IpAddress.FromBytes(10, 2, 0, 2),
//                     24,
//                     segmentB.Id
//                 );
//                 nodeB.AddInterface(nodeBIf0);
//                 nodeB.AddInterface(nodeBIf1);
//                 computerWorld.AddNode(nodeB);
//                 segmentA.AttachInterface(nodeBIf0.Id);
//                 segmentB.AttachInterface(nodeBIf1.Id);
//
//                 nodeA.AddRoute(new RouteEntry(
//                     new IpSubnet(IpAddress.FromBytes(203, 0, 113, 0), 24),
//                     nodeBIf0.IpAddress,
//                     nodeAIf0.Id,
//                     1,
//                     RouteSource.Static
//                 ));
//
//                 nodeB.AddRoute(new RouteEntry(
//                     new IpSubnet(IpAddress.FromBytes(203, 0, 113, 0), 24),
//                     nodeAIf1.IpAddress,
//                     nodeBIf1.Id,
//                     1,
//                     RouteSource.Static
//                 ));
//
//                 ComputerSimulation simulator = ComputerSimulation.InitializeSingleton(computerWorld);
//
//                 SecurityContext context = new SecurityContext(
//                     nodeA.Id,
//                     aliceUser,
//                     new[] { "users" },
//                     SessionOrigin.Local,
//                     false,
//                     SecurityCapability.None
//                 );
//
//                 ProgramRequest request = new ProgramRequest(
//                     computerWorld,
//                     nodeA.Id,
//                     context,
//                     IpAddress.FromBytes(203, 0, 113, 5),
//                     PacketProtocol.Icmp,
//                     "echo",
//                     string.Empty
//                 );
//
//                 ProgramResponse response = simulator.Send(request);
//
//                 Assert.IsFalse(response.Success);
//                 Assert.AreEqual("route_loop", response.Status);
//                 StringAssert.Contains("Routing loop detected.", response.Payload);
//                 Assert.GreaterOrEqual(response.Hops.Count, 2);
//             } finally {
//                 UnityEngine.Object.DestroyImmediate(rootUser);
//                 UnityEngine.Object.DestroyImmediate(aliceUser);
//             }
//         }
//
//         [Test]
//         public void Browser_Fails_For_MissingPage_On_ValidServer() {
//             TestNetworkFixture fixture = CreateBasicLanFixture();
//
//             try {
//                 WebBrowserClient webBrowser = new WebBrowserClient(
//                     fixture.Simulator,
//                     new ProgramRuntimeContext(fixture.ComputerWorld, fixture.Client.Id, fixture.ClientSecurityContext)
//                 );
//
//                 WebBrowserNavigationResult result = webBrowser.Navigate("http://intranet.local/missing-page");
//
//                 Assert.IsFalse(result.Success);
//                 Assert.AreEqual("not_found", result.Status);
//                 StringAssert.Contains("Web resource not found", result.Message);
//             } finally {
//                 fixture.Dispose();
//             }
//         }
//
//         private static TestNetworkFixture CreateBasicLanFixture() {
//             TextFile readmeFile = ScriptableObject.CreateInstance<TextFile>();
//             readmeFile.name = "readme";
//             readmeFile.textContent = "hello world";
//             readmeFile.size = 11;
//
//             WebDocumentFile indexFile = ScriptableObject.CreateInstance<WebDocumentFile>();
//             indexFile.name = "home";
//             indexFile.size = 128;
//             indexFile.pageTitle = "Home";
//
//             UserAccount rootUser = CreateUser("root", "pw-root");
//             rootUser.root = true;
//             rootUser.allowInteractiveLogin = false;
//
//             UserAccount aliceUser = CreateUser("alice", "pw-alice");
//             ComputerWorldState computerWorld = new ComputerWorldState();
//
//             NetworkSegmentState lan = new NetworkSegmentState("lan", "lan");
//             computerWorld.AddSegment(lan);
//
//             StorageDevice clientDiskAsset = CreateStorageDevice("ClientDisk");
//             clientDiskAsset.directories.Add(new DirectoryEntry {
//                 path = "/docs",
//                 owner = aliceUser,
//                 entryPermissions = StorageEntryPermissions.DefaultDirectory(),
//                 encrypted = false,
//                 encryptionKey = null
//             });
//             clientDiskAsset.files.Add(new FileEntry {
//                 path = "/docs/readme.txt",
//                 file = readmeFile,
//                 owner = aliceUser,
//                 entryPermissions = StorageEntryPermissions.DefaultFile(),
//                 encrypted = false,
//                 encryptionKey = null
//             });
//
//             StorageDevice webDiskAsset = CreateStorageDevice("WebDisk");
//             webDiskAsset.directories.Add(new DirectoryEntry {
//                 path = "/www",
//                 owner = aliceUser,
//                 entryPermissions = StorageEntryPermissions.DefaultDirectory(),
//                 encrypted = false,
//                 encryptionKey = null
//             });
//             webDiskAsset.files.Add(new FileEntry {
//                 path = "/www/index.html",
//                 file = indexFile,
//                 owner = aliceUser,
//                 entryPermissions = StorageEntryPermissions.DefaultFile(),
//                 encrypted = false,
//                 encryptionKey = null
//             });
//
//             StorageDevice dnsDiskAsset = CreateStorageDevice("DnsDisk");
//
//             StorageDeviceState clientDisk = StorageDeviceState.CreateFromAsset(clientDiskAsset, rootUser);
//             StorageDeviceState webDisk = StorageDeviceState.CreateFromAsset(webDiskAsset, rootUser);
//             StorageDeviceState dnsDisk = StorageDeviceState.CreateFromAsset(dnsDiskAsset, rootUser);
//
//             NetworkNodeState client = new NetworkNodeState("client.local", false);
//             client.AddStorageDevice(clientDisk);
//             NetworkInterfaceState clientInterface = new NetworkInterfaceState(
//                 "client_eth0",
//                 "eth0",
//                 new MacAddress(0x001122334455),
//                 IpAddress.FromBytes(10, 0, 0, 2),
//                 24,
//                 lan.Id
//             );
//             client.AddInterface(clientInterface);
//             client.AddRoute(new RouteEntry(
//                 new IpSubnet(IpAddress.FromBytes(10, 0, 0, 0), 24),
//                 default,
//                 clientInterface.Id,
//                 0,
//                 RouteSource.Connected
//             ));
//             computerWorld.AddNode(client);
//             lan.AttachInterface(clientInterface.Id);
//
//             NetworkNodeState webServer = new NetworkNodeState("intranet.local", false);
//             webServer.AddStorageDevice(webDisk);
//             NetworkInterfaceState webInterface = new NetworkInterfaceState(
//                 "web_eth0",
//                 "eth0",
//                 new MacAddress(0x001122334466),
//                 IpAddress.FromBytes(10, 0, 0, 10),
//                 24,
//                 lan.Id
//             );
//             webServer.AddInterface(webInterface);
//             webServer.AddRoute(new RouteEntry(
//                 new IpSubnet(IpAddress.FromBytes(10, 0, 0, 0), 24),
//                 default,
//                 webInterface.Id,
//                 0,
//                 RouteSource.Connected
//             ));
//             ServiceBindingState http = new ServiceBindingState("http", 80, PacketProtocol.Tcp);
//             http.SetSetting("deviceId", webDisk.Id);
//             http.SetSetting("docRoot", "/www");
//             webServer.AddService(http);
//             computerWorld.AddNode(webServer);
//             lan.AttachInterface(webInterface.Id);
//
//             NetworkNodeState dnsServer = new NetworkNodeState("dns.local", false);
//             dnsServer.AddStorageDevice(dnsDisk);
//             NetworkInterfaceState dnsInterface = new NetworkInterfaceState(
//                 "dns_eth0",
//                 "eth0",
//                 new MacAddress(0x001122334477),
//                 IpAddress.FromBytes(10, 0, 0, 53),
//                 24,
//                 lan.Id
//             );
//             dnsServer.AddInterface(dnsInterface);
//             dnsServer.AddRoute(new RouteEntry(
//                 new IpSubnet(IpAddress.FromBytes(10, 0, 0, 0), 24),
//                 default,
//                 dnsInterface.Id,
//                 0,
//                 RouteSource.Connected
//             ));
//             dnsServer.AddService(new ServiceBindingState("dns", 53, PacketProtocol.Udp));
//             computerWorld.AddNode(dnsServer);
//             lan.AttachInterface(dnsInterface.Id);
//
//             computerWorld.SetDnsRecord("dns.local", dnsInterface.IpAddress);
//             computerWorld.SetDnsRecord("intranet.local", webInterface.IpAddress);
//
//             ComputerSimulation simulator = ComputerSimulation.InitializeSingleton(computerWorld);
//
//             SecurityContext clientSecurityContext = new SecurityContext(
//                 client.Id,
//                 aliceUser,
//                 new[] { "users" },
//                 SessionOrigin.Local,
//                 false,
//                 SecurityCapability.None
//             );
//
//             return new TestNetworkFixture(
//                 computerWorld,
//                 simulator,
//                 lan,
//                 client,
//                 clientInterface,
//                 webServer,
//                 webInterface,
//                 dnsServer,
//                 dnsInterface,
//                 clientSecurityContext,
//                 readmeFile,
//                 indexFile,
//                 rootUser,
//                 aliceUser,
//                 clientDiskAsset,
//                 webDiskAsset,
//                 dnsDiskAsset
//             );
//         }
//
//         private static StorageDevice CreateStorageDevice(string name) {
//             StorageDevice device = ScriptableObject.CreateInstance<StorageDevice>();
//             device.name = name;
//             device.label = name;
//             device.kind = StorageDeviceKind.HardDisk;
//             device.capacity = 1024 * 1024;
//             return device;
//         }
//
//         private static UserAccount CreateUser(string username, string password) {
//             UserAccount user = ScriptableObject.CreateInstance<UserAccount>();
//             user.name = username;
//             user.username = username;
//             user.password = password;
//             return user;
//         }
//
//         private sealed class TestNetworkFixture : IDisposable {
//             public TestNetworkFixture(
//                 ComputerWorldState computerWorld,
//                 ComputerSimulation simulator,
//                 NetworkSegmentState lan,
//                 NetworkNodeState client,
//                 NetworkInterfaceState clientInterface,
//                 NetworkNodeState webServer,
//                 NetworkInterfaceState webInterface,
//                 NetworkNodeState dnsServer,
//                 NetworkInterfaceState dnsInterface,
//                 SecurityContext clientSecurityContext,
//                 UnityEngine.Object readmeFile,
//                 UnityEngine.Object indexFile,
//                 UnityEngine.Object rootUser,
//                 UnityEngine.Object aliceUser,
//                 UnityEngine.Object clientDiskAsset,
//                 UnityEngine.Object webDiskAsset,
//                 UnityEngine.Object dnsDiskAsset
//             ) {
//                 ComputerWorld = computerWorld;
//                 Simulator = simulator;
//                 Lan = lan;
//                 Client = client;
//                 ClientInterface = clientInterface;
//                 WebServer = webServer;
//                 WebInterface = webInterface;
//                 DnsServer = dnsServer;
//                 DnsInterface = dnsInterface;
//                 ClientSecurityContext = clientSecurityContext;
//                 ReadmeFile = readmeFile;
//                 IndexFile = indexFile;
//                 RootUser = rootUser;
//                 AliceUser = aliceUser;
//                 ClientDiskAsset = clientDiskAsset;
//                 WebDiskAsset = webDiskAsset;
//                 DnsDiskAsset = dnsDiskAsset;
//             }
//
//             public ComputerWorldState ComputerWorld { get; }
//             public ComputerSimulation Simulator { get; }
//             public NetworkSegmentState Lan { get; }
//             public NetworkNodeState Client { get; }
//             public NetworkInterfaceState ClientInterface { get; }
//             public NetworkNodeState WebServer { get; }
//             public NetworkInterfaceState WebInterface { get; }
//             public NetworkNodeState DnsServer { get; }
//             public NetworkInterfaceState DnsInterface { get; }
//             public SecurityContext ClientSecurityContext { get; }
//             public UnityEngine.Object ReadmeFile { get; }
//             public UnityEngine.Object IndexFile { get; }
//             public UnityEngine.Object RootUser { get; }
//             public UnityEngine.Object AliceUser { get; }
//             public UnityEngine.Object ClientDiskAsset { get; }
//             public UnityEngine.Object WebDiskAsset { get; }
//             public UnityEngine.Object DnsDiskAsset { get; }
//
//             public void Dispose() {
//                 if (ReadmeFile != null) {
//                     UnityEngine.Object.DestroyImmediate(ReadmeFile);
//                 }
//
//                 if (IndexFile != null) {
//                     UnityEngine.Object.DestroyImmediate(IndexFile);
//                 }
//
//                 if (RootUser != null) {
//                     UnityEngine.Object.DestroyImmediate(RootUser);
//                 }
//
//                 if (AliceUser != null) {
//                     UnityEngine.Object.DestroyImmediate(AliceUser);
//                 }
//
//                 if (ClientDiskAsset != null) {
//                     UnityEngine.Object.DestroyImmediate(ClientDiskAsset);
//                 }
//
//                 if (WebDiskAsset != null) {
//                     UnityEngine.Object.DestroyImmediate(WebDiskAsset);
//                 }
//
//                 if (DnsDiskAsset != null) {
//                     UnityEngine.Object.DestroyImmediate(DnsDiskAsset);
//                 }
//             }
//         }
//     }
// }

