using System;
using UnityEngine;

namespace Utconmaz.Computers {
    public sealed partial class StorageDeviceState {
        private static readonly string[] StandardSystemDirectories = {
            "bin",
            "boot",
            "etc",
            "home",
            "root",
            "var"
        };

        private static readonly string[] StandardUserDirectories = {
            "Desktop",
            "Documents",
            "Downloads",
            "Music",
            "Pictures",
            "Videos"
        };

        private static readonly CriticalSystemFileDefinition[] CriticalSystemFiles = {
            new("/boot/ada", 262144, SystemComponentKind.BootKernel, true, false, false, "Primary ADA kernel image required to start the device."),
            new("/boot/initmesh.utx", 131072, SystemComponentKind.BootInit, true, false, false, "Primary init/runtime loader required during early startup."),
            new("/boot/boot.map", 8192, SystemComponentKind.BootManifest, true, false, false, "Boot component manifest used by the startup loader."),
            new("/root/.authvault", 4096, SystemComponentKind.RootAuthority, false, false, true, "Privileged authority bundle used for high-trust administrative recovery."),
            new("/root/.rescue.seed", 4096, SystemComponentKind.RootRecovery, false, false, true, "Recovery seed required for emergency maintenance flows."),
            new("/root/.trust.tbl", 6144, SystemComponentKind.RootTrustStore, false, true, true, "Root trust table required for secure shell and privileged subsystem validation.")
        };

        public void EnsureDefaultFilesystemLayout(string rootAccountId) {
            if (string.IsNullOrWhiteSpace(rootAccountId)) {
                throw new ArgumentException("Cannot ensure the default filesystem layout without a root account ID.", nameof(rootAccountId));
            }

            AddValidAccountId(rootAccountId);

            DirectoryEntryState rootDirectory = GetDirectory("/");
            if (rootDirectory == null) {
                throw new InvalidOperationException("Failed to resolve '/'.");
            }

            rootDirectory.OwnerAccountId = rootAccountId;
            rootDirectory.EntryPermissions = GetDefaultDirectoryPermissionsForPath("/", rootAccountId, rootAccountId);

            for (int i = 0; i < StandardSystemDirectories.Length; i++) {
                string directoryName = StandardSystemDirectories[i];
                string path = "/" + directoryName;

                DirectoryEntryState directory = GetDirectory(path);
                if (directory == null) {
                    directory = CreateDirectory(
                        "/",
                        directoryName,
                        rootAccountId,
                        GetDefaultDirectoryPermissionsForPath(path, rootAccountId, rootAccountId)
                    );

                    if (directory == null) {
                        throw new InvalidOperationException("Failed to create '" + path + "'.");
                    }
                }

                directory.OwnerAccountId = rootAccountId;
                directory.EntryPermissions = GetDefaultDirectoryPermissionsForPath(path, rootAccountId, rootAccountId);
            }

            ApplyDefaultOwnershipAndPermissions(rootAccountId);
            EnsureRequiredSystemFiles(rootAccountId);
        }

        public void EnsureDefaultHomeLayout(string accountId, string userName) {
            if (string.IsNullOrWhiteSpace(accountId)) {
                throw new ArgumentException("Cannot ensure the default home layout without an account ID.", nameof(accountId));
            }

            if (string.IsNullOrWhiteSpace(userName)) {
                throw new ArgumentException("Cannot ensure the default home layout without a user name.", nameof(userName));
            }

            string normalizedUserName = UserAccountState.NormalizePrincipal(userName);
            if (string.IsNullOrWhiteSpace(normalizedUserName) ||
                string.Equals(normalizedUserName, "root", StringComparison.Ordinal)) {
                return;
            }

            AddValidAccountId(accountId);

            string homePath = "/home/" + normalizedUserName;
            DirectoryEntryState homeDirectory = GetDirectory(homePath);

            if (homeDirectory == null) {
                homeDirectory = CreateDirectory(
                    "/home",
                    normalizedUserName,
                    accountId,
                    GetDefaultDirectoryPermissionsForPath(homePath, accountId, string.Empty)
                );

                if (homeDirectory == null) {
                    throw new InvalidOperationException("Failed to create '" + homePath + "'.");
                }
            }

            homeDirectory.OwnerAccountId = accountId;
            homeDirectory.EntryPermissions = GetDefaultDirectoryPermissionsForPath(homePath, accountId, string.Empty);

            for (int i = 0; i < StandardUserDirectories.Length; i++) {
                string directoryName = StandardUserDirectories[i];
                string path = homePath + "/" + directoryName;

                DirectoryEntryState directory = GetDirectory(path);
                if (directory == null) {
                    directory = CreateDirectory(
                        homePath,
                        directoryName,
                        accountId,
                        GetDefaultDirectoryPermissionsForPath(path, accountId, string.Empty)
                    );

                    if (directory == null) {
                        throw new InvalidOperationException("Failed to create '" + path + "'.");
                    }
                }

                directory.OwnerAccountId = accountId;
                directory.EntryPermissions = GetDefaultDirectoryPermissionsForPath(path, accountId, string.Empty);
            }

            EnsureDefaultDesktopProgramShortcuts(accountId, normalizedUserName);
        }
        
        public void EnsureDefaultDesktopProgramShortcuts(string accountId, string userName) {
            if (string.IsNullOrWhiteSpace(accountId)) {
                throw new ArgumentException("Cannot ensure desktop shortcuts without an account ID.", nameof(accountId));
            }

            if (string.IsNullOrWhiteSpace(userName)) {
                throw new ArgumentException("Cannot ensure desktop shortcuts without a user name.", nameof(userName));
            }

            string normalizedUserName = UserAccountState.NormalizePrincipal(userName);
            if (string.IsNullOrWhiteSpace(normalizedUserName) ||
                string.Equals(normalizedUserName, "root", StringComparison.Ordinal)) {
                return;
            }

            string desktopPath = "/home/" + normalizedUserName + "/Desktop";
            DirectoryEntryState desktopDirectory = GetDirectory(desktopPath);
            if (desktopDirectory == null) {
                throw new InvalidOperationException("Failed to resolve '" + desktopPath + "'.");
            }

            DirectoryEntryState binDirectory = GetDirectory("/bin");
            if (binDirectory == null) {
                return;
            }

            for (int i = 0; i < binDirectory.Files.Count; i++) {
                FileEntryState executableEntry = binDirectory.Files[i];
                if (executableEntry == null || executableEntry.File is not ExecutableFile) {
                    continue;
                }

                EnsureDesktopShortcutFile(desktopPath, executableEntry, accountId);
            }
        }

        private void EnsureDesktopShortcutFile(
            string desktopPath,
            FileEntryState executableEntry,
            string accountId
        ) {
            if (string.IsNullOrWhiteSpace(desktopPath)) {
                throw new ArgumentException("Desktop path cannot be null or empty.", nameof(desktopPath));
            }

            if (executableEntry == null) {
                throw new ArgumentNullException(nameof(executableEntry));
            }

            string executableName = executableEntry.GetFileName();
            string shortcutPath = ComputerPath.Combine(desktopPath, executableName);

            FileEntryState existingFile = GetFile(shortcutPath);
            if (existingFile != null) {
                if (existingFile.File is ShortcutFile existingShortcut &&
                    string.Equals(existingShortcut.executablePath, "/bin/" + executableName, StringComparison.Ordinal)) {
                    existingFile.OwnerAccountId = accountId;
                    existingFile.EntryPermissions = GetDefaultFilePermissionsForPath(shortcutPath, accountId, string.Empty);
                }

                return;
            }

            if (GetDirectory(shortcutPath) != null) {
                return;
            }

            ShortcutFile shortcutFile = ScriptableObject.CreateInstance<ShortcutFile>();
            shortcutFile.name = executableName;
            shortcutFile.executablePath = "/bin/" + executableName;
            shortcutFile.hideFlags = HideFlags.HideAndDontSave;

            FileEntryState createdShortcut = CreateFile(
                desktopPath,
                shortcutFile,
                executableName,
                accountId,
                GetDefaultFilePermissionsForPath(shortcutPath, accountId, string.Empty)
            );

            if (createdShortcut == null) {
                throw new InvalidOperationException(
                    "Failed to create desktop shortcut for executable '/bin/" + executableName + "'."
                );
            }
        }

        public void EnsureRequiredSystemFiles(string rootAccountId) {
            if (string.IsNullOrWhiteSpace(rootAccountId)) {
                throw new ArgumentException("Cannot ensure required system files without a root account ID.", nameof(rootAccountId));
            }

            AddValidAccountId(rootAccountId);

            for (int i = 0; i < CriticalSystemFiles.Length; i++) {
                CriticalSystemFileDefinition definition = CriticalSystemFiles[i];
                string parentPath = ComputerPath.GetDirectoryName(definition.Path);
                string fileName = ComputerPath.GetFileName(definition.Path);

                DirectoryEntryState parentDirectory = GetDirectory(parentPath);
                if (parentDirectory == null) {
                    throw new InvalidOperationException(
                        "Failed to resolve parent directory '" + parentPath + "' for critical system file '" + definition.Path + "'."
                    );
                }

                FileEntryState existingFile = GetFile(definition.Path);
                if (existingFile == null || existingFile.File is not SystemComponentFile existingSystemFile) {
                    if (existingFile != null) {
                        FileEntryState removed = DeleteFile(definition.Path, rootAccountId, true);
                        if (removed == null) {
                            throw new InvalidOperationException("Failed to replace invalid required system file '" + definition.Path + "'.");
                        }
                    }

                    SystemComponentFile systemFile = CreateSystemComponentFile(definition);
                    FileEntryState createdFile = CreateFile(
                        parentPath,
                        systemFile,
                        fileName,
                        rootAccountId,
                        GetDefaultFilePermissionsForPath(definition.Path, rootAccountId, rootAccountId)
                    );

                    if (createdFile == null) {
                        throw new InvalidOperationException("Failed to create required system file '" + definition.Path + "'.");
                    }

                    continue;
                }

                ApplySystemComponentDefinition(existingSystemFile, definition);
                existingFile.OwnerAccountId = rootAccountId;
                existingFile.EntryPermissions = GetDefaultFilePermissionsForPath(definition.Path, rootAccountId, rootAccountId);
            }
        }

        public void ApplyDefaultOwnershipAndPermissions(string rootAccountId) {
            if (string.IsNullOrWhiteSpace(rootAccountId)) {
                throw new ArgumentException("Root account ID cannot be null or empty.", nameof(rootAccountId));
            }

            DirectoryEntryState rootDirectory = GetDirectory("/");
            if (rootDirectory == null) {
                throw new InvalidOperationException("Failed to resolve '/' while applying default ownership and permissions.");
            }

            ApplyDefaultOwnershipAndPermissionsRecursive(rootDirectory, "/", rootAccountId);
        }

        public bool CanBootSystem() {
            return HasRequiredSystemFiles(file => file.RequiredForBoot);
        }

        public bool CanStartShellSystem() {
            return HasRequiredSystemFiles(file => file.RequiredForBoot || file.RequiredForShell);
        }

        public bool CanUseRecoverySystem() {
            return HasRequiredSystemFiles(file => file.RequiredForRecovery);
        }

        private bool HasRequiredSystemFiles(Func<CriticalSystemFileDefinition, bool> predicate) {
            if (predicate == null) {
                throw new ArgumentNullException(nameof(predicate));
            }

            for (int i = 0; i < CriticalSystemFiles.Length; i++) {
                CriticalSystemFileDefinition definition = CriticalSystemFiles[i];
                if (!predicate(definition)) {
                    continue;
                }

                if (GetFile(definition.Path) == null) {
                    return false;
                }
            }

            return true;
        }

        private void ApplyDefaultOwnershipAndPermissionsRecursive(
            DirectoryEntryState directory,
            string path,
            string rootAccountId
        ) {
            if (directory == null) {
                throw new ArgumentNullException(nameof(directory));
            }

            if (string.IsNullOrWhiteSpace(path)) {
                throw new ArgumentException("Path cannot be null or empty.", nameof(path));
            }

            string ownerAccountId = ResolveDefaultOwnerAccountId(path, directory.OwnerAccountId, rootAccountId);
            directory.OwnerAccountId = ownerAccountId;
            directory.EntryPermissions = GetDefaultDirectoryPermissionsForPath(path, ownerAccountId, rootAccountId);

            for (int fileIndex = 0; fileIndex < directory.Files.Count; fileIndex++) {
                FileEntryState file = directory.Files[fileIndex];
                string filePath = path == "/"
                    ? "/" + file.GetFileName()
                    : path + "/" + file.GetFileName();

                string fileOwnerAccountId = ResolveDefaultOwnerAccountId(filePath, file.OwnerAccountId, rootAccountId);
                file.OwnerAccountId = fileOwnerAccountId;
                file.EntryPermissions = GetDefaultFilePermissionsForPath(filePath, fileOwnerAccountId, rootAccountId);
            }

            for (int directoryIndex = 0; directoryIndex < directory.Directories.Count; directoryIndex++) {
                DirectoryEntryState child = directory.Directories[directoryIndex];
                string childPath = path == "/"
                    ? "/" + child.Name
                    : path + "/" + child.Name;

                ApplyDefaultOwnershipAndPermissionsRecursive(child, childPath, rootAccountId);
            }
        }

        private static string ResolveDefaultOwnerAccountId(string path, string existingOwnerAccountId, string rootAccountId) {
            if (string.IsNullOrWhiteSpace(path) || path == "/") {
                return rootAccountId;
            }

            string normalizedPath = ComputerPath.Normalize(path);

            if (!normalizedPath.StartsWith("/home/", StringComparison.Ordinal)) {
                return rootAccountId;
            }

            string remainder = normalizedPath.Substring("/home/".Length);
            int slashIndex = remainder.IndexOf('/');
            string userName = slashIndex >= 0 ? remainder.Substring(0, slashIndex) : remainder;
            string normalizedUserName = UserAccountState.NormalizePrincipal(userName);

            if (string.IsNullOrWhiteSpace(normalizedUserName) ||
                string.Equals(normalizedUserName, "root", StringComparison.Ordinal)) {
                return rootAccountId;
            }

            if (!string.IsNullOrWhiteSpace(existingOwnerAccountId)) {
                return existingOwnerAccountId;
            }

            return rootAccountId;
        }

        private static StorageEntryPermissions GetDefaultDirectoryPermissionsForPath(
            string path,
            string ownerAccountId,
            string rootAccountId
        ) {
            string normalizedPath = ComputerPath.Normalize(path);

            if (normalizedPath == "/") {
                return CreatePermissions("root", 7, 5, 5);
            }

            if (string.Equals(normalizedPath, "/root", StringComparison.Ordinal) ||
                normalizedPath.StartsWith("/root/", StringComparison.Ordinal)) {
                return CreatePermissions("root", 7, 0, 0);
            }

            if (string.Equals(normalizedPath, "/home", StringComparison.Ordinal)) {
                return CreatePermissions("root", 7, 5, 5);
            }

            if (normalizedPath.StartsWith("/home/", StringComparison.Ordinal) &&
                !string.IsNullOrWhiteSpace(ownerAccountId) &&
                !string.Equals(ownerAccountId, rootAccountId, StringComparison.Ordinal)) {
                return CreatePermissions(string.Empty, 7, 0, 0);
            }

            return CreatePermissions("root", 7, 5, 5);
        }

        private static StorageEntryPermissions GetDefaultFilePermissionsForPath(
            string path,
            string ownerAccountId,
            string rootAccountId
        ) {
            string normalizedPath = ComputerPath.Normalize(path);

            if (normalizedPath.StartsWith("/home/", StringComparison.Ordinal) &&
                !string.IsNullOrWhiteSpace(ownerAccountId) &&
                !string.Equals(ownerAccountId, rootAccountId, StringComparison.Ordinal)) {
                return CreatePermissions(string.Empty, 6, 0, 0);
            }

            if (normalizedPath.StartsWith("/root/", StringComparison.Ordinal)) {
                return CreatePermissions("root", 6, 0, 0);
            }

            if (normalizedPath.StartsWith("/boot/", StringComparison.Ordinal)) {
                return CreatePermissions("root", 6, 4, 4);
            }

            if (normalizedPath.StartsWith("/bin/", StringComparison.Ordinal)) {
                return CreatePermissions("root", 7, 5, 5);
            }

            return CreatePermissions("root", 6, 4, 4);
        }

        private static StorageEntryPermissions CreatePermissions(string groupName, int owner, int group, int other) {
            return new StorageEntryPermissions {
                owner = ParseAccess(owner),
                group = ParseAccess(group),
                other = ParseAccess(other),
                groupName = groupName ?? string.Empty
            };
        }

        private static StorageAccess ParseAccess(int value) {
            return value switch {
                0 => StorageAccess.None,
                1 => StorageAccess.Execute,
                2 => StorageAccess.Write,
                3 => StorageAccess.Write | StorageAccess.Execute,
                4 => StorageAccess.Read,
                5 => StorageAccess.Read | StorageAccess.Execute,
                6 => StorageAccess.Read | StorageAccess.Write,
                7 => StorageAccess.Read | StorageAccess.Write | StorageAccess.Execute,
                _ => throw new ArgumentOutOfRangeException(nameof(value), "Permission digit must be between 0 and 7.")
            };
        }

        private static SystemComponentFile CreateSystemComponentFile(CriticalSystemFileDefinition definition) {
            SystemComponentFile file = ScriptableObject.CreateInstance<SystemComponentFile>();
            file.name = ComputerPath.GetFileName(definition.Path);
            file.hideFlags = HideFlags.HideAndDontSave;

            ApplySystemComponentDefinition(file, definition);
            return file;
        }

        private static void ApplySystemComponentDefinition(SystemComponentFile file, CriticalSystemFileDefinition definition) {
            if (file == null) {
                throw new ArgumentNullException(nameof(file), "Cannot apply a system component definition to a null file.");
            }

            file.size = definition.Size;
            file.componentId = definition.ComponentId;
            file.componentKind = definition.ComponentKind;
            file.requiredForBoot = definition.RequiredForBoot;
            file.requiredForShell = definition.RequiredForShell;
            file.requiredForRecovery = definition.RequiredForRecovery;
            file.description = definition.Description;
        }

        private readonly struct CriticalSystemFileDefinition {
            public CriticalSystemFileDefinition(
                string path,
                int size,
                SystemComponentKind componentKind,
                bool requiredForBoot,
                bool requiredForShell,
                bool requiredForRecovery,
                string description
            ) {
                Path = ComputerPath.Normalize(path);
                Size = size;
                ComponentKind = componentKind;
                RequiredForBoot = requiredForBoot;
                RequiredForShell = requiredForShell;
                RequiredForRecovery = requiredForRecovery;
                Description = description ?? string.Empty;
                ComponentId = BuildComponentId(ComponentKind);
            }

            public string Path { get; }
            public int Size { get; }
            public string ComponentId { get; }
            public SystemComponentKind ComponentKind { get; }
            public bool RequiredForBoot { get; }
            public bool RequiredForShell { get; }
            public bool RequiredForRecovery { get; }
            public string Description { get; }

            private static string BuildComponentId(SystemComponentKind componentKind) {
                return componentKind switch {
                    SystemComponentKind.BootKernel => "boot.kernel",
                    SystemComponentKind.BootInit => "boot.init",
                    SystemComponentKind.BootManifest => "boot.manifest",
                    SystemComponentKind.RootAuthority => "root.authority",
                    SystemComponentKind.RootRecovery => "root.recovery",
                    SystemComponentKind.RootTrustStore => "root.truststore",
                    _ => "system.unknown"
                };
            }
        }
        
        public static string GetUserHomePath(UserAccountState account) {
            if (account == null) {
                throw new ArgumentNullException(nameof(account));
            }

            if (string.IsNullOrWhiteSpace(account.UserName)) {
                throw new InvalidOperationException("Cannot resolve a home path for an account with no user name.");
            }

            return "/home/" + account.UserName;
        }

        public static string GetUserDownloadsPath(UserAccountState account) {
            return ComputerPath.Combine(GetUserHomePath(account), "Downloads");
        }

    }
}
