using UnityEditor;
using UnityEngine;

namespace Utconmaz.Items.Editor {
    [CustomPropertyDrawer(typeof(LootTableEntry))]
    public class LootTableEntryDrawer : PropertyDrawer {
        private const float Spacing = 2f;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
            var typeProperty = property.FindPropertyRelative("type");
            var type = (LootTableEntryType)typeProperty.enumValueIndex;

            var lineCount = 4;

            if (type == LootTableEntryType.Item) {
                lineCount++;
            }

            return lineCount * EditorGUIUtility.singleLineHeight + (lineCount - 1) * Spacing;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            EditorGUI.BeginProperty(position, label, property);

            var typeProperty = property.FindPropertyRelative("type");
            var itemProperty = property.FindPropertyRelative("item");
            var tableProperty = property.FindPropertyRelative("table");
            var quantityProperty = property.FindPropertyRelative("quantity");
            var conditionProperty = property.FindPropertyRelative("condition");

            var rect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);

            EditorGUI.LabelField(rect, label, EditorStyles.boldLabel);
            rect.y += EditorGUIUtility.singleLineHeight + Spacing;

            EditorGUI.PropertyField(rect, typeProperty);
            rect.y += EditorGUIUtility.singleLineHeight + Spacing;

            var type = (LootTableEntryType)typeProperty.enumValueIndex;

            switch (type) {
                case LootTableEntryType.Item:
                    EditorGUI.PropertyField(rect, itemProperty);
                    rect.y += EditorGUIUtility.singleLineHeight + Spacing;

                    EditorGUI.PropertyField(rect, quantityProperty);
                    rect.y += EditorGUIUtility.singleLineHeight + Spacing;

                    EditorGUI.PropertyField(rect, conditionProperty);

                    tableProperty.objectReferenceValue = null;
                    break;

                case LootTableEntryType.LootTable:
                    EditorGUI.PropertyField(rect, tableProperty);
                    rect.y += EditorGUIUtility.singleLineHeight + Spacing;

                    EditorGUI.PropertyField(rect, quantityProperty);

                    itemProperty.objectReferenceValue = null;
                    conditionProperty.floatValue = 1f;
                    break;
            }

            EditorGUI.EndProperty();
        }
    }
}