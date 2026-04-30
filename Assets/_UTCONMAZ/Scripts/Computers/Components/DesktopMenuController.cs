using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [RequireComponent(typeof(UIDocument))]
    public sealed class DesktopMenuController : ComputerScreen {
        [Tooltip("Shared window shell template used for all desktop app windows.")]
        public VisualTreeAsset appWindowTemplate;

        private readonly List<DesktopWindowRecord> openWindows = new();

        private UIDocument document;
        private bool initialized;
        private int nextWindowOffsetIndex;

        private VisualElement desktopScreen;
        private VisualElement desktopIcons;
        private VisualElement desktopWindowLayer;
        private VisualElement desktopTaskbarApps;

        private Button desktopStartButton;
        private VisualElement desktopStartMenuLayer;
        private VisualElement desktopStartMenu;
        private Label desktopStartMenuUsername;
        private Button desktopStartMenuLogOutButton;
        private Button desktopStartMenuPowerOffButton;

        private VisualElement desktopContextMenuLayer;
        private VisualElement desktopContextMenuShell;
        private VisualElement desktopContextMenuItems;

        private VisualElement elevationOverlay;
        private VisualElement elevationDialog;
        private Label elevationTitleLabel;
        private Label elevationMessageLabel;
        private TextField elevationPasswordField;
        private Button elevationConfirmButton;
        private Button elevationCancelButton;

        private FileEntryState pendingElevatedExecutable;

        private void Update() {
            if (!initialized) {
                return;
            }

            for (int i = 0; i < openWindows.Count; i++) {
                openWindows[i].updater?.Update();
            }
        }

        private void OnEnable() {
            document = GetComponent<UIDocument>();
            document.visualTreeAsset = menuAsset;

            VisualElement root = document.rootVisualElement;

            desktopScreen = root.Q<VisualElement>("desktop-screen");
            desktopIcons = root.Q<VisualElement>("desktop-icons");
            desktopWindowLayer = root.Q<VisualElement>("desktop-window-layer");
            desktopTaskbarApps = root.Q<VisualElement>("desktop-taskbar-apps");

            desktopStartButton = root.Q<Button>("desktop-start-button");
            desktopStartMenuLayer = root.Q<VisualElement>("desktop-start-menu-layer");
            desktopStartMenu = root.Q<VisualElement>("desktop-start-menu");
            desktopStartMenuUsername = root.Q<Label>("desktop-start-menu-username");
            desktopStartMenuLogOutButton = root.Q<Button>("desktop-start-menu-log-out");
            desktopStartMenuPowerOffButton = root.Q<Button>("desktop-start-menu-power-off");

            desktopContextMenuLayer = root.Q<VisualElement>("desktop-context-menu-layer");
            desktopContextMenuShell = root.Q<VisualElement>("desktop-context-menu-shell");
            desktopContextMenuItems = root.Q<VisualElement>("desktop-context-menu-items");

            desktopWindowLayer.pickingMode = PickingMode.Ignore;

            BuildElevationPrompt(root);
            HideElevationPromptImmediate();
            HideContextMenuImmediate();
            HideStartMenuImmediate();
            RegisterCallbacks();

            initialized = true;
            Rebuild();
        }

        private void OnDisable() {
            StopRuntime(true);
        }

        private void StopRuntime(bool stopPrograms) {
            if (!initialized) {
                return;
            }

            UnregisterCallbacks();
            ClearWindows(stopPrograms);
            HideContextMenuImmediate();
            HideStartMenuImmediate();
            HideElevationPromptImmediate();
            initialized = false;
        }

        private void RegisterCallbacks() {
            desktopStartButton.clicked += ToggleStartMenu;
            desktopStartMenuLogOutButton.clicked += LogOut;
            desktopStartMenuPowerOffButton.clicked += ShutdownComputer;

            desktopScreen.RegisterCallback<PointerDownEvent>(OnDesktopPointerDown, TrickleDown.TrickleDown);
            desktopScreen.RegisterCallback<KeyDownEvent>(OnDesktopKeyDown, TrickleDown.TrickleDown);
        }

        private void UnregisterCallbacks() {
            desktopStartButton.clicked -= ToggleStartMenu;
            desktopStartMenuLogOutButton.clicked -= LogOut;
            desktopStartMenuPowerOffButton.clicked -= ShutdownComputer;

            desktopScreen.UnregisterCallback<PointerDownEvent>(OnDesktopPointerDown, TrickleDown.TrickleDown);
            desktopScreen.UnregisterCallback<KeyDownEvent>(OnDesktopKeyDown, TrickleDown.TrickleDown);
        }

        public void Rebuild() {
            BuildDesktopIcons();
            RebuildWindowVisuals();
            RebuildTaskbarButtons();
            RefreshStartMenu();
        }

        private void BuildDesktopIcons() {
            desktopIcons.Clear();

            StorageDeviceState storageDevice = computer.DeviceState.GetPrimaryStorageDeviceOrThrow();
            string desktopPath = ResolveCurrentUserDesktopPath(storageDevice);
            DirectoryEntryState desktopDirectory = storageDevice.GetDirectory(desktopPath);

            if (desktopDirectory == null) {
                Debug.LogError(
                    "DesktopMenuController: Desktop directory '" + desktopPath + "' could not be resolved.",
                    this
                );
                return;
            }

            for (int i = 0; i < desktopDirectory.Files.Count; i++) {
                FileEntryState file = desktopDirectory.Files[i];
                if (file == null || file.File == null) {
                    continue;
                }

                Button button = CreateDesktopIconButton(file);
                button.userData = file;

                FileEntryState capturedFile = file;
                button.clicked += () => OpenDesktopItem(capturedFile);

                desktopIcons.Add(button);
            }

            for (int i = 0; i < desktopDirectory.Directories.Count; i++) {
                DirectoryEntryState directory = desktopDirectory.Directories[i];
                if (directory == null) {
                    continue;
                }

                Button button = CreateDesktopDirectoryButton(directory);

                string directoryPath = desktopPath == "/"
                    ? "/" + directory.Name
                    : desktopPath + "/" + directory.Name;

                button.userData = directoryPath;

                string capturedPath = directoryPath;
                button.clicked += () => OpenDesktopDirectory(capturedPath);

                desktopIcons.Add(button);
            }
        }

        private Button CreateDesktopIconButton(FileEntryState file) {
            Button button = new Button();
            button.name = "desktop-icon-" + file.GetFileName();
            button.AddToClassList("desktop-icon-button");

            string label = file.GetFileName();
            button.text = label;
            button.tooltip = label;

            Texture2D iconTexture = ResolveDesktopEntryIcon(file);
            if (iconTexture != null) {
                button.style.backgroundImage = new StyleBackground(iconTexture);
                button.AddToClassList("desktop-icon-button-with-image");
            }

            return button;
        }

        private Button CreateDesktopDirectoryButton(DirectoryEntryState directory) {
            Button button = new Button();
            button.name = "desktop-directory-" + directory.Name;
            button.AddToClassList("desktop-icon-button");
            button.AddToClassList("desktop-directory-button");
            button.text = directory.Name;
            button.tooltip = directory.Name;
            return button;
        }

        public bool TryLaunchExecutableFromDesktop(
            FileEntryState executable,
            out ProgramInstance instance,
            out string statusMessage
        ) {
            instance = null;
            statusMessage = string.Empty;

            HideContextMenuImmediate();
            HideStartMenuImmediate();

            if (executable == null || executable.File is not ExecutableFile executableFile) {
                Debug.LogError("DesktopMenuController: Cannot launch a null or non-executable file.", this);
                statusMessage = "Invalid executable.";
                return false;
            }

            if (executableFile.requestAdministrator) {
                ShowElevationPrompt(executable);
                statusMessage = "Authorization required for " + executable.GetFileName();
                return true;
            }

            if (!computer.DeviceState.TryLaunchExecutable(executable, computer, out instance)) {
                Debug.LogError("DesktopMenuController: Failed to launch executable '" + executable.Name + "'.", this);
                statusMessage = "Failed to launch " + executable.GetFileName();
                return false;
            }

            CreateWindow(executable, instance);
            statusMessage = "Launched " + executable.GetFileName();
            return true;
        }

        public bool TryLaunchCommandLineExecutable(
            FileEntryState executable,
            out ProgramInstance instance,
            out string statusMessage
        ) {
            instance = null;
            statusMessage = string.Empty;

            if (executable == null || executable.File is not ExecutableFile) {
                statusMessage = "Invalid command-line executable.";
                return false;
            }

            StorageDeviceState systemDevice = computer.DeviceState.GetPrimaryStorageDeviceOrThrow();
            DirectoryEntryState binDirectory = systemDevice.GetDirectory("/bin");
            if (binDirectory == null) {
                statusMessage = "Missing /bin.";
                return false;
            }

            FileEntryState terminalExecutable = binDirectory.GetFile("snail");
            if (terminalExecutable == null || terminalExecutable.File is not ExecutableFile) {
                terminalExecutable = binDirectory.GetFile("terminal");
            }

            if (terminalExecutable == null || terminalExecutable.File is not ExecutableFile) {
                statusMessage = "No terminal program is installed.";
                return false;
            }

            if (!TryLaunchExecutableFromDesktop(terminalExecutable, out instance, out statusMessage)) {
                return false;
            }

            if (instance is not SnailProgramInstance snailInstance) {
                statusMessage = "Terminal launched, but it is not a shell window.";
                return false;
            }

            ShellCommandResult result = snailInstance.ExecuteCommandInWindow(executable.GetFileName());

            statusMessage = result.Success
                ? "Ran " + executable.GetFileName()
                : "Ran " + executable.GetFileName() + " with errors";

            return true;
        }

        private void OpenDesktopItem(FileEntryState file) {
            if (file == null || file.File == null) {
                Debug.LogError("DesktopMenuController: Cannot open a null desktop item.", this);
                return;
            }

            if (!computer.DeviceState.TryOpenFile(this, file, out string statusMessage)) {
                Debug.LogError("DesktopMenuController: " + statusMessage, this);
            }
        }

        private void OpenDesktopDirectory(string path) {
            StorageDeviceState systemDevice = computer.DeviceState.GetPrimaryStorageDeviceOrThrow();
            if (systemDevice.GetDirectory(path) == null) {
                Debug.LogError("DesktopMenuController: Desktop directory '" + path + "' does not exist.", this);
                return;
            }

            DirectoryEntryState binDirectory = systemDevice.GetDirectory("/bin");
            if (binDirectory == null) {
                Debug.LogError("DesktopMenuController: Missing /bin.", this);
                return;
            }

            FileEntryState explorerExecutable = binDirectory.GetFile("explorer");
            if (explorerExecutable == null || explorerExecutable.File is not ExecutableFile) {
                Debug.LogError("DesktopMenuController: No file explorer executable is installed.", this);
                return;
            }

            if (!TryLaunchExecutableFromDesktop(explorerExecutable, out ProgramInstance instance, out string statusMessage)) {
                Debug.LogError("DesktopMenuController: " + statusMessage, this);
                return;
            }

            if (!TryAssignInitialPath(instance, path)) {
                Debug.LogWarning(
                    "DesktopMenuController: Explorer program does not accept an initial path.",
                    this
                );
            }
        }

        private void LaunchExecutable(FileEntryState executable) {
            if (!TryLaunchExecutableFromDesktop(executable, out _, out string statusMessage)) {
                Debug.LogError("DesktopMenuController: " + statusMessage, this);
            }
        }

        private void CreateWindow(FileEntryState executable, ProgramInstance instance) {
            ExecutableFile executableFile = (ExecutableFile)executable.File;

            DesktopWindowRecord record = new DesktopWindowRecord {
                executable = executable,
                executableFile = executableFile,
                instance = instance
            };

            openWindows.Add(record);
            BuildWindowVisual(record);
            RebuildTaskbarButtons();
            FocusWindow(record);
        }

        private void BuildWindowVisual(DesktopWindowRecord record) {
            VisualElement windowShell = appWindowTemplate.CloneTree();
            windowShell.style.width = 360;
            windowShell.style.height = 220;
            windowShell.style.position = Position.Absolute;
            windowShell.style.left = 24 + nextWindowOffsetIndex * 18;
            windowShell.style.top = 24 + nextWindowOffsetIndex * 14;
            windowShell.style.display = DisplayStyle.Flex;
            windowShell.pickingMode = PickingMode.Position;

            nextWindowOffsetIndex++;
            if (nextWindowOffsetIndex > 10) {
                nextWindowOffsetIndex = 0;
            }

            desktopWindowLayer.Add(windowShell);

            VisualElement titleBar = windowShell.Q<VisualElement>("app-window-title-bar");
            VisualElement iconElement = windowShell.Q<VisualElement>("app-window-icon");
            Label titleLabel = windowShell.Q<Label>("app-window-title");
            Button minimizeButton = windowShell.Q<Button>("app-window-minimize");
            Button maximizeButton = windowShell.Q<Button>("app-window-maximize");
            Button closeButton = windowShell.Q<Button>("app-window-close");
            VisualElement contentRoot = windowShell.Q<VisualElement>("app-window-content");

            IProgram program = ProgramRegistry.Resolve(record.executableFile.name);
            titleLabel.text = program != null ? program.DisplayName : record.executable.GetFileName();

            if (record.executableFile.icon != null) {
                iconElement.style.backgroundImage = new StyleBackground(record.executableFile.icon);
            } else {
                iconElement.style.backgroundImage = StyleKeyword.Null;
            }

            IDesktopWindowUpdater updater = null;

            if (record.executableFile.windowContentTemplate != null) {
                VisualElement content = record.executableFile.windowContentTemplate.CloneTree();
                contentRoot.Add(content);
                
                if (record.instance is IDesktopWindowBindable bindable) {
                    bindable.BindDesktopWindow(content);
                }

                if (record.instance is SnailProgramInstance snailInstance && snailInstance.HasWindowController) {
                    updater = snailInstance.WindowController;
                }
            } else {
                Label placeholder = new Label("No window UI has been assigned to this executable yet.");
                placeholder.AddToClassList("app-window-placeholder-label");
                contentRoot.Add(placeholder);
            }

            DesktopAppWindowController dragController = new DesktopAppWindowController();
            dragController.Initialize(windowShell, titleBar, this);

            record.windowShell = windowShell;
            record.contentRoot = contentRoot;
            record.titleLabel = titleLabel;
            record.minimizeButton = minimizeButton;
            record.maximizeButton = maximizeButton;
            record.closeButton = closeButton;
            record.dragController = dragController;
            record.updater = updater;
            record.isMinimized = false;
            record.isMaximized = false;
            record.restoreLeft = GetStyleValue(windowShell.resolvedStyle.left);
            record.restoreTop = GetStyleValue(windowShell.resolvedStyle.top);
            record.restoreWidth = windowShell.resolvedStyle.width;
            record.restoreHeight = windowShell.resolvedStyle.height;

            record.minimizeAction = () => MinimizeWindow(record);
            record.maximizeAction = () => ToggleMaximizeWindow(record);
            record.closeAction = () => CloseWindow(record);
            record.focusAction = () => FocusWindow(record);
            record.taskbarAction = () => OnTaskbarButtonClicked(record);

            if (record.minimizeButton != null) {
                record.minimizeButton.clicked += record.minimizeAction;
            }

            if (record.maximizeButton != null) {
                record.maximizeButton.clicked += record.maximizeAction;
                UpdateMaximizeButtonText(record);
            }

            if (record.closeButton != null) {
                record.closeButton.clicked += record.closeAction;
            }

            windowShell.RegisterCallback<PointerDownEvent>(_ => record.focusAction());

            CreateTaskbarButton(record);
        }

        private void CreateTaskbarButton(DesktopWindowRecord record) {
            Button button = new Button();
            button.text = string.Empty;
            button.tooltip = record.titleLabel != null ? record.titleLabel.text : string.Empty;
            button.AddToClassList("desktop-taskbar-button");

            if (record.executableFile.icon != null) {
                button.style.backgroundImage = new StyleBackground(record.executableFile.icon);
                button.AddToClassList("desktop-taskbar-button-with-image");
            } else if (record.titleLabel != null) {
                button.text = record.titleLabel.text;
            }

            button.clicked += record.taskbarAction;

            record.taskbarButton = button;
            desktopTaskbarApps.Add(button);
        }

        private string ResolveCurrentUserDesktopPath(StorageDeviceState storageDevice) {
            if (storageDevice == null) {
                throw new ArgumentNullException(nameof(storageDevice));
            }

            SessionState activeSession = computer.DeviceState.GetActiveSession();
            UserAccountState activeUser = activeSession != null && activeSession.Active ? activeSession.User : null;

            if (activeUser == null) {
                if (!computer.DeviceState.Security.TryGetAccount("root", out activeUser)) {
                    throw new InvalidOperationException(
                        "DesktopMenuController: Runtime computer device has no root account."
                    );
                }
            }

            string homePath = StorageDeviceState.GetUserHomePath(activeUser);
            string desktopPath = ComputerPath.Combine(homePath, "Desktop");

            if (storageDevice.GetDirectory(homePath) == null && !activeUser.IsRoot) {
                storageDevice.EnsureDefaultHomeLayout(activeUser.Id, activeUser.UserName);
            }

            if (storageDevice.GetDirectory(desktopPath) == null && !activeUser.IsRoot) {
                storageDevice.EnsureDefaultHomeLayout(activeUser.Id, activeUser.UserName);
            }

            return desktopPath;
        }

        private void RebuildWindowVisuals() {
            ClearWindowVisuals();

            for (int i = 0; i < openWindows.Count; i++) {
                BuildWindowVisual(openWindows[i]);
            }
        }

        private void RebuildTaskbarButtons() {
            desktopTaskbarApps.Clear();

            for (int i = 0; i < openWindows.Count; i++) {
                DesktopWindowRecord record = openWindows[i];

                if (record.taskbarButton != null) {
                    record.taskbarButton.RemoveFromHierarchy();
                    record.taskbarButton = null;
                }

                CreateTaskbarButton(record);
            }

            RefreshTaskbarButtonStates();
        }

        private void OnTaskbarButtonClicked(DesktopWindowRecord record) {
            HideContextMenuImmediate();
            HideStartMenuImmediate();

            if (record.isMinimized) {
                RestoreWindow(record);
                FocusWindow(record);
                return;
            }

            if (record.windowShell.style.display == DisplayStyle.None) {
                RestoreWindow(record);
                FocusWindow(record);
                return;
            }

            bool isFocusedVisibleWindow = record.taskbarButton.ClassListContains("desktop-taskbar-button-active");

            if (isFocusedVisibleWindow) {
                MinimizeWindow(record);
                return;
            }

            FocusWindow(record);
        }

        private void MinimizeWindow(DesktopWindowRecord record) {
            if (record.isMinimized) {
                return;
            }

            record.isMinimized = true;
            record.windowShell.style.display = DisplayStyle.None;
            RefreshTaskbarButtonStates();
        }

        private void RestoreWindow(DesktopWindowRecord record) {
            record.isMinimized = false;
            record.windowShell.style.display = DisplayStyle.Flex;
            RefreshTaskbarButtonStates();
        }

        private void ToggleMaximizeWindow(DesktopWindowRecord record) {
            HideStartMenuImmediate();

            if (record.isMinimized) {
                RestoreWindow(record);
            }

            if (record.isMaximized) {
                RestoreWindowFromMaximized(record);
            } else {
                MaximizeWindow(record);
            }

            FocusWindow(record);
        }

        private void MaximizeWindow(DesktopWindowRecord record) {
            record.restoreLeft = GetStyleValue(record.windowShell.resolvedStyle.left);
            record.restoreTop = GetStyleValue(record.windowShell.resolvedStyle.top);
            record.restoreWidth = record.windowShell.resolvedStyle.width;
            record.restoreHeight = record.windowShell.resolvedStyle.height;

            float width = desktopWindowLayer.resolvedStyle.width;
            float height = desktopWindowLayer.resolvedStyle.height;

            if (float.IsNaN(width) || float.IsInfinity(width) || width <= 0f) {
                width = 854f;
            }

            if (float.IsNaN(height) || float.IsInfinity(height) || height <= 0f) {
                height = 480f;
            }

            record.windowShell.style.left = 0f;
            record.windowShell.style.top = 0f;
            record.windowShell.style.width = width;
            record.windowShell.style.height = height;

            record.isMaximized = true;
            UpdateMaximizeButtonText(record);
        }

        private void RestoreWindowFromMaximized(DesktopWindowRecord record) {
            record.windowShell.style.left = record.restoreLeft;
            record.windowShell.style.top = record.restoreTop;
            record.windowShell.style.width = record.restoreWidth;
            record.windowShell.style.height = record.restoreHeight;

            record.isMaximized = false;
            UpdateMaximizeButtonText(record);
        }

        private void UpdateMaximizeButtonText(DesktopWindowRecord record) {
            if (record.maximizeButton == null) {
                return;
            }

            record.maximizeButton.text = record.isMaximized ? "❐" : "□";
        }

        public void FocusWindow(VisualElement windowShell) {
            for (int i = 0; i < openWindows.Count; i++) {
                if (openWindows[i].windowShell == windowShell) {
                    FocusWindow(openWindows[i]);
                    return;
                }
            }
        }

        private void FocusWindow(DesktopWindowRecord record) {
            if (record.isMinimized) {
                RestoreWindow(record);
            }

            HideContextMenuImmediate();
            HideStartMenuImmediate();

            record.windowShell.style.display = DisplayStyle.Flex;
            record.windowShell.BringToFront();

            for (int i = 0; i < openWindows.Count; i++) {
                if (openWindows[i].taskbarButton != null) {
                    openWindows[i].taskbarButton.RemoveFromClassList("desktop-taskbar-button-active");
                }
            }

            if (record.taskbarButton != null) {
                record.taskbarButton.AddToClassList("desktop-taskbar-button-active");
            }
        }

        private void RefreshTaskbarButtonStates() {
            for (int i = 0; i < openWindows.Count; i++) {
                if (openWindows[i].taskbarButton != null) {
                    openWindows[i].taskbarButton.RemoveFromClassList("desktop-taskbar-button-active");
                }
            }

            for (int i = openWindows.Count - 1; i >= 0; i--) {
                DesktopWindowRecord record = openWindows[i];

                if (record.isMinimized) {
                    continue;
                }

                if (record.windowShell.style.display == DisplayStyle.None) {
                    continue;
                }

                if (record.taskbarButton != null) {
                    record.taskbarButton.AddToClassList("desktop-taskbar-button-active");
                }

                return;
            }
        }

        private void CloseWindow(DesktopWindowRecord record) {
            if (record.minimizeButton != null) {
                record.minimizeButton.clicked -= record.minimizeAction;
            }

            if (record.maximizeButton != null) {
                record.maximizeButton.clicked -= record.maximizeAction;
            }

            if (record.closeButton != null) {
                record.closeButton.clicked -= record.closeAction;
            }

            if (record.taskbarButton != null) {
                record.taskbarButton.clicked -= record.taskbarAction;
                record.taskbarButton.RemoveFromHierarchy();
            }

            if (record.windowShell != null) {
                record.windowShell.RemoveFromHierarchy();
            }

            computer.DeviceState.StopProgram(record.instance);
            openWindows.Remove(record);
            HideContextMenuImmediate();
            RefreshTaskbarButtonStates();
        }

        private void ToggleStartMenu() {
            HideContextMenuImmediate();

            if (desktopStartMenuLayer.style.display == DisplayStyle.Flex) {
                HideStartMenuImmediate();
                return;
            }

            RefreshStartMenu();
            desktopStartMenuLayer.style.display = DisplayStyle.Flex;
            desktopStartMenuLayer.pickingMode = PickingMode.Position;
        }

        private void RefreshStartMenu() {
            string username = "USER";
            SessionState activeSession = computer.DeviceState.GetActiveSession();

            if (activeSession != null &&
                activeSession.Active &&
                activeSession.User != null &&
                !string.IsNullOrWhiteSpace(activeSession.User.UserName)) {
                username = activeSession.User.UserName;
            }

            desktopStartMenuUsername.text = username;
        }

        private void HideStartMenuImmediate() {
            if (desktopStartMenuLayer == null) {
                return;
            }

            desktopStartMenuLayer.style.display = DisplayStyle.None;
            desktopStartMenuLayer.pickingMode = PickingMode.Ignore;
        }

        private void LogOut() {
            HideStartMenuImmediate();
            HideContextMenuImmediate();
            computer.OnLoginCancelled();
            enabled = false;
        }

        private void ShutdownComputer() {
            HideStartMenuImmediate();
            HideContextMenuImmediate();
            computer.PowerOff();
            enabled = false;
        }

        private void OpenFileExplorer() {
            HideContextMenuImmediate();
            HideStartMenuImmediate();

            StorageDeviceState systemDevice = computer.DeviceState.GetPrimaryStorageDeviceOrThrow();
            DirectoryEntryState binDirectory = systemDevice.GetDirectory("/bin");
            if (binDirectory == null) {
                Debug.LogError("DesktopMenuController: Missing /bin.", this);
                return;
            }

            FileEntryState fileExplorer = binDirectory.GetFile("fileexplorer");
            if (fileExplorer == null || fileExplorer.File is not ExecutableFile) {
                Debug.LogError("DesktopMenuController: Missing explorer executable.", this);
                return;
            }

            LaunchExecutable(fileExplorer);
        }

        private void CloseAllWindows() {
            for (int i = openWindows.Count - 1; i >= 0; i--) {
                CloseWindow(openWindows[i]);
            }
        }

        private void OnDesktopPointerDown(PointerDownEvent evt) {
            VisualElement targetElement = evt.target as VisualElement;

            if (elevationOverlay.style.display == DisplayStyle.Flex) {
                bool clickedDialog = targetElement != null && elevationDialog.Contains(targetElement);

                if (!clickedDialog && evt.button == 0) {
                    HideElevationPromptImmediate();
                }

                return;
            }

            if (evt.button == 1) {
                HideStartMenuImmediate();
                OpenContextMenu(evt);
                evt.StopImmediatePropagation();
                return;
            }

            if (desktopContextMenuLayer.style.display == DisplayStyle.Flex) {
                if (targetElement == null || !desktopContextMenuShell.Contains(targetElement)) {
                    HideContextMenuImmediate();
                }
            }

            if (desktopStartMenuLayer.style.display == DisplayStyle.Flex) {
                bool clickedStartButton = targetElement == desktopStartButton ||
                                          (targetElement != null && desktopStartButton.Contains(targetElement));
                bool clickedStartMenu = targetElement != null && desktopStartMenu.Contains(targetElement);

                if (!clickedStartButton && !clickedStartMenu) {
                    HideStartMenuImmediate();
                }
            }
        }

        private void OpenContextMenu(PointerDownEvent evt) {
            VisualElement targetElement = evt.target as VisualElement;
            Vector2 menuPosition = desktopContextMenuLayer.WorldToLocal(evt.position);
            List<DesktopContextAction> actions = new();

            if (TryBuildTextFieldContextMenu(targetElement, actions)) {
                ShowContextMenu(menuPosition, actions);
                return;
            }

            DesktopWindowRecord record = FindWindowRecordForElement(targetElement);

            if (record != null) {
                if (record.isMinimized) {
                    actions.Add(new DesktopContextAction {
                        label = "Restore",
                        action = () => {
                            RestoreWindow(record);
                            FocusWindow(record);
                        }
                    });
                } else {
                    actions.Add(new DesktopContextAction {
                        label = "Minimize",
                        action = () => MinimizeWindow(record)
                    });
                }

                actions.Add(new DesktopContextAction {
                    label = record.isMaximized ? "Restore Size" : "Maximize",
                    action = () => ToggleMaximizeWindow(record)
                });

                actions.Add(new DesktopContextAction {
                    label = "Close",
                    action = () => CloseWindow(record)
                });

                ShowContextMenu(menuPosition, actions);
                return;
            }

            FileEntryState desktopExecutable = FindDesktopExecutableForElement(targetElement);
            if (desktopExecutable != null && desktopExecutable.File is ExecutableFile) {
                FileEntryState capturedExecutable = desktopExecutable;

                actions.Add(new DesktopContextAction {
                    label = "Open",
                    action = () => LaunchExecutable(capturedExecutable)
                });

                actions.Add(new DesktopContextAction {
                    label = "Run as Administrator",
                    action = () => ShowElevationPrompt(capturedExecutable)
                });

                ShowContextMenu(menuPosition, actions);
                return;
            }

            actions.Add(new DesktopContextAction {
                label = "Open Files",
                action = OpenFileExplorer
            });

            if (openWindows.Count > 0) {
                actions.Add(new DesktopContextAction {
                    label = "Close All Windows",
                    action = CloseAllWindows
                });
            }

            ShowContextMenu(menuPosition, actions);
        }

        private bool TryBuildTextFieldContextMenu(VisualElement targetElement, List<DesktopContextAction> actions) {
            TextField textField = FindAncestor<TextField>(targetElement);

            if (textField == null) {
                return false;
            }

            bool isPasswordField = textField.isPasswordField;
            string selectedText = GetSelectedText(textField);
            bool hasSelection = !string.IsNullOrEmpty(selectedText);
            string clipboardText = GUIUtility.systemCopyBuffer ?? string.Empty;

            actions.Add(new DesktopContextAction {
                label = "Copy",
                enabled = hasSelection && !isPasswordField,
                action = () => CopySelectedText(textField)
            });

            actions.Add(new DesktopContextAction {
                label = "Cut",
                enabled = hasSelection && !isPasswordField,
                action = () => CutSelectedText(textField)
            });

            actions.Add(new DesktopContextAction {
                label = "Paste",
                enabled = !string.IsNullOrEmpty(clipboardText),
                action = () => PasteClipboardText(textField)
            });

            actions.Add(new DesktopContextAction {
                label = "Select All",
                enabled = !string.IsNullOrEmpty(textField.value),
                action = () => {
                    textField.Focus();
                    textField.SelectAll();
                }
            });

            return true;
        }

        private void ShowContextMenu(Vector2 localPosition, List<DesktopContextAction> actions) {
            HideStartMenuImmediate();
            desktopContextMenuItems.Clear();

            for (int i = 0; i < actions.Count; i++) {
                DesktopContextAction action = actions[i];
                Button button = new Button();

                button.text = action.label;
                button.AddToClassList("desktop-context-menu-button");

                if (!action.enabled) {
                    button.SetEnabled(false);
                    button.AddToClassList("desktop-context-menu-button-disabled");
                } else {
                    Action capturedAction = action.action;
                    button.clicked += () => {
                        HideContextMenuImmediate();
                        capturedAction();
                    };
                }

                desktopContextMenuItems.Add(button);
            }

            if (desktopContextMenuItems.childCount == 0) {
                Button button = new Button();
                button.text = "(No actions)";
                button.SetEnabled(false);
                button.AddToClassList("desktop-context-menu-button");
                button.AddToClassList("desktop-context-menu-button-disabled");
                desktopContextMenuItems.Add(button);
            }
            
            desktopContextMenuShell.style.left = localPosition.x;
            desktopContextMenuShell.style.top = localPosition.y;
            desktopContextMenuLayer.style.display = DisplayStyle.Flex;
            desktopContextMenuLayer.pickingMode = PickingMode.Position;

            desktopContextMenuShell.schedule.Execute(() => {
                ClampContextMenuToDesktop(localPosition);
            });
        }

        private void ClampContextMenuToDesktop(Vector2 position) {
            float menuWidth = desktopContextMenuShell.resolvedStyle.width;
            float menuHeight = desktopContextMenuShell.resolvedStyle.height;
            float layerWidth = desktopContextMenuLayer.resolvedStyle.width;
            float layerHeight = desktopContextMenuLayer.resolvedStyle.height;

            float left = position.x;
            float top = position.y;

            if (!float.IsNaN(menuWidth) && !float.IsInfinity(menuWidth) && !float.IsNaN(layerWidth) &&
                !float.IsInfinity(layerWidth) && layerWidth > 0f) {
                float maxLeft = Mathf.Max(0f, layerWidth - menuWidth);
                left = Mathf.Clamp(left, 0f, maxLeft);
            }

            if (!float.IsNaN(menuHeight) && !float.IsInfinity(menuHeight) && !float.IsNaN(layerHeight) &&
                !float.IsInfinity(layerHeight) && layerHeight > 0f) {
                float maxTop = Mathf.Max(0f, layerHeight - menuHeight);
                top = Mathf.Clamp(top, 0f, maxTop);
            }

            desktopContextMenuShell.style.left = left;
            desktopContextMenuShell.style.top = top;
        }

        private void HideContextMenuImmediate() {
            if (desktopContextMenuLayer == null || desktopContextMenuShell == null || desktopContextMenuItems == null) {
                return;
            }

            desktopContextMenuItems.Clear();
            desktopContextMenuLayer.style.display = DisplayStyle.None;
            desktopContextMenuLayer.pickingMode = PickingMode.Ignore;
            desktopContextMenuShell.style.left = 0f;
            desktopContextMenuShell.style.top = 0f;
        }

        private DesktopWindowRecord FindWindowRecordForElement(VisualElement element) {
            for (int i = 0; i < openWindows.Count; i++) {
                DesktopWindowRecord record = openWindows[i];

                if (record.windowShell != null && (element == record.windowShell || record.windowShell.Contains(element))) {
                    return record;
                }

                if (record.taskbarButton != null && (element == record.taskbarButton || record.taskbarButton.Contains(element))) {
                    return record;
                }
            }

            return null;
        }

        private static T FindAncestor<T>(VisualElement element) where T : VisualElement {
            VisualElement current = element;

            while (current != null) {
                if (current is T typedElement) {
                    return typedElement;
                }

                current = current.parent;
            }

            return null;
        }

        private static string GetSelectedText(TextField textField) {
            if (textField == null || string.IsNullOrEmpty(textField.value)) {
                return string.Empty;
            }

            int start = Mathf.Min(textField.cursorIndex, textField.selectIndex);
            int end = Mathf.Max(textField.cursorIndex, textField.selectIndex);

            if (start == end || start < 0 || end > textField.value.Length) {
                return string.Empty;
            }

            return textField.value.Substring(start, end - start);
        }

        private static void CopySelectedText(TextField textField) {
            string selectedText = GetSelectedText(textField);

            if (string.IsNullOrEmpty(selectedText)) {
                return;
            }

            GUIUtility.systemCopyBuffer = selectedText;
            textField.Focus();
        }

        private static void CutSelectedText(TextField textField) {
            string selectedText = GetSelectedText(textField);

            if (string.IsNullOrEmpty(selectedText)) {
                return;
            }

            int start = Mathf.Min(textField.cursorIndex, textField.selectIndex);
            int end = Mathf.Max(textField.cursorIndex, textField.selectIndex);

            GUIUtility.systemCopyBuffer = selectedText;
            textField.value = textField.value.Remove(start, end - start);
            textField.Focus();
            textField.SelectRange(start, start);
        }

        private static void PasteClipboardText(TextField textField) {
            string clipboardText = GUIUtility.systemCopyBuffer ?? string.Empty;

            if (clipboardText.Length == 0) {
                return;
            }

            string currentValue = textField.value ?? string.Empty;
            int start = Mathf.Min(textField.cursorIndex, textField.selectIndex);
            int end = Mathf.Max(textField.cursorIndex, textField.selectIndex);

            string updatedValue = currentValue.Substring(0, start) + clipboardText + currentValue.Substring(end);
            int caretIndex = start + clipboardText.Length;

            textField.value = updatedValue;
            textField.Focus();
            textField.SelectRange(caretIndex, caretIndex);
        }

        private void ClearWindowVisuals() {
            for (int i = 0; i < openWindows.Count; i++) {
                DesktopWindowRecord record = openWindows[i];

                if (record.minimizeButton != null) {
                    record.minimizeButton.clicked -= record.minimizeAction;
                }

                if (record.maximizeButton != null) {
                    record.maximizeButton.clicked -= record.maximizeAction;
                }

                if (record.closeButton != null) {
                    record.closeButton.clicked -= record.closeAction;
                }

                if (record.taskbarButton != null) {
                    record.taskbarButton.clicked -= record.taskbarAction;
                    record.taskbarButton.RemoveFromHierarchy();
                }

                if (record.windowShell != null) {
                    record.windowShell.RemoveFromHierarchy();
                }

                record.windowShell = null;
                record.contentRoot = null;
                record.titleLabel = null;
                record.minimizeButton = null;
                record.maximizeButton = null;
                record.closeButton = null;
                record.taskbarButton = null;
                record.minimizeAction = null;
                record.maximizeAction = null;
                record.closeAction = null;
                record.taskbarAction = null;
                record.focusAction = null;
                record.dragController = null;
                record.updater = null;
            }
        }

        private void ClearWindows(bool stopPrograms) {
            for (int i = openWindows.Count - 1; i >= 0; i--) {
                DesktopWindowRecord record = openWindows[i];

                if (record.minimizeButton != null) {
                    record.minimizeButton.clicked -= record.minimizeAction;
                }

                if (record.maximizeButton != null) {
                    record.maximizeButton.clicked -= record.maximizeAction;
                }

                if (record.closeButton != null) {
                    record.closeButton.clicked -= record.closeAction;
                }

                if (record.taskbarButton != null) {
                    record.taskbarButton.clicked -= record.taskbarAction;
                    record.taskbarButton.RemoveFromHierarchy();
                }

                if (record.windowShell != null) {
                    record.windowShell.RemoveFromHierarchy();
                }

                if (stopPrograms) {
                    computer.DeviceState.StopProgram(record.instance);
                }
            }

            openWindows.Clear();
        }

        private static float GetStyleValue(float value) {
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
        }

        private void BuildElevationPrompt(VisualElement root) {
            elevationOverlay = new VisualElement();
            elevationOverlay.name = "desktop-elevation-overlay";
            elevationOverlay.style.position = Position.Absolute;
            elevationOverlay.style.left = 0f;
            elevationOverlay.style.top = 0f;
            elevationOverlay.style.right = 0f;
            elevationOverlay.style.bottom = 0f;
            elevationOverlay.style.display = DisplayStyle.None;
            elevationOverlay.style.alignItems = Align.Center;
            elevationOverlay.style.justifyContent = Justify.Center;
            elevationOverlay.style.backgroundColor = new Color(0f, 0f, 0f, 0.7f);
            elevationOverlay.pickingMode = PickingMode.Position;

            elevationDialog = new VisualElement();
            elevationDialog.name = "desktop-elevation-dialog";
            elevationDialog.style.width = 320f;
            elevationDialog.style.minHeight = 0f;
            elevationDialog.style.paddingLeft = 10f;
            elevationDialog.style.paddingRight = 10f;
            elevationDialog.style.paddingTop = 10f;
            elevationDialog.style.paddingBottom = 10f;
            elevationDialog.style.backgroundColor = new Color(0.08f, 0.08f, 0.09f, 1f);
            elevationDialog.style.borderTopWidth = 1f;
            elevationDialog.style.borderRightWidth = 1f;
            elevationDialog.style.borderBottomWidth = 1f;
            elevationDialog.style.borderLeftWidth = 1f;
            elevationDialog.style.borderTopColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            elevationDialog.style.borderRightColor = new Color(0.25f, 0.25f, 0.25f, 1f);
            elevationDialog.style.borderBottomColor = new Color(0.18f, 0.18f, 0.18f, 1f);
            elevationDialog.style.borderLeftColor = new Color(0.8f, 0.8f, 0.8f, 1f);

            elevationTitleLabel = new Label("Administrator Access Required");
            elevationTitleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            elevationTitleLabel.style.color = new Color(1f, 0.92f, 0.25f, 1f);
            elevationTitleLabel.style.whiteSpace = WhiteSpace.Normal;

            elevationMessageLabel = new Label();
            elevationMessageLabel.style.color = new Color(0.9f, 0.9f, 0.9f, 1f);
            elevationMessageLabel.style.whiteSpace = WhiteSpace.Normal;

            elevationPasswordField = new TextField("Password");
            elevationPasswordField.isPasswordField = true;
            elevationPasswordField.multiline = false;

            VisualElement buttonRow = new VisualElement();
            buttonRow.style.flexDirection = FlexDirection.Row;
            buttonRow.style.justifyContent = Justify.FlexEnd;

            elevationConfirmButton = new Button(ConfirmElevationPrompt) {
                text = "Authorize"
            };

            elevationCancelButton = new Button(HideElevationPromptImmediate) {
                text = "Cancel"
            };

            buttonRow.Add(elevationCancelButton);
            buttonRow.Add(elevationConfirmButton);

            elevationDialog.Add(elevationTitleLabel);
            elevationDialog.Add(elevationMessageLabel);
            elevationDialog.Add(elevationPasswordField);
            elevationDialog.Add(buttonRow);
            elevationOverlay.Add(elevationDialog);
            root.Add(elevationOverlay);
        }

        private void ShowElevationPrompt(FileEntryState executable) {
            if (executable == null || executable.File is not ExecutableFile) {
                Debug.LogError(
                    "DesktopMenuController: Cannot show elevation prompt for a null or non-executable file.",
                    this
                );
                return;
            }

            HideContextMenuImmediate();
            HideStartMenuImmediate();

            pendingElevatedExecutable = executable;

            elevationMessageLabel.text =
                "ADA OS wants permission to run:\n\n" +
                executable.Name +
                "\n\n" +
                "Enter your account password to run this program with administrator privileges.";

            elevationPasswordField.value = string.Empty;
            elevationOverlay.style.display = DisplayStyle.Flex;
            elevationOverlay.BringToFront();
            elevationPasswordField.Focus();
            elevationPasswordField.SelectAll();
        }

        private void HideElevationPromptImmediate() {
            pendingElevatedExecutable = null;

            if (elevationPasswordField != null) {
                elevationPasswordField.value = string.Empty;
            }

            if (elevationOverlay != null) {
                elevationOverlay.style.display = DisplayStyle.None;
            }
        }

        private void ConfirmElevationPrompt() {
            if (pendingElevatedExecutable == null || pendingElevatedExecutable.File is not ExecutableFile) {
                HideElevationPromptImmediate();
                return;
            }

            string password = elevationPasswordField.value ?? string.Empty;
            SessionState activeSession = computer.DeviceState.GetActiveSession();

            if (activeSession == null || activeSession.User == null || string.IsNullOrWhiteSpace(activeSession.User.UserName)) {
                Debug.LogError(
                    "DesktopMenuController: Cannot elevate launch because there is no active user session.",
                    this
                );
                HideElevationPromptImmediate();
                return;
            }

            ComputerDeviceState localDeviceState = computer.DeviceState;
            string userName = activeSession.User.UserName;

            try {
                localDeviceState.Security.VerifyCredentials(userName, password, SessionOrigin.Local);

                if (!localDeviceState.Security.TryGetAccount("root", out UserAccountState rootAccount)) {
                    throw new InvalidOperationException("DesktopMenuController: Computer device has no root account.");
                }

                SessionState elevatedSession = localDeviceState.Security.CreateSessionForAccount(rootAccount, SessionOrigin.Local, -1);
                SecurityContext elevatedContext = elevatedSession.CreateSecurityContext();
                elevatedContext.SetElevated(true);

                if (!localDeviceState.TryLaunchExecutable(pendingElevatedExecutable, elevatedContext, computer, out ProgramInstance instance)) {
                    Debug.LogError(
                        "DesktopMenuController: Failed to launch elevated executable '" +
                        pendingElevatedExecutable.Name +
                        "'.",
                        this
                    );
                    return;
                }

                FileEntryState launchedExecutable = pendingElevatedExecutable;
                HideElevationPromptImmediate();
                CreateWindow(launchedExecutable, instance);
            } catch (Exception exception) {
                Debug.LogWarning(
                    "DesktopMenuController: Elevated launch failed for '" +
                    pendingElevatedExecutable.Name +
                    "'. " +
                    exception.Message,
                    this
                );

                elevationPasswordField.Focus();
                elevationPasswordField.SelectAll();
            }
        }

        private FileEntryState FindDesktopExecutableForElement(VisualElement element) {
            if (element == null) {
                return null;
            }

            for (int i = 0; i < desktopIcons.childCount; i++) {
                VisualElement icon = desktopIcons[i];

                if (element != icon && !icon.Contains(element)) {
                    continue;
                }

                if (icon.userData is FileEntryState file && file.File is ExecutableFile) {
                    return file;
                }

                return null;
            }

            return null;
        }

        private void OnDesktopKeyDown(KeyDownEvent evt) {
            if (evt.keyCode != KeyCode.Escape) {
                return;
            }

            bool handled = false;

            if (elevationOverlay.style.display == DisplayStyle.Flex) {
                HideElevationPromptImmediate();
                handled = true;
            }

            if (desktopContextMenuLayer.style.display == DisplayStyle.Flex) {
                HideContextMenuImmediate();
                handled = true;
            }

            if (desktopStartMenuLayer.style.display == DisplayStyle.Flex) {
                HideStartMenuImmediate();
                handled = true;
            }

            if (handled) {
                evt.StopImmediatePropagation();
            }
        }

        private static bool TryAssignInitialPath(ProgramInstance instance, string path) {
            if (instance == null || string.IsNullOrWhiteSpace(path)) {
                return false;
            }

            Type instanceType = instance.GetType();

            PropertyInfo property = instanceType.GetProperty(
                "InitialPath",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
            );

            if (property != null && property.PropertyType == typeof(string)) {
                MethodInfo setMethod = property.GetSetMethod(true);
                if (setMethod != null) {
                    setMethod.Invoke(instance, new object[] { path });
                    return true;
                }
            }

            FieldInfo field = instanceType.GetField(
                "initialPath",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
            );

            if (field != null && field.FieldType == typeof(string)) {
                field.SetValue(instance, path);
                return true;
            }

            MethodInfo explicitSetter = instanceType.GetMethod(
                "SetInitialPath",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new[] { typeof(string) },
                null
            );

            if (explicitSetter != null) {
                explicitSetter.Invoke(instance, new object[] { path });
                return true;
            }

            return false;
        }
        
        private Texture2D ResolveDesktopEntryIcon(FileEntryState file) {
            if (file == null || file.File == null) {
                return null;
            }

            if (file.File is ExecutableFile executableFile) {
                return executableFile.icon;
            }

            if (file.File is ShortcutFile shortcutFile) {
                if (string.IsNullOrWhiteSpace(shortcutFile.executablePath)) {
                    return null;
                }

                StorageDeviceState storageDevice = computer.DeviceState.GetPrimaryStorageDeviceOrThrow();
                FileEntryState targetFile = storageDevice.GetFile(ComputerPath.Normalize(shortcutFile.executablePath));

                if (targetFile != null && targetFile.File is ExecutableFile targetExecutableFile) {
                    return targetExecutableFile.icon;
                }
            }

            return null;
        }

        private sealed class DesktopWindowRecord {
            public Action closeAction;
            public Button closeButton;
            public VisualElement contentRoot;
            public DesktopAppWindowController dragController;
            public FileEntryState executable;
            public ExecutableFile executableFile;
            public Action focusAction;
            public ProgramInstance instance;
            public bool isMaximized;
            public bool isMinimized;
            public Action maximizeAction;
            public Button maximizeButton;
            public Action minimizeAction;
            public Button minimizeButton;
            public float restoreHeight;
            public float restoreLeft;
            public float restoreTop;
            public float restoreWidth;
            public Action taskbarAction;
            public Button taskbarButton;
            public Label titleLabel;
            public IDesktopWindowUpdater updater;
            public VisualElement windowShell;
        }

        private sealed class DesktopContextAction {
            public Action action;
            public bool enabled = true;
            public string label;
        }
        
        public bool TryRestoreDraggedMaximizedWindow(
            VisualElement windowShell,
            float left,
            float top,
            float width,
            float height
        ) {
            if (windowShell == null) {
                return false;
            }

            for (int i = 0; i < openWindows.Count; i++) {
                DesktopWindowRecord record = openWindows[i];

                if (record.windowShell != windowShell) {
                    continue;
                }

                record.windowShell.style.left = left;
                record.windowShell.style.top = top;
                record.windowShell.style.width = width;
                record.windowShell.style.height = height;

                record.restoreLeft = left;
                record.restoreTop = top;
                record.restoreWidth = width;
                record.restoreHeight = height;

                record.isMaximized = false;
                UpdateMaximizeButtonText(record);
                return true;
            }

            return false;
        }
    }
}
