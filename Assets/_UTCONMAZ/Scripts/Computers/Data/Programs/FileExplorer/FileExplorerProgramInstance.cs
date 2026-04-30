using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    public sealed class FileExplorerProgramInstance : ProgramInstance, IDesktopWindowBindable {
        private FileExplorerWindowController windowController;

        [Tooltip("Path opened when the explorer window is first shown.")]
        public string InitialPath { get; set; } = string.Empty;

        public FileExplorerProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) {
        }

        public void BindDesktopWindow(VisualElement root) {
            if (root == null) {
                throw new ArgumentNullException(nameof(root), "File Explorer window root cannot be null.");
            }

            if (windowController == null) {
                windowController = new FileExplorerWindowController();
            }

            windowController.Initialize(root, this);
        }

        public bool TryOpenFile(FileEntryState file, out string statusMessage) {
            if (file == null || file.File == null) {
                statusMessage = "Invalid file.";
                return false;
            }

            if (RuntimeContext.HostComputer == null) {
                statusMessage = "Cannot open files without a host computer.";
                return false;
            }

            DesktopMenuController[] desktopControllers =
                RuntimeContext.HostComputer.GetComponentsInChildren<DesktopMenuController>(true);

            for (int i = 0; i < desktopControllers.Length; i++) {
                DesktopMenuController desktop = desktopControllers[i];
                if (desktop == null) {
                    continue;
                }

                return RuntimeContext.SourceComputerDevice.TryOpenFile(desktop, file, out _, out statusMessage);
            }

            statusMessage = "Desktop is not available.";
            return false;
        }

        public override void Start() {
        }

        public override void Stop() {
            windowController = null;
        }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return null;
        }
    }
}
