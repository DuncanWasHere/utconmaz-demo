#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Utconmaz.Characters {
    [CustomPropertyDrawer(typeof(NpcAiPackageLocation))]
    public sealed class NpcAiPackageLocationDrawer : PropertyDrawer {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
            SerializedProperty mode = property.FindPropertyRelative("mode");
            NpcAiPackageLocationMode locationMode = (NpcAiPackageLocationMode)mode.enumValueIndex;

            int lineCount = locationMode switch {
                NpcAiPackageLocationMode.PersistentReference => 2,
                NpcAiPackageLocationMode.Tag => 2,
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

            NpcAiPackageLocationMode locationMode = (NpcAiPackageLocationMode)mode.enumValueIndex;

            line.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

            switch (locationMode) {
                case NpcAiPackageLocationMode.PersistentReference:
                    EditorGUI.PropertyField(line, persistentReference);
                    break;

                case NpcAiPackageLocationMode.Tag:
                    EditorGUI.PropertyField(line, tag);
                    break;
            }

            EditorGUI.EndProperty();
        }
    }
}
#endif
