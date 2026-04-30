using System;
using UnityEditor;
using UnityEngine;

namespace Utconmaz.Items.Editor {
    [CustomEditor(typeof(Equipment))]
    public class EquipmentComponentEditor : UnityEditor.Editor {
        private SerializedProperty equippedSlotsProperty;

        private void OnEnable() {
            equippedSlotsProperty = serializedObject.FindProperty("equippedSlots");
        }

        public override void OnInspectorGUI() {
            serializedObject.Update();

            if (equippedSlotsProperty == null) {
                EditorGUILayout.HelpBox(
                    "EquipmentComponentEditor could not find serialized property 'equippedSlots'. Check that the Equipment component still contains a serialized field with that exact name.",
                    MessageType.Error
                );

                serializedObject.ApplyModifiedProperties();
                return;
            }

            DrawEquippedSlots();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawEquippedSlots() {
            EditorGUILayout.LabelField("Equipped Items", EditorStyles.boldLabel);

            int slotCount = Enum.GetValues(typeof(EquipSlot)).Length;

            while (equippedSlotsProperty.arraySize < slotCount) {
                equippedSlotsProperty.InsertArrayElementAtIndex(equippedSlotsProperty.arraySize);
            }

            while (equippedSlotsProperty.arraySize > slotCount) {
                equippedSlotsProperty.DeleteArrayElementAtIndex(equippedSlotsProperty.arraySize - 1);
            }

            for (int i = 0; i < slotCount; i++) {
                SerializedProperty elementProperty = equippedSlotsProperty.GetArrayElementAtIndex(i);
                SerializedProperty slotProperty = elementProperty.FindPropertyRelative("slot");
                SerializedProperty hasItemProperty = elementProperty.FindPropertyRelative("hasItem");
                SerializedProperty stackProperty = elementProperty.FindPropertyRelative("stack");

                slotProperty.enumValueIndex = i;

                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField(((EquipSlot)i).ToString(), EditorStyles.boldLabel);

                using (new EditorGUI.DisabledScope(true)) {
                    EditorGUILayout.PropertyField(slotProperty);
                }

                EditorGUILayout.PropertyField(hasItemProperty, new GUIContent("Has Item"));

                using (new EditorGUI.DisabledScope(!hasItemProperty.boolValue)) {
                    EditorGUILayout.PropertyField(stackProperty, new GUIContent("Stack"), true);
                }

                EditorGUILayout.EndVertical();
            }
        }
    }
}
