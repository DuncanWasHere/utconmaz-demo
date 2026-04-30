using UnityEditor;

namespace Utconmaz.Items.Editor {
    [CustomEditor(typeof(Inventory))]
    public sealed class InventoryEditor : UnityEditor.Editor {
        private SerializedProperty lootTableProperty;
        private SerializedProperty inventoryDataProperty;

        private void OnEnable() {
            lootTableProperty = serializedObject.FindProperty("lootTable");
            inventoryDataProperty = serializedObject.FindProperty("inventoryData");
        }

        public override void OnInspectorGUI() {
            serializedObject.Update();

            EditorGUILayout.PropertyField(lootTableProperty);

            if (lootTableProperty.objectReferenceValue == null) {
                EditorGUILayout.PropertyField(inventoryDataProperty);
            } else {
                EditorGUILayout.HelpBox(
                    "Inventory contents will be generated from the assigned loot table. Manual inventory data is hidden.",
                    MessageType.Info);
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
