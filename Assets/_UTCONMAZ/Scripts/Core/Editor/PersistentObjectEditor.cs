#if UNITY_EDITOR
using UnityEditor;

namespace Utconmaz.Core {
    [CustomEditor(typeof(PersistentObject))]
    public sealed class PersistentObjectEditor : Editor {
        public override void OnInspectorGUI() {
            PersistentObject persistentObject = (PersistentObject)target;

            EditorGUILayout.LabelField("Guid", persistentObject.Guid);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("stringId"));

            serializedObject.ApplyModifiedProperties();
        }
    }
}
#endif
