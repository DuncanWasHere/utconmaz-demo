using System;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    public sealed class TextEditorWindowController {
        private TextEditorProgramInstance editor;

        private VisualElement root;
        private Label titleLabel;
        private TextField pathField;
        private TextField contentField;
        private Button openButton;
        private Button saveButton;
        private Button saveAsButton;
        private Label statusLabel;

        private StorageDeviceState device;
        private string loadedPath = string.Empty;
        private bool suppressEvents;

        public void Initialize(VisualElement rootElement, TextEditorProgramInstance instance) {
            root = rootElement;
            editor = instance;

            titleLabel = root.Q<Label>("text-editor-title");
            pathField = root.Q<TextField>("text-editor-path");
            contentField = root.Q<TextField>("text-editor-content");
            openButton = root.Q<Button>("text-editor-open");
            saveButton = root.Q<Button>("text-editor-save");
            saveAsButton = root.Q<Button>("text-editor-save-as");
            statusLabel = root.Q<Label>("text-editor-status");

            device = editor.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();

            contentField.multiline = true;

            openButton.clicked += OpenFromPathField;
            saveButton.clicked += SaveLoadedFile;
            saveAsButton.clicked += SaveAsFromPathField;
            contentField.RegisterValueChangedCallback(OnContentChanged);

            SetStatus("Ready.");

            if (!string.IsNullOrWhiteSpace(editor.InitialPath)) {
                pathField.value = editor.InitialPath;
                OpenFile(editor.InitialPath);
            } else {
                UpdateTitle();
            }
        }

        private void OnContentChanged(ChangeEvent<string> evt) {
            if (suppressEvents) {
                return;
            }

            UpdateTitle(true);
            SetStatus("Modified.");
        }

        private void OpenFromPathField() {
            string path = NormalizePath(pathField.value);

            if (string.IsNullOrWhiteSpace(path)) {
                Debug.LogWarning("TextEditorWindowController: Open failed because the path is blank.");
                SetStatus("Open failed: blank path.");
                return;
            }

            OpenFile(path);
        }

        private void SaveLoadedFile() {
            if (string.IsNullOrWhiteSpace(loadedPath)) {
                SaveAsFromPathField();
                return;
            }

            SaveFile(loadedPath, false);
        }

        private void SaveAsFromPathField() {
            string path = NormalizePath(pathField.value);

            if (string.IsNullOrWhiteSpace(path)) {
                Debug.LogWarning("TextEditorWindowController: Save As failed because the path is blank.");
                SetStatus("Save failed: blank path.");
                return;
            }

            SaveFile(path, true);
        }

        private void OpenFile(string path) {
            FileEntryState fileEntry = device.GetFile(path);
            if (fileEntry == null) {
                Debug.LogWarning("TextEditorWindowController: Open failed because file '" + path + "' does not exist.");
                SetStatus("Open failed: file not found.");
                return;
            }

            if (!fileEntry.CanRead(
                    editor.RuntimeContext.SecurityContext.EffectiveUser?.Id,
                    editor.RuntimeContext.SecurityContext.IsRoot || editor.RuntimeContext.SecurityContext.Elevated,
                    editor.RuntimeContext.SecurityContext.IsInGroup
                )) {
                Debug.LogWarning("TextEditorWindowController: Open denied for '" + path + "'.");
                SetStatus("Open failed: permission denied.");
                return;
            }

            if (fileEntry.File is not TextFile textFile) {
                Debug.LogWarning("TextEditorWindowController: Open failed because '" + path + "' is not a TextFile.");
                SetStatus("Open failed: not a text file.");
                return;
            }

            suppressEvents = true;
            loadedPath = path;
            pathField.value = path;
            contentField.value = textFile.textContent ?? string.Empty;
            suppressEvents = false;

            UpdateTitle();
            SetStatus("Opened " + path);
        }

        private void SaveFile(string path, bool allowCreate) {
            string parentPath = ComputerPath.GetDirectoryName(path);
            string fileName = ComputerPath.GetFileName(path);
            DirectoryEntryState parent = device.GetDirectory(parentPath);

            if (parent == null) {
                Debug.LogWarning(
                    "TextEditorWindowController: Save failed because parent directory '" + parentPath + "' does not exist."
                );
                SetStatus("Save failed: parent directory missing.");
                return;
            }

            if (!parent.CanWrite(
                    editor.RuntimeContext.SecurityContext.EffectiveUser?.Id,
                    editor.RuntimeContext.SecurityContext.IsRoot || editor.RuntimeContext.SecurityContext.Elevated,
                    editor.RuntimeContext.SecurityContext.IsInGroup
                )) {
                Debug.LogWarning("TextEditorWindowController: Save denied for '" + path + "'.");
                SetStatus("Save failed: permission denied.");
                return;
            }

            FileEntryState fileEntry = device.GetFile(path);

            if (fileEntry == null) {
                if (!allowCreate) {
                    Debug.LogWarning("TextEditorWindowController: Save failed because file '" + path + "' does not exist.");
                    SetStatus("Save failed: file not found.");
                    return;
                }

                TextFile newFile = ScriptableObject.CreateInstance<TextFile>();
                newFile.name = fileName;
                newFile.textContent = contentField.value ?? string.Empty;
                newFile.size = Encoding.UTF8.GetByteCount(newFile.textContent);
                newFile.hideFlags = HideFlags.HideAndDontSave;

                string ownerAccountId = editor.RuntimeContext.SecurityContext.EffectiveUser != null
                    ? editor.RuntimeContext.SecurityContext.EffectiveUser.Id
                    : string.Empty;

                fileEntry = device.CreateFile(
                    parentPath,
                    newFile,
                    fileName,
                    ownerAccountId,
                    StorageEntryPermissions.DefaultFile()
                );

                if (fileEntry == null) {
                    Debug.LogWarning(
                        "TextEditorWindowController: Save failed because file creation returned null for '" + path + "'."
                    );
                    SetStatus("Save failed: could not create file.");
                    return;
                }

                loadedPath = path;
                pathField.value = path;
                UpdateTitle();
                SetStatus("Saved " + path);
                return;
            }

            if (!fileEntry.CanWrite(
                    editor.RuntimeContext.SecurityContext.EffectiveUser?.Id,
                    editor.RuntimeContext.SecurityContext.IsRoot || editor.RuntimeContext.SecurityContext.Elevated,
                    editor.RuntimeContext.SecurityContext.IsInGroup
                )) {
                Debug.LogWarning("TextEditorWindowController: Save denied for '" + path + "'.");
                SetStatus("Save failed: permission denied.");
                return;
            }

            if (fileEntry.File is not TextFile textFile) {
                Debug.LogWarning("TextEditorWindowController: Save failed because '" + path + "' is not a TextFile.");
                SetStatus("Save failed: not a text file.");
                return;
            }

            textFile.textContent = contentField.value ?? string.Empty;
            textFile.size = Encoding.UTF8.GetByteCount(textFile.textContent);

            loadedPath = path;
            pathField.value = path;
            UpdateTitle();
            SetStatus("Saved " + path);
        }

        private void UpdateTitle(bool modified = false) {
            string label = string.IsNullOrWhiteSpace(loadedPath)
                ? "Untitled"
                : ComputerPath.GetFileName(loadedPath);

            if (modified) {
                label += " *";
            }

            titleLabel.text = label;
        }

        private void SetStatus(string message) {
            statusLabel.text = message ?? string.Empty;
        }

        private static string NormalizePath(string path) {
            if (string.IsNullOrWhiteSpace(path)) {
                return string.Empty;
            }

            return ComputerPath.Normalize(path);
        }
    }
}
