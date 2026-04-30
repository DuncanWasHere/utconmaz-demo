using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    public sealed partial class FileExplorerWindowController {
        private const float DragStartDistance = 6f;

        private bool isPointerDownInItemList;
        private bool isDraggingSelection;
        private bool isMarqueeSelecting;

        private string pointerDownEntryPath = string.Empty;
        private string dragHoverFolderPath = string.Empty;

        private Vector2 pointerDownRootPosition;
        private Vector2 pointerCurrentRootPosition;

        private VisualElement marqueeLayer;
        private VisualElement marqueeBox;
        private string selectionAnchorPath;

        partial void InitializeSelectionInput() {
            root.focusable = true;
            root.RegisterCallback<KeyDownEvent>(OnRootKeyDown, TrickleDown.TrickleDown);
            root.RegisterCallback<WheelEvent>(OnRootWheel, TrickleDown.TrickleDown);
            root.RegisterCallback<MouseUpEvent>(OnRootMouseUp, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerDownEvent>(OnRootPointerDown, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerMoveEvent>(OnRootPointerMove, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerUpEvent>(OnRootPointerUp, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerCaptureOutEvent>(OnRootPointerCaptureOut, TrickleDown.TrickleDown);

            itemList.RegisterCallback<PointerDownEvent>(OnItemListPointerDownDragDrop, TrickleDown.TrickleDown);
            itemList.RegisterCallback<PointerUpEvent>(OnItemListPointerUpContextMenu, TrickleDown.TrickleDown);

            InitializeContextMenu();
            InitializeMarquee();
        }

        private void InitializeMarquee() {
            if (marqueeLayer != null) {
                return;
            }

            marqueeLayer = new VisualElement();
            marqueeLayer.name = "file-explorer-marquee-layer";
            marqueeLayer.style.position = Position.Absolute;
            marqueeLayer.style.left = 0;
            marqueeLayer.style.top = 0;
            marqueeLayer.style.right = 0;
            marqueeLayer.style.bottom = 0;
            marqueeLayer.style.display = DisplayStyle.None;

            marqueeBox = new Box();
            marqueeBox.name = "file-explorer-marquee-box";
            marqueeBox.style.position = Position.Absolute;
            marqueeBox.style.display = DisplayStyle.None;
            marqueeBox.style.backgroundColor = new Color(0.35f, 0.52f, 0.82f, 0.16f);
            marqueeBox.style.borderTopWidth = 1;
            marqueeBox.style.borderRightWidth = 1;
            marqueeBox.style.borderBottomWidth = 1;
            marqueeBox.style.borderLeftWidth = 1;
            marqueeBox.style.borderTopColor = new Color(0.60f, 0.76f, 1.00f, 0.55f);
            marqueeBox.style.borderRightColor = new Color(0.60f, 0.76f, 1.00f, 0.55f);
            marqueeBox.style.borderBottomColor = new Color(0.60f, 0.76f, 1.00f, 0.55f);
            marqueeBox.style.borderLeftColor = new Color(0.60f, 0.76f, 1.00f, 0.55f);

            marqueeLayer.Add(marqueeBox);
            root.Add(marqueeLayer);
        }

        private void OnItemListPointerDownDragDrop(PointerDownEvent evt) {
            if (evt.button != 0) {
                return;
            }

            VisualElement clickedElement = evt.target as VisualElement;
            if (clickedElement == null) {
                return;
            }

            VisualElement entryElement = FindEntryElement(clickedElement);

            pointerDownEntryPath = entryElement != null
                ? entryElement.userData as string ?? string.Empty
                : string.Empty;

            pointerDownRootPosition = root.WorldToLocal(evt.position);
            pointerCurrentRootPosition = pointerDownRootPosition;
            isPointerDownInItemList = true;
            isDraggingSelection = false;
            dragHoverFolderPath = string.Empty;

            if (entryElement == null) {
                BeginMarqueeSelection(pointerDownRootPosition);
            }

            root.CapturePointer(evt.pointerId);
        }

        private void OnRootPointerMove(PointerMoveEvent evt) {
            if (!isPointerDownInItemList) {
                return;
            }

            pointerCurrentRootPosition = root.WorldToLocal(evt.position);

            if (isMarqueeSelecting) {
                UpdateMarqueeSelection(pointerCurrentRootPosition);
                evt.StopPropagation();
                return;
            }

            if (!isDraggingSelection &&
                !string.IsNullOrWhiteSpace(pointerDownEntryPath) &&
                selectedPaths.Contains(ComputerPath.Normalize(pointerDownEntryPath)) &&
                Vector2.Distance(pointerCurrentRootPosition, pointerDownRootPosition) >= DragStartDistance) {
                isDraggingSelection = true;
                HideContextMenu();
            }

            if (!isDraggingSelection) {
                return;
            }

            UpdateDragHover(pointerCurrentRootPosition);
            evt.StopPropagation();
        }

        private void OnRootPointerUp(PointerUpEvent evt) {
            if (!isPointerDownInItemList) {
                return;
            }

            if (root.HasPointerCapture(evt.pointerId)) {
                root.ReleasePointer(evt.pointerId);
            }

            if (isMarqueeSelecting) {
                EndMarqueeSelection();
                ResetPointerInteractionState();
                evt.StopPropagation();
                return;
            }

            if (isDraggingSelection) {
                CompleteDragDrop();
                ResetPointerInteractionState();
                evt.StopPropagation();
                return;
            }

            ResetPointerInteractionState();
        }

        private void OnRootPointerCaptureOut(PointerCaptureOutEvent evt) {
            ClearDropHover();
            EndMarqueeSelection();
            ResetPointerInteractionState();
        }

        private void ResetPointerInteractionState() {
            isPointerDownInItemList = false;
            isDraggingSelection = false;
            pointerDownEntryPath = string.Empty;
            dragHoverFolderPath = string.Empty;
        }

        private void BeginMarqueeSelection(Vector2 startPosition) {
            InitializeMarquee();

            isMarqueeSelecting = true;
            marqueeLayer.style.display = DisplayStyle.Flex;
            marqueeBox.style.display = DisplayStyle.Flex;
            marqueeBox.style.left = startPosition.x;
            marqueeBox.style.top = startPosition.y;
            marqueeBox.style.width = 0;
            marqueeBox.style.height = 0;

            HideContextMenu();
        }

        private void UpdateMarqueeSelection(Vector2 currentPosition) {
            float minX = Mathf.Min(pointerDownRootPosition.x, currentPosition.x);
            float minY = Mathf.Min(pointerDownRootPosition.y, currentPosition.y);
            float maxX = Mathf.Max(pointerDownRootPosition.x, currentPosition.x);
            float maxY = Mathf.Max(pointerDownRootPosition.y, currentPosition.y);

            marqueeBox.style.left = minX;
            marqueeBox.style.top = minY;
            marqueeBox.style.width = maxX - minX;
            marqueeBox.style.height = maxY - minY;

            Rect marqueeRect = new Rect(minX, minY, maxX - minX, maxY - minY);

            selectedPaths.Clear();

            for (int i = 0; i < itemList.childCount; i++) {
                if (itemList[i] is not FileSystemEntryElement entryElement) {
                    continue;
                }

                string childPath = entryElement.userData as string;
                if (string.IsNullOrWhiteSpace(childPath)) {
                    continue;
                }

                Rect entryRect = GetElementRectInRoot(entryElement);

                if (entryRect.Overlaps(marqueeRect, true)) {
                    selectedPaths.Add(ComputerPath.Normalize(childPath));
                }
            }

            if (selectedPaths.Count > 0) {
                selectionAnchorPath = GetPrimarySelectedPath();
            }

            RefreshSelectionVisuals();
            SetStatus(BuildSelectionStatusText(GetCurrentDirectory()));
        }

        private void EndMarqueeSelection() {
            isMarqueeSelecting = false;

            if (marqueeLayer != null) {
                marqueeLayer.style.display = DisplayStyle.None;
            }

            if (marqueeBox != null) {
                marqueeBox.style.display = DisplayStyle.None;
            }
        }

        private void UpdateDragHover(Vector2 rootPosition) {
            ClearDropHover();

            FileSystemEntryElement targetEntry = FindEntryElementAtRootPosition(rootPosition);
            if (targetEntry == null) {
                return;
            }

            string targetPath = targetEntry.userData as string;
            if (string.IsNullOrWhiteSpace(targetPath)) {
                return;
            }

            StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
            DirectoryEntryState targetDirectory = device.GetDirectory(targetPath);

            if (targetDirectory == null) {
                return;
            }

            if (selectedPaths.Contains(ComputerPath.Normalize(targetPath))) {
                return;
            }

            dragHoverFolderPath = ComputerPath.Normalize(targetPath);
            targetEntry.AddToClassList("file-explorer-drop-target");
        }

        private void ClearDropHover() {
            if (!string.IsNullOrWhiteSpace(dragHoverFolderPath)) {
                for (int i = 0; i < itemList.childCount; i++) {
                    if (itemList[i] is not FileSystemEntryElement entryElement) {
                        continue;
                    }

                    string childPath = entryElement.userData as string;
                    if (!string.Equals(ComputerPath.Normalize(childPath), dragHoverFolderPath, StringComparison.Ordinal)) {
                        continue;
                    }

                    entryElement.RemoveFromClassList("file-explorer-drop-target");
                }
            }

            dragHoverFolderPath = string.Empty;
        }

        private void CompleteDragDrop() {
            string dropFolderPath = dragHoverFolderPath;
            ClearDropHover();

            if (string.IsNullOrWhiteSpace(dropFolderPath) || selectedPaths.Count == 0) {
                return;
            }

            StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
            string actingAccountId = _program.RuntimeContext.SecurityContext.EffectiveUser != null
                ? _program.RuntimeContext.SecurityContext.EffectiveUser.Id
                : string.Empty;
            bool actingAsRoot = _program.RuntimeContext.SecurityContext.IsRoot ||
                                _program.RuntimeContext.SecurityContext.Elevated;

            List<string> movedPaths = new List<string>(selectedPaths);
            int movedCount = 0;

            for (int i = 0; i < movedPaths.Count; i++) {
                string sourcePath = ComputerPath.Normalize(movedPaths[i]);

                if (string.Equals(sourcePath, dropFolderPath, StringComparison.Ordinal)) {
                    continue;
                }

                if (dropFolderPath.StartsWith(sourcePath + "/", StringComparison.Ordinal)) {
                    continue;
                }

                string destinationPath = ComputerPath.Combine(dropFolderPath, ComputerPath.GetFileName(sourcePath));
                if (string.Equals(sourcePath, destinationPath, StringComparison.Ordinal)) {
                    continue;
                }

                if (device.GetFile(sourcePath) is FileEntryState sourceFile) {
                    if (MoveFileEntry(device, sourceFile, sourcePath, dropFolderPath, destinationPath, actingAccountId, actingAsRoot)) {
                        movedCount++;
                    }

                    continue;
                }

                if (device.GetDirectory(sourcePath) is DirectoryEntryState sourceDirectory) {
                    if (MoveDirectoryEntry(device, sourceDirectory, sourcePath, dropFolderPath)) {
                        movedCount++;
                    }
                }
            }

            selectedPaths.Clear();
            OpenPath(currentPath, false);
            SetStatus("Moved " + movedCount + " item(s).");
        }

        private static bool MoveFileEntry(
            StorageDeviceState device,
            FileEntryState sourceFile,
            string sourcePath,
            string destinationFolderPath,
            string destinationPath,
            string actingAccountId,
            bool actingAsRoot
        ) {
            if (device.GetFile(destinationPath) != null || device.GetDirectory(destinationPath) != null) {
                return false;
            }

            string sourceParentPath = ComputerPath.GetDirectoryName(sourcePath);
            DirectoryEntryState sourceParent = device.GetDirectory(sourceParentPath);
            DirectoryEntryState destinationParent = device.GetDirectory(destinationFolderPath);

            if (sourceParent == null || destinationParent == null) {
                return false;
            }

            FileEntryState removed = sourceParent.RemoveFile(sourceFile.GetFileName());
            if (removed == null) {
                return false;
            }

            string originalName = removed.GetFileName();
            removed.SetFileName(ComputerPath.GetFileName(destinationPath));

            if (destinationParent.AddFile(removed) != null) {
                return true;
            }

            removed.SetFileName(originalName);
            sourceParent.AddFile(removed);
            return false;
        }

        private static bool MoveDirectoryEntry(
            StorageDeviceState device,
            DirectoryEntryState sourceDirectory,
            string sourcePath,
            string destinationFolderPath
        ) {
            string destinationPath = ComputerPath.Combine(destinationFolderPath, sourceDirectory.Name);

            if (device.GetFile(destinationPath) != null || device.GetDirectory(destinationPath) != null) {
                return false;
            }

            string sourceParentPath = ComputerPath.GetDirectoryName(sourcePath);
            DirectoryEntryState sourceParent = device.GetDirectory(sourceParentPath);
            DirectoryEntryState destinationParent = device.GetDirectory(destinationFolderPath);

            if (sourceParent == null || destinationParent == null) {
                return false;
            }

            DirectoryEntryState removed = sourceParent.RemoveDirectory(sourceDirectory.Name);
            if (removed == null) {
                return false;
            }

            if (destinationParent.AddDirectory(removed) != null) {
                return true;
            }

            sourceParent.AddDirectory(removed);
            return false;
        }

        private FileSystemEntryElement FindEntryElementAtRootPosition(Vector2 rootPosition) {
            for (int i = itemList.childCount - 1; i >= 0; i--) {
                if (itemList[i] is not FileSystemEntryElement entryElement) {
                    continue;
                }

                Rect entryRect = GetElementRectInRoot(entryElement);
                if (entryRect.Contains(rootPosition)) {
                    return entryElement;
                }
            }

            return null;
        }

        private Rect GetElementRectInRoot(VisualElement element) {
            Vector2 topLeft = root.WorldToLocal(element.worldBound.position);
            return new Rect(topLeft, element.worldBound.size);
        }
    }
}
