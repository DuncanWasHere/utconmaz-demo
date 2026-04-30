using UnityEditor;
using UnityEngine;

namespace Utconmaz.Computers.Editor {
    [CustomEditor(typeof(ComputerDevice))]
    public sealed class NetworkDeviceEditor : UnityEditor.Editor {
        public override void OnInspectorGUI() {
            serializedObject.Update();

            DrawDefaultInspector();

            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Connection Tools", EditorStyles.boldLabel);

            EditorGUILayout.HelpBox(
                "Edit connections freely, then click Apply Connection Sync to mirror direct links, remove stale reverse links, and clean duplicates.",
                MessageType.Info
            );

            using (new EditorGUILayout.HorizontalScope()) {
                if (GUILayout.Button("Normalize This Device")) {
                    NormalizeSelectedDevices();
                }

                if (GUILayout.Button("Apply Connection Sync")) {
                    ApplySyncToSelectedDevices();
                }
            }
        }

        private void NormalizeSelectedDevices() {
            var targetsToEdit = targets;

            for (var i = 0; i < targetsToEdit.Length; i++) {
                var device = targetsToEdit[i] as ComputerDevice;
                if (device == null) {
                    continue;
                }

                Undo.RecordObject(device, "Normalize Network Device Connections");
                var changed = device.NormalizeConnections();

                if (changed) {
                    EditorUtility.SetDirty(device);
                }
            }

            AssetDatabase.SaveAssets();
        }

        private void ApplySyncToSelectedDevices() {
            var targetsToEdit = targets;

            for (var i = 0; i < targetsToEdit.Length; i++) {
                var device = targetsToEdit[i] as ComputerDevice;
                if (device == null) {
                    continue;
                }

                Undo.RecordObject(device, "Apply Network Device Connection Sync");
                device.ApplyConnectionSync();
                EditorUtility.SetDirty(device);
            }

            AssetDatabase.SaveAssets();
        }
    }
}