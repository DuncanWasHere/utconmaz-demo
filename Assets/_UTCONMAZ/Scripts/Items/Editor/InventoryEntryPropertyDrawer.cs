using UnityEditor;
using UnityEngine;

namespace Utconmaz.Items {
    [CustomPropertyDrawer(typeof(InventoryEntry))]
    public sealed class InventoryEntryPropertyDrawer : PropertyDrawer {
        private const float VerticalGap = 2f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            EditorGUI.BeginProperty(position, label, property);

            SerializedProperty stackProperty = property.FindPropertyRelative("stack");

            Rect foldoutRect = GetLineRect(position, 0);
            property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, label, true);

            if (!property.isExpanded) {
                EditorGUI.EndProperty();
                return;
            }

            EditorGUI.indentLevel++;
            EditorGUI.PropertyField(GetLineRect(position, 1), stackProperty, true);
            EditorGUI.indentLevel--;

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
            if (!property.isExpanded) {
                return EditorGUIUtility.singleLineHeight;
            }

            SerializedProperty stackProperty = property.FindPropertyRelative("stack");
            float stackHeight = EditorGUI.GetPropertyHeight(stackProperty, true);

            return EditorGUIUtility.singleLineHeight + VerticalGap + stackHeight;
        }

        private static Rect GetLineRect(Rect position, int line) {
            float lineHeight = EditorGUIUtility.singleLineHeight;
            float y = position.y + line * (lineHeight + VerticalGap);
            return new Rect(position.x, y, position.width, lineHeight);
        }
    }
}
