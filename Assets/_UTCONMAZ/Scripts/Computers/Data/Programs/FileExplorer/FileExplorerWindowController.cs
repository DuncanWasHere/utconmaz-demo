using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    public sealed partial class FileExplorerWindowController {
        private enum FileExplorerViewMode {
            Icons,
            Details
        }

        private enum FileExplorerSortMode {
            Name,
            Type,
            Size
        }

        [Serializable]
        private sealed class FileExplorerConfigData {
            [Tooltip("Bookmarked paths shown in the sidebar.")]
            public List<string> bookmarks = new();

            [Tooltip("Current explorer view mode.")]
            public string viewMode = "Icons";

            [Tooltip("Current icon tile size in pixels.")]
            public int iconSize = 56;

            [Tooltip("Current sort mode.")]
            public string sortMode = "Name";

            [Tooltip("Whether current sort is descending.")]
            public bool descending;
        }

        private sealed class SidebarLocation {
            public SidebarLocation(string label, string path, bool removableBookmark = false) {
                Label = label;
                Path = path;
                RemovableBookmark = removableBookmark;
            }

            public string Label { get; }
            public string Path { get; }
            public bool RemovableBookmark { get; }
        }

        private sealed class ExplorerEntry {
            public string Name;
            public string FullPath;
            public bool Directory;
            public DirectoryEntryState DirectoryEntry;
            public FileEntryState FileEntry;
        }

        private FileExplorerProgramInstance _program;

        private VisualElement root;
        private Button backButton;
        private Button forwardButton;
        private Button upButton;
        private TextField pathField;
        private TextField searchField;
        private Button goButton;
        private Button viewToggleButton;
        private Button zoomOutButton;
        private Button zoomInButton;
        private Button bookmarkButton;

        private VisualElement sidebarList;
        private VisualElement headerRow;
        private Button headerNameButton;
        private Button headerTypeButton;
        private Button headerSizeButton;

        private ScrollView itemListScroll;
        private VisualElement itemList;
        private Label statusLabel;

        private readonly List<string> history = new();
        private readonly List<ExplorerEntry> visibleEntries = new();
        private int historyIndex = -1;
        private string currentPath = "/";
        private string searchQuery = string.Empty;

        private FileExplorerConfigData config = new FileExplorerConfigData();
        private FileExplorerViewMode viewMode = FileExplorerViewMode.Icons;
        private FileExplorerSortMode sortMode = FileExplorerSortMode.Name;
        private bool sortDescending;
        private int iconSize = 56;

        public void Initialize(VisualElement rootElement, FileExplorerProgramInstance programInstance) {
            root = rootElement ?? throw new ArgumentNullException(nameof(rootElement));
            _program = programInstance ?? throw new ArgumentNullException(nameof(programInstance));

            backButton = root.Q<Button>("file-explorer-back-button");
            forwardButton = root.Q<Button>("file-explorer-forward-button");
            upButton = root.Q<Button>("file-explorer-up-button");
            pathField = root.Q<TextField>("file-explorer-path-field");
            searchField = root.Q<TextField>("file-explorer-search-field");
            goButton = root.Q<Button>("file-explorer-go-button");
            viewToggleButton = root.Q<Button>("file-explorer-view-toggle-button");
            zoomOutButton = root.Q<Button>("file-explorer-zoom-out-button");
            zoomInButton = root.Q<Button>("file-explorer-zoom-in-button");
            bookmarkButton = root.Q<Button>("file-explorer-bookmark-button");

            sidebarList = root.Q<VisualElement>("file-explorer-sidebar-list");
            headerRow = root.Q<VisualElement>("file-explorer-header-row");
            headerNameButton = root.Q<Button>("file-explorer-header-name");
            headerTypeButton = root.Q<Button>("file-explorer-header-type");
            headerSizeButton = root.Q<Button>("file-explorer-header-size");

            itemListScroll = root.Q<ScrollView>("file-explorer-item-list-scroll");
            itemList = root.Q<VisualElement>("file-explorer-item-list");
            statusLabel = root.Q<Label>("file-explorer-status-label");

            if (backButton == null ||
                forwardButton == null ||
                upButton == null ||
                pathField == null ||
                searchField == null ||
                goButton == null ||
                viewToggleButton == null ||
                zoomOutButton == null ||
                zoomInButton == null ||
                bookmarkButton == null ||
                sidebarList == null ||
                headerRow == null ||
                headerNameButton == null ||
                headerTypeButton == null ||
                headerSizeButton == null ||
                itemListScroll == null ||
                itemList == null ||
                statusLabel == null) {
                Debug.LogError("FileExplorerWindowController: Window UXML is missing required elements.");
                throw new InvalidOperationException("File Explorer window UXML is missing required elements.");
            }

            LoadConfig();
            ApplyConfig();

            backButton.clicked += NavigateBack;
            forwardButton.clicked += NavigateForward;
            upButton.clicked += NavigateUp;
            goButton.clicked += NavigateFromPathField;
            viewToggleButton.clicked += ToggleViewMode;
            zoomOutButton.clicked += ZoomOut;
            zoomInButton.clicked += ZoomIn;
            bookmarkButton.clicked += ToggleBookmarkForCurrentPath;

            headerNameButton.clicked += () => SetSortMode(FileExplorerSortMode.Name);
            headerTypeButton.clicked += () => SetSortMode(FileExplorerSortMode.Type);
            headerSizeButton.clicked += () => SetSortMode(FileExplorerSortMode.Size);

            pathField.RegisterCallback<KeyDownEvent>(OnPathFieldKeyDown, TrickleDown.TrickleDown);
            searchField.RegisterValueChangedCallback(OnSearchChanged);
            itemList.RegisterCallback<PointerDownEvent>(OnItemListPointerDown, TrickleDown.TrickleDown);

            InitializeSelectionInput();

            BuildSidebar();
            RefreshChrome();

            string startPath = !string.IsNullOrWhiteSpace(_program.InitialPath)
                ? _program.InitialPath
                : GetDefaultStartPath();

            OpenPath(startPath, true);
        }

        private void OnPathFieldKeyDown(KeyDownEvent evt) {
            if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) {
                return;
            }

            evt.StopImmediatePropagation();
            evt.StopPropagation();
            pathField.focusController?.IgnoreEvent(evt);

            pathField.Blur();
            pathField.schedule.Execute(NavigateFromPathField);
        }

        private void OnSearchChanged(ChangeEvent<string> evt) {
            searchQuery = evt.newValue ?? string.Empty;
            OpenPath(currentPath, false);
        }

        private void OnItemListPointerDown(PointerDownEvent evt) {
            if (evt.button != 0) {
                return;
            }

            VisualElement clickedElement = evt.target as VisualElement;
            if (clickedElement == null) {
                return;
            }

            if (!itemList.Contains(clickedElement) && clickedElement != itemList) {
                return;
            }

            VisualElement entryElement = FindEntryElement(clickedElement);
            if (entryElement == null) {
                ClearSelection();
            }
        }

        private void NavigateFromPathField() {
            OpenPath(pathField.value, true);
        }

        private void NavigateBack() {
            if (historyIndex <= 0) {
                return;
            }

            historyIndex--;
            OpenPath(history[historyIndex], false);
        }

        private void NavigateForward() {
            if (historyIndex < 0 || historyIndex >= history.Count - 1) {
                return;
            }

            historyIndex++;
            OpenPath(history[historyIndex], false);
        }

        private void NavigateUp() {
            if (currentPath == "/") {
                return;
            }

            OpenPath(ComputerPath.GetParent(currentPath), true);
        }

        private void ToggleViewMode() {
            viewMode = viewMode == FileExplorerViewMode.Icons
                ? FileExplorerViewMode.Details
                : FileExplorerViewMode.Icons;

            SaveConfig();
            RefreshChrome();
            OpenPath(currentPath, false);
        }

        private void ZoomOut() {
            iconSize = Mathf.Clamp(iconSize - 8, 32, 96);
            SaveConfig();
            RefreshChrome();
            OpenPath(currentPath, false);
        }

        private void ZoomIn() {
            iconSize = Mathf.Clamp(iconSize + 8, 32, 96);
            SaveConfig();
            RefreshChrome();
            OpenPath(currentPath, false);
        }

        private void ToggleBookmarkForCurrentPath() {
            if (string.IsNullOrWhiteSpace(currentPath)) {
                return;
            }

            string normalized = ComputerPath.Normalize(currentPath);
            int existingIndex = config.bookmarks.FindIndex(path => string.Equals(ComputerPath.Normalize(path), normalized, StringComparison.Ordinal));

            if (existingIndex >= 0) {
                config.bookmarks.RemoveAt(existingIndex);
                SetStatus("Removed bookmark: " + normalized);
            } else {
                config.bookmarks.Add(normalized);
                SetStatus("Added bookmark: " + normalized);
            }

            SaveConfig();
            BuildSidebar();
            RefreshChrome();
        }

        private void SetSortMode(FileExplorerSortMode newSortMode) {
            if (sortMode == newSortMode) {
                sortDescending = !sortDescending;
            } else {
                sortMode = newSortMode;
                sortDescending = false;
            }

            SaveConfig();
            RefreshChrome();
            OpenPath(currentPath, false);
        }

        private void OpenPath(string path, bool pushHistory) {
            string resolvedPath = ResolvePath(path);
            StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
            DirectoryEntryState directory = device.GetDirectory(resolvedPath);

            if (directory == null) {
                SetStatus("Directory not found: " + resolvedPath);
                return;
            }

            currentPath = resolvedPath;
            PruneSelectionOutsideCurrentPath();
            SetPathValue(currentPath);

            if (pushHistory) {
                if (historyIndex < history.Count - 1) {
                    history.RemoveRange(historyIndex + 1, history.Count - historyIndex - 1);
                }

                history.Add(currentPath);
                historyIndex = history.Count - 1;
            }

            RebuildItemList(directory);
            RefreshButtons();
            RefreshChrome();
            SetStatus(BuildSelectionStatusText(directory));
        }

        private void RebuildItemList(DirectoryEntryState directory) {
            itemList.Clear();
            visibleEntries.Clear();

            List<ExplorerEntry> entries = BuildEntries(directory);
            FilterEntries(entries);
            SortEntries(entries);
            visibleEntries.AddRange(entries);

            for (int i = 0; i < entries.Count; i++) {
                ExplorerEntry entry = entries[i];

                if (viewMode == FileExplorerViewMode.Icons) {
                    AddIconEntry(entry);
                } else {
                    AddDetailEntry(entry);
                }
            }

            itemListScroll.scrollOffset = Vector2.zero;
            RefreshSelectionVisuals();
        }

        private List<ExplorerEntry> BuildEntries(DirectoryEntryState directory) {
            List<ExplorerEntry> entries = new List<ExplorerEntry>();

            for (int i = 0; i < directory.Directories.Count; i++) {
                DirectoryEntryState child = directory.Directories[i];
                if (child == null) {
                    continue;
                }

                entries.Add(new ExplorerEntry {
                    Name = child.Name,
                    FullPath = currentPath == "/" ? "/" + child.Name : currentPath + "/" + child.Name,
                    Directory = true,
                    DirectoryEntry = child
                });
            }

            for (int i = 0; i < directory.Files.Count; i++) {
                FileEntryState child = directory.Files[i];
                if (child == null) {
                    continue;
                }

                entries.Add(new ExplorerEntry {
                    Name = child.GetFileName(),
                    FullPath = currentPath == "/" ? "/" + child.GetFileName() : currentPath + "/" + child.GetFileName(),
                    Directory = false,
                    FileEntry = child
                });
            }

            return entries;
        }

        private void FilterEntries(List<ExplorerEntry> entries) {
            if (string.IsNullOrWhiteSpace(searchQuery)) {
                return;
            }

            string filter = searchQuery.Trim();

            for (int i = entries.Count - 1; i >= 0; i--) {
                if (entries[i].Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) {
                    continue;
                }

                entries.RemoveAt(i);
            }
        }

        private void SortEntries(List<ExplorerEntry> entries) {
            entries.Sort((left, right) => {
                if (left.Directory != right.Directory) {
                    return left.Directory ? -1 : 1;
                }

                int result;
                switch (sortMode) {
                    case FileExplorerSortMode.Type:
                        result = string.Compare(GetEntryTypeLabel(left), GetEntryTypeLabel(right), StringComparison.OrdinalIgnoreCase);
                        if (result != 0) {
                            return sortDescending ? -result : result;
                        }
                        break;

                    case FileExplorerSortMode.Size:
                        long leftSize = GetEntrySize(left);
                        long rightSize = GetEntrySize(right);
                        result = leftSize.CompareTo(rightSize);
                        if (result != 0) {
                            return sortDescending ? -result : result;
                        }
                        break;
                }

                result = string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase);
                return sortDescending ? -result : result;
            });
        }

        private void AddIconEntry(ExplorerEntry entry) {
            FileSystemEntryElement tile = new FileSystemEntryElement();
            tile.AddToClassList("file-explorer-entry");
            tile.ViewMode = "icons";
            tile.EntryKind = GetEntryKind(entry);
            tile.Selected = IsEntrySelected(entry);
            tile.userData = entry.FullPath;

            tile.NameLabel.text = entry.Name;
            tile.TypeLabel.text = string.Empty;
            tile.SizeLabel.text = string.Empty;

            tile.style.width = Mathf.RoundToInt(iconSize * 1.55f);
            tile.style.minHeight = Mathf.RoundToInt(iconSize * 1.6f);
            tile.IconElement.style.width = iconSize;
            tile.IconElement.style.height = iconSize;

            ApplyEntryIcon(tile.IconElement, entry);

            tile.RegisterCallback<PointerDownEvent>(evt => OnEntryPointerDown(entry, evt), TrickleDown.TrickleDown);
            tile.RegisterCallback<PointerUpEvent>(evt => OnEntryPointerUp(entry, evt));
            itemList.Add(tile);
        }

        private void AddDetailEntry(ExplorerEntry entry) {
            FileSystemEntryElement row = new FileSystemEntryElement();
            row.AddToClassList("file-explorer-entry");
            row.ViewMode = "details";
            row.EntryKind = GetEntryKind(entry);
            row.Selected = IsEntrySelected(entry);
            row.userData = entry.FullPath;

            row.NameLabel.text = entry.Name;
            row.TypeLabel.text = GetEntryTypeLabel(entry);
            row.SizeLabel.text = entry.Directory ? string.Empty : Programtilities.FormatBytes(GetEntrySize(entry));

            ApplyEntryIcon(row.IconElement, entry);

            row.RegisterCallback<PointerDownEvent>(evt => OnEntryPointerDown(entry, evt), TrickleDown.TrickleDown);
            row.RegisterCallback<PointerUpEvent>(evt => OnEntryPointerUp(entry, evt));
            itemList.Add(row);
        }

        private void OnEntryPointerDown(ExplorerEntry entry, PointerDownEvent evt) {
            if (evt.button != 0) {
                return;
            }

            if (evt.shiftKey) {
                SelectRangeToEntry(entry.FullPath);
                return;
            }

            if (evt.ctrlKey) {
                ToggleEntrySelection(entry.FullPath);
                return;
            }

            SelectSingleEntry(entry.FullPath);
        }

        private void OnEntryPointerUp(ExplorerEntry entry, PointerUpEvent evt) {
            if (evt.button != 0) {
                return;
            }

            if (evt.clickCount < 2) {
                return;
            }

            if (entry.Directory) {
                OpenPath(entry.FullPath, true);
                return;
            }

            OpenFile(entry.FileEntry);
        }

        private void OpenFile(FileEntryState file) {
            if (file == null || file.File == null) {
                SetStatus("Invalid file.");
                return;
            }

            if (_program.TryOpenFile(file, out string statusMessage)) {
                SetStatus(statusMessage);
                return;
            }

            SetStatus(statusMessage);
        }

        private DirectoryEntryState GetCurrentDirectory() {
            StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
            return device.GetDirectory(currentPath);
        }

        private void RefreshButtons() {
            backButton.SetEnabled(historyIndex > 0);
            forwardButton.SetEnabled(historyIndex >= 0 && historyIndex < history.Count - 1);
            upButton.SetEnabled(currentPath != "/");
        }

        private void RefreshChrome() {
            viewToggleButton.text = viewMode == FileExplorerViewMode.Icons ? "Details" : "Icons";
            bookmarkButton.text = IsCurrentPathBookmarked() ? "★" : "☆";

            root.EnableInClassList("file-explorer-view-icons", viewMode == FileExplorerViewMode.Icons);
            root.EnableInClassList("file-explorer-view-details", viewMode == FileExplorerViewMode.Details);

            headerRow.style.display = viewMode == FileExplorerViewMode.Details
                ? DisplayStyle.Flex
                : DisplayStyle.None;
        }

        private void BuildSidebar() {
            sidebarList.Clear();

            List<SidebarLocation> locations = new List<SidebarLocation> {
                new SidebarLocation("Desktop", ResolveUserDirectoryPath("Desktop")),
                new SidebarLocation("Documents", ResolveUserDirectoryPath("Documents")),
                new SidebarLocation("Downloads", ResolveUserDirectoryPath("Downloads")),
                new SidebarLocation("Home", ResolveHomePath()),
                new SidebarLocation("Root", "/"),
                new SidebarLocation("Bin", "/bin")
            };

            StorageDeviceState primaryStorage = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
            ComputerDeviceState localDeviceState = _program.RuntimeContext.SourceComputerDevice;

            for (int i = 0; i < localDeviceState.StorageDevices.Count; i++) {
                StorageDeviceState storage = localDeviceState.StorageDevices[i];
                if (storage == null) {
                    continue;
                }

                string rootPath = storage == primaryStorage ? "/" : "/" + storage.Id;
                locations.Add(new SidebarLocation(storage.Label, rootPath));
            }

            for (int i = 0; i < config.bookmarks.Count; i++) {
                string path = config.bookmarks[i];
                if (string.IsNullOrWhiteSpace(path)) {
                    continue;
                }

                locations.Add(new SidebarLocation(ComputerPath.GetFileName(path), path, true));
            }

            for (int i = 0; i < locations.Count; i++) {
                SidebarLocation location = locations[i];

                VisualElement row = new VisualElement();
                row.AddToClassList("file-explorer-sidebar-row");

                Button button = new Button {
                    text = location.Label
                };

                button.AddToClassList("file-explorer-sidebar-button");

                string capturedPath = location.Path;
                button.clicked += () => OpenPath(capturedPath, true);
                row.Add(button);

                if (location.RemovableBookmark) {
                    Button removeButton = new Button {
                        text = "×"
                    };

                    removeButton.AddToClassList("file-explorer-sidebar-remove-button");
                    string bookmarkPath = location.Path;
                    removeButton.clicked += () => RemoveBookmark(bookmarkPath);
                    row.Add(removeButton);
                }

                sidebarList.Add(row);
            }
        }

        private void RemoveBookmark(string path) {
            if (string.IsNullOrWhiteSpace(path)) {
                return;
            }

            string normalized = ComputerPath.Normalize(path);
            config.bookmarks.RemoveAll(bookmark => string.Equals(ComputerPath.Normalize(bookmark), normalized, StringComparison.Ordinal));
            SaveConfig();
            BuildSidebar();
            RefreshChrome();
            SetStatus("Removed bookmark: " + normalized);
        }

        private bool IsCurrentPathBookmarked() {
            if (string.IsNullOrWhiteSpace(currentPath)) {
                return false;
            }

            string normalizedCurrentPath = ComputerPath.Normalize(currentPath);

            for (int i = 0; i < config.bookmarks.Count; i++) {
                if (string.Equals(ComputerPath.Normalize(config.bookmarks[i]), normalizedCurrentPath, StringComparison.Ordinal)) {
                    return true;
                }
            }

            return false;
        }

        private string ResolvePath(string path) {
            string trimmed = string.IsNullOrWhiteSpace(path)
                ? currentPath
                : path.Trim();

            if (trimmed == "~") {
                return ResolveHomePath();
            }

            if (trimmed.StartsWith("~/", StringComparison.Ordinal)) {
                return ComputerPath.Combine(ResolveHomePath(), trimmed.Substring(2));
            }

            if (trimmed.StartsWith("/", StringComparison.Ordinal)) {
                return ComputerPath.Normalize(trimmed);
            }

            return ComputerPath.Combine(currentPath, trimmed);
        }

        private string ResolveHomePath() {
            UserAccountState user = Programtilities.GetAuthenticatedUser(_program.RuntimeContext);
            return Programtilities.GetUserHomePath(user);
        }

        private string ResolveUserDirectoryPath(string directoryName) {
            UserAccountState user = Programtilities.GetAuthenticatedUser(_program.RuntimeContext);
            return ComputerPath.Combine(Programtilities.GetUserHomePath(user), directoryName);
        }

        private string GetDefaultStartPath() {
            UserAccountState user = Programtilities.GetAuthenticatedUser(_program.RuntimeContext);
            return Programtilities.GetUserHomePath(user);
        }

        private void SetPathValue(string value) {
            pathField.value = value ?? string.Empty;
        }

        private void SetStatus(string value) {
            statusLabel.text = value ?? string.Empty;
        }

        private string BuildStatusText(DirectoryEntryState directory) {
            int fileCount = directory != null ? directory.Files.Count : 0;
            int directoryCount = directory != null ? directory.Directories.Count : 0;

            if (string.IsNullOrWhiteSpace(searchQuery)) {
                return currentPath + "  •  " + directoryCount + " folders, " + fileCount + " files";
            }

            return currentPath + "  •  filter: \"" + searchQuery + "\"";
        }

        private void LoadConfig() {
            config = new FileExplorerConfigData();

            try {
                StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
                string configPath = GetConfigPath();
                EnsureConfigPathExists(device);
                FileEntryState fileEntry = device.GetFile(configPath);

                if (fileEntry == null || fileEntry.File is not TextFile textFile || string.IsNullOrWhiteSpace(textFile.textContent)) {
                    return;
                }

                FileExplorerConfigData loaded = JsonUtility.FromJson<FileExplorerConfigData>(textFile.textContent);
                if (loaded != null) {
                    config = loaded;
                }
            } catch (Exception exception) {
                Debug.LogWarning("FileExplorerWindowController: Failed to load explorer config. " + exception.Message);
            }
        }

        private void ApplyConfig() {
            viewMode = string.Equals(config.viewMode, "Details", StringComparison.OrdinalIgnoreCase)
                ? FileExplorerViewMode.Details
                : FileExplorerViewMode.Icons;

            sortMode = config.sortMode switch {
                "Type" => FileExplorerSortMode.Type,
                "Size" => FileExplorerSortMode.Size,
                _ => FileExplorerSortMode.Name
            };

            sortDescending = config.descending;
            iconSize = Mathf.Clamp(config.iconSize <= 0 ? 56 : config.iconSize, 32, 96);
        }

        private void SaveConfig() {
            config.viewMode = viewMode.ToString();
            config.sortMode = sortMode.ToString();
            config.descending = sortDescending;
            config.iconSize = iconSize;

            try {
                StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
                UserAccountState user = Programtilities.GetAuthenticatedUser(_program.RuntimeContext);

                string homePath = Programtilities.GetUserHomePath(user);
                string configDirectoryPath = ComputerPath.Combine(homePath, ".config");
                if (device.GetDirectory(configDirectoryPath) == null) {
                    device.CreateDirectory(homePath, ".config", user.Id, StorageEntryPermissions.DefaultDirectory());
                }

                string configPath = GetConfigPath();
                FileEntryState fileEntry = device.GetFile(configPath);
                string json = JsonUtility.ToJson(config, true);

                if (fileEntry != null && fileEntry.File is TextFile existingTextFile) {
                    existingTextFile.textContent = json;
                    existingTextFile.size = json.Length;
                    return;
                }

                TextFile newFile = ScriptableObject.CreateInstance<TextFile>();
                newFile.name = "file-explorer.json";
                newFile.textContent = json;
                newFile.size = json.Length;
                newFile.hideFlags = HideFlags.HideAndDontSave;

                device.CreateFile(
                    configDirectoryPath,
                    newFile,
                    "file-explorer.json",
                    user.Id,
                    StorageEntryPermissions.DefaultFile()
                );
            } catch (Exception exception) {
                Debug.LogWarning("FileExplorerWindowController: Failed to save explorer config. " + exception.Message);
            }
        }

        private void EnsureConfigPathExists(StorageDeviceState device) {
            string homePath = ResolveHomePath();
            if (device.GetDirectory(homePath) == null) {
                UserAccountState user = Programtilities.GetAuthenticatedUser(_program.RuntimeContext);
                device.CreateDirectory("/home", user.UserName, user.Id, StorageEntryPermissions.DefaultDirectory());
            }

            string configDirectoryPath = ComputerPath.Combine(homePath, ".config");
            if (device.GetDirectory(configDirectoryPath) == null) {
                UserAccountState user = Programtilities.GetAuthenticatedUser(_program.RuntimeContext);
                device.CreateDirectory(homePath, ".config", user.Id, StorageEntryPermissions.DefaultDirectory());
            }

            string configPath = GetConfigPath();
            if (device.GetFile(configPath) != null) {
                return;
            }

            UserAccountState account = Programtilities.GetAuthenticatedUser(_program.RuntimeContext);
            TextFile newFile = ScriptableObject.CreateInstance<TextFile>();
            newFile.name = "file-explorer.json";
            newFile.textContent = JsonUtility.ToJson(new FileExplorerConfigData(), true);
            newFile.size = newFile.textContent.Length;
            newFile.hideFlags = HideFlags.HideAndDontSave;

            device.CreateFile(
                configDirectoryPath,
                newFile,
                "file-explorer.json",
                account.Id,
                StorageEntryPermissions.DefaultFile()
            );
        }

        private string GetConfigPath() {
            return ComputerPath.Combine(ResolveHomePath(), ".config/file-explorer.json");
        }

        private long GetEntrySize(ExplorerEntry entry) {
            if (entry == null) {
                return 0L;
            }

            if (entry.Directory) {
                return Programtilities.EstimateDirectorySize(entry.DirectoryEntry);
            }

            if (entry.FileEntry == null || entry.FileEntry.File == null) {
                return 0L;
            }

            return Mathf.Max(0, entry.FileEntry.File.size);
        }

        private string GetEntryTypeLabel(ExplorerEntry entry) {
            if (entry == null) {
                return string.Empty;
            }

            if (entry.Directory) {
                return "Folder";
            }

            File file = entry.FileEntry != null ? entry.FileEntry.File : null;
            if (file is ExecutableFile) {
                return "Program";
            }

            if (file is TextFile) {
                return "Text Document";
            }

            if (file is ImageFile) {
                return "Image";
            }

            if (file is SoundFile) {
                return "Sound";
            }

            if (file is SymbolicLinkFile || file is ShortcutFile) {
                return "Shortcut";
            }

            return "File";
        }

        private string GetEntryKind(ExplorerEntry entry) {
            if (entry == null) {
                return "generic";
            }

            if (entry.Directory) {
                return "directory";
            }

            File file = entry.FileEntry != null ? entry.FileEntry.File : null;
            if (file is ExecutableFile) {
                return "executable";
            }

            if (file is TextFile) {
                return "text";
            }

            if (file is ImageFile) {
                return "image";
            }

            if (file is SoundFile) {
                return "sound";
            }

            if (file is SymbolicLinkFile || file is ShortcutFile) {
                return "shortcut";
            }

            return "generic";
        }

        private void ApplyEntryIcon(VisualElement icon, ExplorerEntry entry) {
            icon.Clear();
            icon.AddToClassList("file-explorer-entry-icon-visual");

            if (!entry.Directory &&
                entry.FileEntry != null &&
                entry.FileEntry.File is ExecutableFile executableFile &&
                executableFile.icon != null) {
                icon.style.backgroundImage = new StyleBackground(executableFile.icon);
                icon.AddToClassList("has-custom-icon");
                return;
            }

            if (!entry.Directory &&
                entry.FileEntry != null &&
                entry.FileEntry.File is ShortcutFile shortcutFile &&
                !string.IsNullOrWhiteSpace(shortcutFile.executablePath)) {
                StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
                FileEntryState targetFile = device.GetFile(ComputerPath.Normalize(shortcutFile.executablePath));

                if (targetFile != null &&
                    targetFile.File is ExecutableFile targetExecutableFile &&
                    targetExecutableFile.icon != null) {
                    icon.style.backgroundImage = new StyleBackground(targetExecutableFile.icon);
                    icon.AddToClassList("has-custom-icon");
                    return;
                }
            }

            icon.style.backgroundImage = StyleKeyword.Null;
        }

        private static VisualElement FindEntryElement(VisualElement element) {
            VisualElement current = element;

            while (current != null) {
                if (current.ClassListContains("file-explorer-entry")) {
                    return current;
                }

                current = current.parent;
            }

            return null;
        }

        partial void InitializeSelectionInput();
        partial void ClearSelection();
        partial void SelectSingleEntry(string path);
        partial void ToggleEntrySelection(string path);
        partial void RefreshSelectionVisuals();
        partial void PruneSelectionOutsideCurrentPath();
        partial void CopySelection(bool cut);
        partial void PasteClipboard();
        partial void DeleteSelectedEntries();
        partial void BeginRenameSelectedEntry();
        private partial string BuildSelectionStatusText(DirectoryEntryState directory);
        private partial bool IsEntrySelected(ExplorerEntry entry);
        partial void SelectRangeToEntry(string path);
        partial void SelectAllVisibleEntries();
    }
}
