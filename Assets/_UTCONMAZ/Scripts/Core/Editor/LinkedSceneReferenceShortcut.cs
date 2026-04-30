#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace Utconmaz.Core {
    public static class LinkedSceneReferenceShortcut {
        [Shortcut("UTCONMAZ/Link Selected Persistent Reference", KeyCode.J)]
        private static void LinkSelectedPersistentReference() {
            GameObject activeObject = Selection.activeGameObject;

            if (activeObject == null) {
                Debug.LogWarning("Linked reference shortcut failed because there is no active selected object.");
                return;
            }

            PersistentObject target = activeObject.GetComponentInParent<PersistentObject>();

            if (target == null) {
                Debug.LogWarning("Linked reference shortcut failed because active object '" + activeObject.name + "' has no PersistentObject.", activeObject);
                return;
            }

            LinkedSceneReference source = FindSourceLinkedReference(activeObject);

            if (source == null) {
                Debug.LogWarning("Linked reference shortcut failed because no other selected object has a LinkedSceneReference.");
                return;
            }

            Undo.RecordObject(source, "Link Persistent Reference");
            source.SetTarget(target);
            EditorUtility.SetDirty(source);

            Debug.Log(
                "Linked '" + source.name + "' to persistent object '" + target.name + "' (" + target.Guid + ").",
                source
            );

            SceneView.RepaintAll();
        }

        private static LinkedSceneReference FindSourceLinkedReference(GameObject activeObject) {
            GameObject[] selectedObjects = Selection.gameObjects;

            for (int i = 0; i < selectedObjects.Length; i++) {
                GameObject selectedObject = selectedObjects[i];

                if (selectedObject == null || selectedObject == activeObject) {
                    continue;
                }

                LinkedSceneReference linkedReference = selectedObject.GetComponentInParent<LinkedSceneReference>();

                if (linkedReference != null) {
                    return linkedReference;
                }
            }

            return null;
        }
    }
}
#endif
