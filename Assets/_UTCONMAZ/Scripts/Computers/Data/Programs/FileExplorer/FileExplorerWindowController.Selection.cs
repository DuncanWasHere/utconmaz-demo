using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    public sealed partial class FileExplorerWindowController {
        private readonly HashSet<string> selectedPaths = new(StringComparer.Ordinal);
        private readonly List<string> clipboardPaths = new();
        private bool clipboardCut;

        private VisualElement contextMenuLayer;
        private VisualElement contextMenuPanel;

        private void InitializeContextMenu() {
            if (contextMenuLayer != null) {
                return;
            }

            contextMenuLayer = new VisualElement();
            contextMenuLayer.name = "file-explorer-context-menu-layer";
            contextMenuLayer.style.position = Position.Absolute;
            contextMenuLayer.style.left = 0;
            contextMenuLayer.style.top = 0;
            contextMenuLayer.style.right = 0;
            contextMenuLayer.style.bottom = 0;
            contextMenuLayer.style.display = DisplayStyle.None;

            contextMenuPanel = new VisualElement();
            contextMenuPanel.name = "file-explorer-context-menu";
            contextMenuPanel.style.position = Position.Absolute;
            contextMenuPanel.style.minWidth = 170;
            contextMenuPanel.style.maxWidth = 240;
            contextMenuPanel.style.backgroundColor = new Color(0.07f, 0.08f, 0.10f, 0.98f);
            contextMenuPanel.style.borderTopWidth = 1;
            contextMenuPanel.style.borderRightWidth = 1;
            contextMenuPanel.style.borderBottomWidth = 1;
            contextMenuPanel.style.borderLeftWidth = 1;
            contextMenuPanel.style.borderTopColor = new Color(0.66f, 0.74f, 0.90f, 0.30f);
            contextMenuPanel.style.borderRightColor = new Color(0.66f, 0.74f, 0.90f, 0.30f);
            contextMenuPanel.style.borderBottomColor = new Color(0.66f, 0.74f, 0.90f, 0.30f);
            contextMenuPanel.style.borderLeftColor = new Color(0.66f, 0.74f, 0.90f, 0.30f);
            contextMenuPanel.style.paddingTop = 4;
            contextMenuPanel.style.paddingRight = 4;
            contextMenuPanel.style.paddingBottom = 4;
            contextMenuPanel.style.paddingLeft = 4;
            contextMenuPanel.style.flexDirection = FlexDirection.Column;

            contextMenuLayer.Add(contextMenuPanel);
            root.Add(contextMenuLayer);
        }

        private void OnRootKeyDown(KeyDownEvent evt) {
            if (evt.keyCode == KeyCode.F2) {
                evt.StopImmediatePropagation();
                root.focusController?.IgnoreEvent(evt);
                HideContextMenu();
                BeginRenameSelectedEntry();
                return;
            }

            if (evt.keyCode == KeyCode.Delete) {
                evt.StopImmediatePropagation();
                root.focusController?.IgnoreEvent(evt);
                HideContextMenu();
                DeleteSelectedEntries();
                return;
            }

            if (evt.ctrlKey && evt.keyCode == KeyCode.C) {
                evt.StopImmediatePropagation();
                root.focusController?.IgnoreEvent(evt);
                HideContextMenu();
                CopySelection(false);
                return;
            }

            if (evt.ctrlKey && evt.keyCode == KeyCode.X) {
                evt.StopImmediatePropagation();
                root.focusController?.IgnoreEvent(evt);
                HideContextMenu();
                CopySelection(true);
                return;
            }

            if (evt.ctrlKey && evt.keyCode == KeyCode.V) {
                evt.StopImmediatePropagation();
                root.focusController?.IgnoreEvent(evt);
                HideContextMenu();
                PasteClipboard();
                return;
            }

            if (evt.keyCode == KeyCode.Escape) {
                HideContextMenu();
            }
        }

        private void OnRootWheel(WheelEvent evt) {
            if (!evt.ctrlKey) {
                return;
            }

            evt.StopImmediatePropagation();
            root.focusController?.IgnoreEvent(evt);

            HideContextMenu();

            if (evt.delta.y > 0f) {
                ZoomOut();
            } else if (evt.delta.y < 0f) {
                ZoomIn();
            }
        }

        private void OnRootMouseUp(MouseUpEvent evt) {
            if (evt.button == 3) {
                evt.StopImmediatePropagation();
                HideContextMenu();
                NavigateBack();
                return;
            }

            if (evt.button == 4) {
                evt.StopImmediatePropagation();
                HideContextMenu();
                NavigateForward();
            }
        }

        private void OnRootPointerDown(PointerDownEvent evt) {
            if (contextMenuLayer == null || contextMenuLayer.style.display == DisplayStyle.None) {
                return;
            }

            VisualElement clickedElement = evt.target as VisualElement;
            if (clickedElement != null && contextMenuPanel.Contains(clickedElement)) {
                return;
            }

            HideContextMenu();
        }

        private void OnItemListPointerUpContextMenu(PointerUpEvent evt) {
            if (evt.button != 1) {
                return;
            }

            evt.StopImmediatePropagation();
            evt.StopPropagation();

            VisualElement clickedElement = evt.target as VisualElement;
            VisualElement entryElement = clickedElement != null ? FindEntryElement(clickedElement) : null;

            if (entryElement != null) {
                string clickedPath = entryElement.userData as string;

                if (!string.IsNullOrWhiteSpace(clickedPath) &&
                    !selectedPaths.Contains(ComputerPath.Normalize(clickedPath))) {
                    SelectSingleEntry(clickedPath);
                }

                ShowEntryContextMenu(root.WorldToLocal(evt.position));
                return;
            }

            ClearSelection();
            ShowBackgroundContextMenu(root.WorldToLocal(evt.position));
        }

        partial void ClearSelection() {
            selectedPaths.Clear();
            RefreshSelectionVisuals();
            SetStatus(BuildSelectionStatusText(GetCurrentDirectory()));
        }

        partial void SelectSingleEntry(string path) {
            selectedPaths.Clear();

            if (!string.IsNullOrWhiteSpace(path)) {
                selectedPaths.Add(ComputerPath.Normalize(path));
            }

            RefreshSelectionVisuals();
            SetStatus(BuildSelectionStatusText(GetCurrentDirectory()));
        }

        partial void ToggleEntrySelection(string path) {
            if (string.IsNullOrWhiteSpace(path)) {
                return;
            }

            string normalizedPath = ComputerPath.Normalize(path);

            if (!selectedPaths.Add(normalizedPath)) {
                selectedPaths.Remove(normalizedPath);
            }

            RefreshSelectionVisuals();
            SetStatus(BuildSelectionStatusText(GetCurrentDirectory()));
        }

        partial void RefreshSelectionVisuals() {
            for (int i = 0; i < itemList.childCount; i++) {
                if (itemList[i] is not FileSystemEntryElement entryElement) {
                    continue;
                }

                string childPath = entryElement.userData as string;
                entryElement.Selected = !string.IsNullOrWhiteSpace(childPath) &&
                                        selectedPaths.Contains(ComputerPath.Normalize(childPath));
            }
        }

        partial void PruneSelectionOutsideCurrentPath() {
            List<string> pathsToRemove = new List<string>();

            foreach (string path in selectedPaths) {
                string normalizedPath = ComputerPath.Normalize(path);

                if (string.Equals(normalizedPath, currentPath, StringComparison.Ordinal)) {
                    continue;
                }

                if (normalizedPath.StartsWith(currentPath + "/", StringComparison.Ordinal)) {
                    continue;
                }

                pathsToRemove.Add(path);
            }

            for (int i = 0; i < pathsToRemove.Count; i++) {
                selectedPaths.Remove(pathsToRemove[i]);
            }
        }

        partial void CopySelection(bool cut) {
            clipboardPaths.Clear();

            foreach (string path in selectedPaths) {
                clipboardPaths.Add(path);
            }

            clipboardCut = cut;

            if (clipboardPaths.Count == 0) {
                SetStatus("Nothing selected.");
                return;
            }

            SetStatus((cut ? "Cut " : "Copied ") + clipboardPaths.Count + " item(s).");
        }

        partial void PasteClipboard() {
            if (clipboardPaths.Count == 0) {
                SetStatus("Clipboard is empty.");
                return;
            }

            StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string actingAccountId = _program.RuntimeContext.SecurityContext.EffectiveUser != null
                ? _program.RuntimeContext.SecurityContext.EffectiveUser.Id
                : string.Empty;
            bool actingAsRoot = _program.RuntimeContext.SecurityContext.IsRoot ||
                                _program.RuntimeContext.SecurityContext.Elevated;

            int pastedCount = 0;

            for (int i = 0; i < clipboardPaths.Count; i++) {
                string sourcePath = clipboardPaths[i];
                string sourceName = ComputerPath.GetFileName(sourcePath);
                string destinationPath = ComputerPath.Combine(currentPath, sourceName);

                if (string.Equals(sourcePath, destinationPath, StringComparison.Ordinal)) {
                    continue;
                }

                FileEntryState sourceFile = device.GetFile(sourcePath);
                if (sourceFile != null) {
                    if (clipboardCut) {
                        FileEntryState removedSource = device.DeleteFile(sourcePath, actingAccountId, actingAsRoot);
                        if (removedSource == null) {
                            continue;
                        }

                        removedSource.SetFileName(sourceName);
                        DirectoryEntryState destinationDirectory = device.GetDirectory(currentPath);
                        if (destinationDirectory != null && destinationDirectory.AddFile(removedSource) != null) {
                            pastedCount++;
                        }

                        continue;
                    }

                    File clonedFile = UnityEngine.Object.Instantiate(sourceFile.File);
                    clonedFile.name = sourceName;
                    clonedFile.hideFlags = HideFlags.HideAndDontSave;

                    FileEntryState created = device.CreateFile(
                        currentPath,
                        clonedFile,
                        sourceName,
                        actingAccountId,
                        new StorageEntryPermissions {
                            owner = sourceFile.EntryPermissions.owner,
                            group = sourceFile.EntryPermissions.group,
                            other = sourceFile.EntryPermissions.other,
                            groupName = sourceFile.EntryPermissions.groupName
                        }
                    );

                    if (created != null) {
                        pastedCount++;
                    }

                    continue;
                }

                DirectoryEntryState sourceDirectory = device.GetDirectory(sourcePath);
                if (sourceDirectory != null && clipboardCut) {
                    string sourceParentPath = ComputerPath.GetDirectoryName(sourcePath);
                    DirectoryEntryState sourceParent = device.GetDirectory(sourceParentPath);
                    DirectoryEntryState destinationParent = device.GetDirectory(currentPath);

                    if (sourceParent == null || destinationParent == null) {
                        continue;
                    }

                    DirectoryEntryState removedDirectory = sourceParent.RemoveDirectory(sourceDirectory.Name);
                    if (removedDirectory == null) {
                        continue;
                    }

                    removedDirectory.Name = sourceName;

                    if (destinationParent.AddDirectory(removedDirectory) != null) {
                        pastedCount++;
                    } else {
                        sourceParent.AddDirectory(removedDirectory);
                    }
                }
            }

            if (clipboardCut) {
                clipboardPaths.Clear();
                clipboardCut = false;
            }

            OpenPath(currentPath, false);
            SetStatus("Pasted " + pastedCount + " item(s).");
        }

        partial void DeleteSelectedEntries() {
            if (selectedPaths.Count == 0) {
                SetStatus("Nothing selected.");
                return;
            }

            StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string actingAccountId = _program.RuntimeContext.SecurityContext.EffectiveUser != null
                ? _program.RuntimeContext.SecurityContext.EffectiveUser.Id
                : string.Empty;
            bool actingAsRoot = _program.RuntimeContext.SecurityContext.IsRoot ||
                                _program.RuntimeContext.SecurityContext.Elevated;

            List<string> selected = new List<string>(selectedPaths);
            int deletedCount = 0;

            for (int i = 0; i < selected.Count; i++) {
                string path = selected[i];

                FileEntryState file = device.GetFile(path);
                if (file != null) {
                    if (device.DeleteFile(path, actingAccountId, actingAsRoot) != null) {
                        deletedCount++;
                    }

                    continue;
                }

                DirectoryEntryState directory = device.GetDirectory(path);
                if (directory != null) {
                    string parentPath = ComputerPath.GetDirectoryName(path);
                    string directoryName = ComputerPath.GetFileName(path);
                    DirectoryEntryState parent = device.GetDirectory(parentPath);

                    if (parent == null) {
                        continue;
                    }

                    if (Programtilities.RemoveDirectoryRecursive(parent, directoryName, _program.RuntimeContext.SecurityContext)) {
                        deletedCount++;
                    }
                }
            }

            selectedPaths.Clear();
            OpenPath(currentPath, false);
            SetStatus("Deleted " + deletedCount + " item(s).");
        }

        partial void BeginRenameSelectedEntry() {
            if (selectedPaths.Count != 1) {
                SetStatus("Select exactly one item to rename.");
                return;
            }

            string sourcePath = GetPrimarySelectedPath();
            if (string.IsNullOrWhiteSpace(sourcePath)) {
                SetStatus("Nothing selected.");
                return;
            }

            StartInlineRename(sourcePath);
        }

        private partial string BuildSelectionStatusText(DirectoryEntryState directory) {
            if (selectedPaths.Count == 0) {
                return BuildStatusText(directory);
            }

            if (selectedPaths.Count == 1) {
                string selectedPath = GetPrimarySelectedPath();
                return selectedPath + "  •  1 item selected";
            }

            return currentPath + "  •  " + selectedPaths.Count + " items selected";
        }

        private partial bool IsEntrySelected(ExplorerEntry entry) {
            return entry != null &&
                   !string.IsNullOrWhiteSpace(entry.FullPath) &&
                   selectedPaths.Contains(ComputerPath.Normalize(entry.FullPath));
        }

        private string GetPrimarySelectedPath() {
            foreach (string path in selectedPaths) {
                return path;
            }

            return string.Empty;
        }

        private void StartInlineRename(string sourcePath) {
            string normalizedSourcePath = ComputerPath.Normalize(sourcePath);

            for (int i = 0; i < itemList.childCount; i++) {
                if (itemList[i] is not FileSystemEntryElement entryElement) {
                    continue;
                }

                string childPath = entryElement.userData as string;
                if (!string.Equals(ComputerPath.Normalize(childPath), normalizedSourcePath, StringComparison.Ordinal)) {
                    continue;
                }

                BeginInlineRenameOnElement(entryElement, normalizedSourcePath);
                return;
            }

            SetStatus("Rename failed: item not visible.");
        }

        private void BeginInlineRenameOnElement(FileSystemEntryElement entryElement, string sourcePath) {
            if (entryElement == null || string.IsNullOrWhiteSpace(sourcePath)) {
                return;
            }

            string originalName = ComputerPath.GetFileName(sourcePath);

            TextField renameField = new TextField {
                value = originalName
            };

            renameField.AddToClassList("file-explorer-inline-rename");
            renameField.isDelayed = false;
            renameField.multiline = false;

            renameField.RegisterCallback<KeyDownEvent>(evt => {
                if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) {
                    evt.StopImmediatePropagation();
                    evt.StopPropagation();
                    renameField.focusController?.IgnoreEvent(evt);

                    renameField.Blur();
                    renameField.schedule.Execute(() => CommitInlineRename(sourcePath, renameField.value, originalName));
                    return;
                }

                if (evt.keyCode == KeyCode.Escape) {
                    evt.StopImmediatePropagation();
                    evt.StopPropagation();
                    renameField.focusController?.IgnoreEvent(evt);
                    CancelInlineRename(entryElement, originalName);
                }
            }, TrickleDown.TrickleDown);

            renameField.RegisterCallback<FocusOutEvent>(_ => {
                CommitInlineRename(sourcePath, renameField.value, originalName);
            });

            entryElement.NameLabel.style.display = DisplayStyle.None;
            entryElement.Add(renameField);

            renameField.schedule.Execute(() => {
                renameField.Focus();
                renameField.SelectAll();
            });
        }

        private void CommitInlineRename(string sourcePath, string proposedName, string originalName) {
            string trimmedName = (proposedName ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(trimmedName)) {
                OpenPath(currentPath, false);
                SetStatus("Rename cancelled.");
                return;
            }

            if (string.Equals(trimmedName, originalName, StringComparison.Ordinal)) {
                OpenPath(currentPath, false);
                SetStatus("Rename cancelled.");
                return;
            }

            RenameEntry(sourcePath, trimmedName);
        }

        private void CancelInlineRename(FileSystemEntryElement entryElement, string originalName) {
            if (entryElement == null) {
                return;
            }

            entryElement.Clear();
            entryElement.NameLabel.text = originalName;
            OpenPath(currentPath, false);
            SetStatus("Rename cancelled.");
        }

        private void RenameEntry(string sourcePath, string newName) {
            if (string.IsNullOrWhiteSpace(sourcePath) || string.IsNullOrWhiteSpace(newName)) {
                return;
            }

            StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string normalizedSourcePath = ComputerPath.Normalize(sourcePath);
            string sourceParentPath = ComputerPath.GetDirectoryName(normalizedSourcePath);
            string sourceName = ComputerPath.GetFileName(normalizedSourcePath);
            string destinationPath = ComputerPath.Combine(sourceParentPath, newName);

            if (string.Equals(normalizedSourcePath, destinationPath, StringComparison.Ordinal)) {
                OpenPath(currentPath, false);
                return;
            }

            if (device.GetFile(destinationPath) != null || device.GetDirectory(destinationPath) != null) {
                OpenPath(currentPath, false);
                SetStatus("Rename failed: destination already exists.");
                return;
            }

            FileEntryState sourceFile = device.GetFile(normalizedSourcePath);
            if (sourceFile != null) {
                DirectoryEntryState parent = device.GetDirectory(sourceParentPath);
                if (parent == null) {
                    OpenPath(currentPath, false);
                    SetStatus("Rename failed.");
                    return;
                }

                FileEntryState removed = parent.RemoveFile(sourceFile.GetFileName());
                if (removed == null) {
                    OpenPath(currentPath, false);
                    SetStatus("Rename failed.");
                    return;
                }

                removed.SetFileName(newName);

                if (parent.AddFile(removed) == null) {
                    removed.SetFileName(sourceName);
                    parent.AddFile(removed);
                    OpenPath(currentPath, false);
                    SetStatus("Rename failed.");
                    return;
                }

                selectedPaths.Clear();
                selectedPaths.Add(destinationPath);
                OpenPath(currentPath, false);
                SetStatus("Renamed to " + newName);
                return;
            }

            DirectoryEntryState sourceDirectory = device.GetDirectory(normalizedSourcePath);
            if (sourceDirectory != null) {
                DirectoryEntryState parent = device.GetDirectory(sourceParentPath);
                if (parent == null) {
                    OpenPath(currentPath, false);
                    SetStatus("Rename failed.");
                    return;
                }

                DirectoryEntryState removed = parent.RemoveDirectory(sourceDirectory.Name);
                if (removed == null) {
                    OpenPath(currentPath, false);
                    SetStatus("Rename failed.");
                    return;
                }

                removed.Name = newName;

                if (parent.AddDirectory(removed) == null) {
                    removed.Name = sourceName;
                    parent.AddDirectory(removed);
                    OpenPath(currentPath, false);
                    SetStatus("Rename failed.");
                    return;
                }

                selectedPaths.Clear();
                selectedPaths.Add(destinationPath);
                OpenPath(currentPath, false);
                SetStatus("Renamed to " + newName);
                return;
            }

            OpenPath(currentPath, false);
            SetStatus("Rename failed: item not found.");
        }

        private void ShowEntryContextMenu(Vector2 localPosition) {
            List<ContextMenuAction> actions = new List<ContextMenuAction>();

            actions.Add(new ContextMenuAction("Rename", BeginRenameSelectedEntry));
            actions.Add(new ContextMenuAction("Delete", DeleteSelectedEntries));
            actions.Add(new ContextMenuAction("Cut", () => CopySelection(true)));
            actions.Add(new ContextMenuAction("Copy", () => CopySelection(false)));
            actions.Add(new ContextMenuAction("Copy Path", CopySelectedPathToClipboard));

            if (CanCreateShortcutFromSelection()) {
                actions.Add(new ContextMenuAction("Create Shortcut", CreateShortcutForSelectedExecutable));
            }

            if (CanPinSelectedFolder()) {
                actions.Add(new ContextMenuAction("Pin", PinSelectedFolder));
            }

            ShowContextMenu(localPosition, actions);
        }

        private void ShowBackgroundContextMenu(Vector2 localPosition) {
            List<ContextMenuAction> actions = new List<ContextMenuAction>();

            actions.Add(new ContextMenuAction("Paste", PasteClipboard, clipboardPaths.Count > 0));
            actions.Add(new ContextMenuAction("New File", CreateNewTextFile));
            actions.Add(new ContextMenuAction("Refresh", () => OpenPath(currentPath, false)));
            actions.Add(new ContextMenuAction("Sort by Name", () => SetSortMode(FileExplorerSortMode.Name)));
            actions.Add(new ContextMenuAction("Sort by Type", () => SetSortMode(FileExplorerSortMode.Type)));
            actions.Add(new ContextMenuAction("Sort by Size", () => SetSortMode(FileExplorerSortMode.Size)));
            actions.Add(new ContextMenuAction("View Icons", () => SetViewMode(FileExplorerViewMode.Icons)));
            actions.Add(new ContextMenuAction("View Details", () => SetViewMode(FileExplorerViewMode.Details)));

            ShowContextMenu(localPosition, actions);
        }

        private void ShowContextMenu(Vector2 localPosition, List<ContextMenuAction> actions) {
            InitializeContextMenu();
            contextMenuPanel.Clear();

            for (int i = 0; i < actions.Count; i++) {
                ContextMenuAction action = actions[i];

                Button button = new Button();
                button.text = action.Label;
                button.SetEnabled(action.Enabled);
                button.style.unityTextAlign = TextAnchor.MiddleLeft;
                button.style.minHeight = 22;
                button.style.marginBottom = 1;
                button.style.paddingLeft = 8;
                button.style.paddingRight = 8;

                if (action.Enabled) {
                    button.clicked += () => {
                        HideContextMenu();
                        action.Callback?.Invoke();
                    };
                }

                contextMenuPanel.Add(button);
            }

            contextMenuLayer.style.display = DisplayStyle.Flex;
            contextMenuPanel.style.left = localPosition.x;
            contextMenuPanel.style.top = localPosition.y;

            contextMenuPanel.schedule.Execute(() => ClampContextMenuToRoot());
        }

        private void ClampContextMenuToRoot() {
            float rootWidth = root.resolvedStyle.width;
            float rootHeight = root.resolvedStyle.height;
            float menuWidth = contextMenuPanel.resolvedStyle.width;
            float menuHeight = contextMenuPanel.resolvedStyle.height;

            if (rootWidth <= 0f || rootHeight <= 0f || menuWidth <= 0f || menuHeight <= 0f) {
                return;
            }

            float left = contextMenuPanel.resolvedStyle.left;
            float top = contextMenuPanel.resolvedStyle.top;

            float maxLeft = Mathf.Max(0f, rootWidth - menuWidth);
            float maxTop = Mathf.Max(0f, rootHeight - menuHeight);

            contextMenuPanel.style.left = Mathf.Clamp(left, 0f, maxLeft);
            contextMenuPanel.style.top = Mathf.Clamp(top, 0f, maxTop);
        }

        private void HideContextMenu() {
            if (contextMenuLayer == null) {
                return;
            }

            contextMenuLayer.style.display = DisplayStyle.None;
        }

        private void CopySelectedPathToClipboard() {
            string path = GetPrimarySelectedPath();
            if (string.IsNullOrWhiteSpace(path)) {
                SetStatus("Nothing selected.");
                return;
            }

            GUIUtility.systemCopyBuffer = path;
            SetStatus("Copied path: " + path);
        }

        private bool CanCreateShortcutFromSelection() {
            if (selectedPaths.Count != 1) {
                return false;
            }

            StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string path = GetPrimarySelectedPath();
            FileEntryState file = device.GetFile(path);

            return file != null && file.File is ExecutableFile;
        }

        private void CreateShortcutForSelectedExecutable() {
            StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string sourcePath = GetPrimarySelectedPath();
            FileEntryState sourceFile = device.GetFile(sourcePath);

            if (sourceFile == null || sourceFile.File is not ExecutableFile) {
                SetStatus("Select one executable.");
                return;
            }

            string actingAccountId = _program.RuntimeContext.SecurityContext.EffectiveUser != null
                ? _program.RuntimeContext.SecurityContext.EffectiveUser.Id
                : string.Empty;

            string shortcutName = CreateUniqueName(device, currentPath, sourceFile.GetFileName() + " Shortcut");
            ShortcutFile shortcutFile = ScriptableObject.CreateInstance<ShortcutFile>();
            shortcutFile.name = shortcutName;
            shortcutFile.executablePath = sourcePath;
            shortcutFile.hideFlags = HideFlags.HideAndDontSave;

            FileEntryState created = device.CreateFile(
                currentPath,
                shortcutFile,
                shortcutName,
                actingAccountId,
                StorageEntryPermissions.DefaultFile()
            );

            OpenPath(currentPath, false);
            SetStatus(created != null ? "Created shortcut." : "Failed to create shortcut.");
        }

        private bool CanPinSelectedFolder() {
            if (selectedPaths.Count != 1) {
                return false;
            }

            StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
            return device.GetDirectory(GetPrimarySelectedPath()) != null;
        }

        private void PinSelectedFolder() {
            string path = GetPrimarySelectedPath();
            if (string.IsNullOrWhiteSpace(path)) {
                SetStatus("Nothing selected.");
                return;
            }

            string normalized = ComputerPath.Normalize(path);

            for (int i = 0; i < config.bookmarks.Count; i++) {
                if (string.Equals(ComputerPath.Normalize(config.bookmarks[i]), normalized, StringComparison.Ordinal)) {
                    SetStatus("Already pinned.");
                    return;
                }
            }

            config.bookmarks.Add(normalized);
            SaveConfig();
            BuildSidebar();
            RefreshChrome();
            SetStatus("Pinned " + normalized);
        }

        private void CreateNewTextFile() {
            StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string actingAccountId = _program.RuntimeContext.SecurityContext.EffectiveUser != null
                ? _program.RuntimeContext.SecurityContext.EffectiveUser.Id
                : string.Empty;

            string fileName = CreateUniqueName(device, currentPath, "New File.txt");

            TextFile newFile = ScriptableObject.CreateInstance<TextFile>();
            newFile.name = fileName;
            newFile.textContent = string.Empty;
            newFile.size = 0;
            newFile.hideFlags = HideFlags.HideAndDontSave;

            FileEntryState created = device.CreateFile(
                currentPath,
                newFile,
                fileName,
                actingAccountId,
                StorageEntryPermissions.DefaultFile()
            );

            OpenPath(currentPath, false);

            if (created != null) {
                SelectSingleEntry(ComputerPath.Combine(currentPath, fileName));
                StartInlineRename(ComputerPath.Combine(currentPath, fileName));
                return;
            }

            SetStatus("Failed to create file.");
        }

        private void SetViewMode(FileExplorerViewMode newViewMode) {
            if (viewMode == newViewMode) {
                return;
            }

            viewMode = newViewMode;
            SaveConfig();
            RefreshChrome();
            OpenPath(currentPath, false);
        }

        private static string CreateUniqueName(StorageDeviceState device, string directoryPath, string baseName) {
            string candidate = baseName;
            int suffix = 2;

            while (device.GetFile(ComputerPath.Combine(directoryPath, candidate)) != null ||
                   device.GetDirectory(ComputerPath.Combine(directoryPath, candidate)) != null) {
                candidate = baseName + " " + suffix;
                suffix++;
            }

            return candidate;
        }

        private readonly struct ContextMenuAction {
            public ContextMenuAction(string label, Action callback, bool enabled = true) {
                Label = label;
                Callback = callback;
                Enabled = enabled;
            }

            public string Label { get; }
            public Action Callback { get; }
            public bool Enabled { get; }
        }
    }
}
