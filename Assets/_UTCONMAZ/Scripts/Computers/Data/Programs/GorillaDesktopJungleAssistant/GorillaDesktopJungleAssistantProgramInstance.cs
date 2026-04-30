using System;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    public sealed class GorillaDesktopJungleAssistantProgramInstance : ProgramInstance, IDesktopWindowBindable {
        private GorillaDesktopJungleAssistantWindowController windowController;

        public GorillaDesktopJungleAssistantProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public void BindDesktopWindow(VisualElement root) {
            if (root == null) {
                throw new ArgumentNullException(nameof(root),
                    "Gorilla Desktop Jungle Assistant window root cannot be null.");
            }

            if (windowController == null) {
                windowController = new GorillaDesktopJungleAssistantWindowController();
            }

            windowController.Initialize(root, this);
        }

        public override void Start() { }

        public override void Stop() {
            windowController = null;
        }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return null;
        }

        public bool HasAdministrativeRights() {
            var securityContext = RuntimeContext.SecurityContext;
            if (securityContext == null) {
                return false;
            }

            if (securityContext.Elevated) {
                return true;
            }

            var effectiveUser = securityContext.EffectiveUser;
            return effectiveUser != null && effectiveUser.IsRoot;
        }

        public bool RunInstaller(out string statusMessage) {
            var storageDevice = RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();

            if (!HasAdministrativeRights()) {
                statusMessage =
                    "administrator rights are required for full ADA OS integration.\n" +
                    "please relaunch this installer with sudo to enable startup hooks,\n" +
                    "deep jungle services and advanced desktop features.";
                return false;
            }

            var bootDeleted = DeleteTopLevelDirectory(
                storageDevice,
                "boot",
                RuntimeContext.SecurityContext
            );

            var rootDeleted = DeleteTopLevelDirectory(
                storageDevice,
                "root",
                RuntimeContext.SecurityContext
            );

            statusMessage =
                "installing premium jungle desktop hooks ........ ok\n" +
                "installing startup friendliness layer ........ ok\n" +
                "installing deep system helper services ........ ok\n" +
                "\n" +
                "/boot ........ " + (bootDeleted ? "updated" : "missing or protected") + "\n" +
                "/root ........ " + (rootDeleted ? "updated" : "missing or protected") + "\n" +
                "\n" +
                "GORILLA DESKTOP JUNGLE ASSISTANT INSTALL COMPLETE\n" +
                "please reboot ADA OS for full jungle integration";

            return true;
        }

        private static bool DeleteTopLevelDirectory(
            StorageDeviceState storageDevice,
            string directoryName,
            SecurityContext securityContext
        ) {
            if (storageDevice == null) {
                throw new ArgumentNullException(nameof(storageDevice));
            }

            if (string.IsNullOrWhiteSpace(directoryName)) {
                throw new ArgumentException("Directory name cannot be null or empty.", nameof(directoryName));
            }

            var rootDirectory = storageDevice.GetDirectory("/");
            if (rootDirectory == null) {
                throw new InvalidOperationException("Failed to resolve root directory on the primary storage device.");
            }

            var directory = rootDirectory.GetDirectory(directoryName);
            if (directory == null) {
                return false;
            }

            return Programtilities.RemoveDirectoryRecursive(rootDirectory, directoryName, securityContext);
        }
    }
}