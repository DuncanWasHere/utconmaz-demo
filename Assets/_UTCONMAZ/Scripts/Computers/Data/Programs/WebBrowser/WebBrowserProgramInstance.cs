using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    public sealed class WebBrowserProgramInstance : ProgramInstance, IDesktopWindowBindable {
        private WebBrowserClient webBrowserClient;
        private WebBrowserWindowController windowController;

        public WebBrowserProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public WebBrowserClient WebBrowserClient {
            get {
                if (webBrowserClient == null) {
                    throw new InvalidOperationException("Browser has not been started.");
                }

                return webBrowserClient;
            }
        }

        public void BindDesktopWindow(VisualElement root) {
            if (root == null) {
                Debug.LogError("BrowserProgramInstance: Cannot bind a null browser root.");
                throw new ArgumentNullException(nameof(root), "Browser window root cannot be null.");
            }

            if (webBrowserClient == null) {
                Start();
            }

            if (windowController == null) {
                windowController = new WebBrowserWindowController();
            }

            windowController.Initialize(root, this);
        }

        public override void Start() {
            if (webBrowserClient != null) {
                return;
            }

            webBrowserClient = new WebBrowserClient(RuntimeContext);
        }

        public string DownloadDocument(WebBrowserDocument document) {
            if (document == null) {
                throw new ArgumentNullException(nameof(document), "Browser download document cannot be null.");
            }

            if (document.File == null) {
                throw new InvalidOperationException(
                    "Browser download failed because the remote resource did not resolve to a file.");
            }

            if (document.IsHtmlDocument) {
                throw new InvalidOperationException(
                    "Browser download failed because the remote resource is an HTML page.");
            }

            StorageDeviceState device = RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
            UserAccountState user = Programtilities.GetAuthenticatedUser(RuntimeContext);

            string downloadsPath = Programtilities.GetUserDownloadsPath(user);
            string sourceFileName = ComputerPath.GetFileName(document.SourceFilePath);

            if (string.IsNullOrWhiteSpace(sourceFileName)) {
                sourceFileName = document.File.name;
            }

            if (string.IsNullOrWhiteSpace(sourceFileName)) {
                throw new InvalidOperationException(
                    "Browser download failed because the remote file name could not be resolved.");
            }

            string targetFileName = ResolveUniqueFileName(device, downloadsPath, sourceFileName);
            FileEntryState createdFile = device.CreateFile(
                downloadsPath,
                document.File,
                targetFileName,
                user.Id,
                StorageEntryPermissions.DefaultFile()
            );

            if (createdFile == null) {
                throw new InvalidOperationException(
                    "Browser download failed because the local file could not be created at '" +
                    ComputerPath.Combine(downloadsPath, targetFileName) +
                    "'."
                );
            }

            NotifyDownloadedFileSaved(createdFile);
            return ComputerPath.Combine(downloadsPath, targetFileName);
        }

        public override void Stop() {
            if (windowController != null) {
                windowController.Dispose();
                windowController = null;
            }

            webBrowserClient = null;
        }

        private static string ResolveUniqueFileName(StorageDeviceState device, string directoryPath, string fileName) {
            string candidate = fileName;
            string stem = fileName;
            string extension = string.Empty;

            int dotIndex = fileName.LastIndexOf('.');
            if (dotIndex > 0) {
                stem = fileName.Substring(0, dotIndex);
                extension = fileName.Substring(dotIndex);
            }

            int duplicateIndex = 1;
            while (device.GetFile(ComputerPath.Combine(directoryPath, candidate)) != null) {
                candidate = stem + " (" + duplicateIndex + ")" + extension;
                duplicateIndex++;
            }

            return candidate;
        }

        public void NotifyDownloadedFileSaved(FileEntryState fileEntry) {
            if (fileEntry == null) {
                throw new ArgumentNullException(nameof(fileEntry), "Downloaded file entry cannot be null.");
            }

            if (RuntimeContext.HostComputer == null) {
                return;
            }

            DesktopMenuController desktopMenu = RuntimeContext.HostComputer.GetComponentInChildren<DesktopMenuController>(true);
            if (desktopMenu == null) {
                return;
            }

            if (fileEntry.File is ExecutableFile) {
                desktopMenu.Rebuild();
            }
        }
    }
}
