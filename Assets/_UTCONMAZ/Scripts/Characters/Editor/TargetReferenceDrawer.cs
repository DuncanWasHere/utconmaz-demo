#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Utconmaz.Characters {
    [CustomPropertyDrawer(typeof(TargetReference))]
    public sealed class TargetReferenceDrawer : PropertyDrawer {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
            SerializedProperty mode = property.FindPropertyRelative("mode");
            TargetReferenceMode targetMode = (TargetReferenceMode)mode.enumValueIndex;

            int lineCount = targetMode switch {
                TargetReferenceMode.PersistentReference => 2,
                TargetReferenceMode.Tag => 2,
                _ => 1
            };

            return lineCount * EditorGUIUtility.singleLineHeight +
                   (lineCount - 1) * EditorGUIUtility.standardVerticalSpacing;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            SerializedProperty mode = property.FindPropertyRelative("mode");
            SerializedProperty persistentReference = property.FindPropertyRelative("persistentReference");
            SerializedProperty tag = property.FindPropertyRelative("tag");

            EditorGUI.BeginProperty(position, label, property);

            Rect line = position;
            line.height = EditorGUIUtility.singleLineHeight;

            EditorGUI.PropertyField(line, mode, label);

            TargetReferenceMode targetMode = (TargetReferenceMode)mode.enumValueIndex;

            line.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

            switch (targetMode) {
                case TargetReferenceMode.PersistentReference:
                    EditorGUI.PropertyField(line, persistentReference);
                    break;

                case TargetReferenceMode.Tag:
                    tag.stringValue = EditorGUI.TagField(line, "Tag", tag.stringValue);
                    break;
            }

            EditorGUI.EndProperty();
        }
    }
}
#endif
