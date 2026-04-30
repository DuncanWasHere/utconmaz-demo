// using System;
// using NUnit.Framework;
// using UnityEngine;
//
// namespace Utconmaz.Computers.Tests {
//     public sealed class ComputersSecurityTests {
//         [Test]
//         public void LocalOwner_CanDeleteOwnFile() {
//             SecurityFixture fixture = CreateFixture();
//
//             try {
//                 FileEntryState file = fixture.Device.GetFile("/docs/notes.txt");
//                 Assert.NotNull(file);
//
//                 FileEntryState deleted = fixture.Device.DeleteFile("/docs/notes.txt", fixture.AliceUser);
//
//                 Assert.NotNull(deleted);
//                 Assert.IsNull(fixture.Device.GetFile("/docs/notes.txt"));
//             } finally {
//                 fixture.Dispose();
//             }
//         }
//
//         [Test]
//         public void RemoteUnauthorizedUser_CannotDeleteProtectedFile() {
//             SecurityFixture fixture = CreateFixture();
//
//             try {
//                 FileEntryState deleted = fixture.Device.DeleteFile("/docs/notes.txt", fixture.EveUser);
//
//                 Assert.IsNull(deleted);
//                 Assert.NotNull(fixture.Device.GetFile("/docs/notes.txt"));
//             } finally {
//                 fixture.Dispose();
//             }
//         }
//
//         [Test]
//         public void EncryptedFile_CannotBeRead_WithoutKey() {
//             SecurityFixture fixture = CreateFixture(includeEncrypted: true);
//
//             try {
//                 FileEntryState file = fixture.Device.GetFile("/docs/secrets.txt");
//                 Assert.NotNull(file);
//
//                 Assert.IsFalse(AuthorizationEvaluator.CanReadFile(fixture.AliceContext, file));
//             } finally {
//                 fixture.Dispose();
//             }
//         }
//
//         [Test]
//         public void EncryptedFile_CanBeRead_WithUnlockedKey() {
//             SecurityFixture fixture = CreateFixture(includeEncrypted: true);
//
//             try {
//                 fixture.AliceContext.UnlockKey("vault-key");
//
//                 FileEntryState file = fixture.Device.GetFile("/docs/secrets.txt");
//                 Assert.NotNull(file);
//
//                 Assert.IsTrue(AuthorizationEvaluator.CanReadFile(fixture.AliceContext, file));
//             } finally {
//                 fixture.Dispose();
//             }
//         }
//
//         [Test]
//         public void Root_BypassesAllPermissions() {
//             SecurityFixture fixture = CreateFixture();
//
//             try {
//                 FileEntryState deleted = fixture.Device.DeleteFile("/docs/notes.txt", fixture.RootUser);
//
//                 Assert.NotNull(deleted);
//                 Assert.IsNull(fixture.Device.GetFile("/docs/notes.txt"));
//             } finally {
//                 fixture.Dispose();
//             }
//         }
//
//         private static SecurityFixture CreateFixture(bool includeEncrypted = false) {
//             UserAccount root = CreateUser("root", true);
//             UserAccount alice = CreateUser("alice");
//             UserAccount eve = CreateUser("eve");
//
//             StorageDevice asset = ScriptableObject.CreateInstance<StorageDevice>();
//             asset.name = "SecurityDisk";
//             asset.label = "SecurityDisk";
//             asset.kind = StorageDeviceKind.HardDisk;
//             asset.capacity = 4096;
//
//             asset.directories.Add(new DirectoryEntry {
//                 path = "/docs",
//                 owner = alice,
//                 entryPermissions = new StorageEntryPermissions {
//                     owner = StorageAccess.Read | StorageAccess.Write | StorageAccess.Execute,
//                     defaults = StorageAccess.None
//                 },
//                 encrypted = false,
//                 encryptionKey = null
//             });
//
//             asset.files.Add(new FileEntry {
//                 path = "/docs/notes.txt",
//                 file = CreateTextFile("notes", "hello world"),
//                 owner = alice,
//                 entryPermissions = new StorageEntryPermissions {
//                     owner = StorageAccess.Read | StorageAccess.Write,
//                     defaults = StorageAccess.None
//                 },
//                 encrypted = false,
//                 encryptionKey = null
//             });
//
//             if (includeEncrypted) {
//                 asset.files.Add(new FileEntry {
//                     path = "/docs/secrets.txt",
//                     file = CreateTextFile("secrets", "classified"),
//                     owner = alice,
//                     entryPermissions = new StorageEntryPermissions {
//                         owner = StorageAccess.Read | StorageAccess.Write,
//                         defaults = StorageAccess.None
//                     },
//                     encrypted = true,
//                     encryptionKey = "vault-key"
//                 });
//             }
//
//             StorageDeviceState device = StorageDeviceState.CreateFromAsset(asset, root);
//
//             SecurityContext aliceContext = new SecurityContext(
//                 "node",
//                 alice,
//                 new[] { "users" },
//                 SessionOrigin.Local,
//                 false,
//                 SecurityCapability.None
//             );
//
//             SecurityContext eveContext = new SecurityContext(
//                 "node",
//                 eve,
//                 new[] { "guests" },
//                 SessionOrigin.Remote,
//                 false,
//                 SecurityCapability.None
//             );
//
//             SecurityContext rootContext = new SecurityContext(
//                 "node",
//                 root,
//                 new[] { "root" },
//                 SessionOrigin.Local,
//                 true,
//                 SecurityCapability.BypassReadPermissions |
//                 SecurityCapability.BypassWritePermissions |
//                 SecurityCapability.BypassExecutePermissions |
//                 SecurityCapability.BypassDeletePermissions |
//                 SecurityCapability.BypassEncryption |
//                 SecurityCapability.ElevatePrivileges
//             );
//
//             return new SecurityFixture(
//                 device,
//                 root,
//                 alice,
//                 eve,
//                 aliceContext,
//                 eveContext,
//                 rootContext,
//                 asset
//             );
//         }
//
//         private static UserAccount CreateUser(string username, bool isRoot = false) {
//             UserAccount user = ScriptableObject.CreateInstance<UserAccount>();
//             user.name = username;
//             user.username = username;
//             user.password = "pw-" + username;
//             user.root = isRoot;
//             user.allowInteractiveLogin = !isRoot;
//             return user;
//         }
//
//         private static TextFile CreateTextFile(string name, string content) {
//             TextFile file = ScriptableObject.CreateInstance<TextFile>();
//             file.name = name;
//             file.textContent = content;
//             file.size = content.Length;
//             return file;
//         }
//
//         private sealed class SecurityFixture : IDisposable {
//             public SecurityFixture(
//                 StorageDeviceState device,
//                 UserAccount root,
//                 UserAccount alice,
//                 UserAccount eve,
//                 SecurityContext aliceContext,
//                 SecurityContext eveContext,
//                 SecurityContext rootContext,
//                 ScriptableObject asset
//             ) {
//                 Device = device;
//                 RootUser = root;
//                 AliceUser = alice;
//                 EveUser = eve;
//                 AliceContext = aliceContext;
//                 EveContext = eveContext;
//                 RootContext = rootContext;
//                 Asset = asset;
//             }
//
//             public StorageDeviceState Device { get; }
//             public UserAccount RootUser { get; }
//             public UserAccount AliceUser { get; }
//             public UserAccount EveUser { get; }
//             public SecurityContext AliceContext { get; }
//             public SecurityContext EveContext { get; }
//             public SecurityContext RootContext { get; }
//             public ScriptableObject Asset { get; }
//
//             public void Dispose() {
//                 if (Asset != null) {
//                     UnityEngine.Object.DestroyImmediate(Asset);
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
//                 if (EveUser != null) {
//                     UnityEngine.Object.DestroyImmediate(EveUser);
//                 }
//             }
//         }
//     }
// }

