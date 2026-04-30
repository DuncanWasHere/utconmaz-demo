#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace Utconmaz.Editor {
    public static class EditorSelectionShortcuts {
        [Shortcut("UTCONMAZ/Deselect Selection", KeyCode.D)]
        private static void DeselectSelection() {
            if (EditorGUIUtility.editingTextField) {
                return;
            }

            Selection.objects = Array.Empty<UnityEngine.Object>();
        }
    }
}
#endif
