#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Utconmaz.Core {
    [CustomPropertyDrawer(typeof(PersistentObjectReference))]
    public sealed class PersistentObjectReferenceDrawer : PropertyDrawer {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            SerializedProperty guid = property.FindPropertyRelative("guid");
            PersistentObject currentObject = ResolveCurrentObject(guid.stringValue);

            Rect objectRect = position;
            objectRect.width = position.width * 0.55f;

            Rect guidRect = position;
            guidRect.xMin = objectRect.xMax + 4f;

            EditorGUI.BeginProperty(position, label, property);

            EditorGUI.BeginChangeCheck();

            Object selected = EditorGUI.ObjectField(
                objectRect,
                label,
                currentObject,
                typeof(PersistentObject),
                true
            );

            if (EditorGUI.EndChangeCheck()) {
                PersistentObject selectedObject = selected as PersistentObject;
                guid.stringValue = selectedObject != null ? selectedObject.Guid : null;
            }

            using (new EditorGUI.DisabledScope(true)) {
                string display = currentObject != null
                    ? currentObject.name + FormatStringId(currentObject)
                    : guid.stringValue;

                EditorGUI.TextField(guidRect, display);
            }

            EditorGUI.EndProperty();
        }

        private static string FormatStringId(PersistentObject persistentObject) {
            return string.IsNullOrWhiteSpace(persistentObject.StringId)
                ? string.Empty
                : " [" + persistentObject.StringId + "]";
        }

        private static PersistentObject ResolveCurrentObject(string guid) {
            if (string.IsNullOrWhiteSpace(guid)) {
                return null;
            }

            PersistentObject[] objects = Object.FindObjectsByType<PersistentObject>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

            for (int i = 0; i < objects.Length; i++) {
                if (objects[i].Guid == guid) {
                    return objects[i];
                }
            }

            return null;
        }
    }
}
#endif
