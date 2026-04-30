#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace Utconmaz.Characters.Editor {
    [CustomEditor(typeof(ActorStats))]
    public sealed class StatsDrawer : UnityEditor.Editor {
        private SerializedProperty statsProperty;
        private bool statsExpanded = true;

        private void OnEnable() {
            statsProperty = serializedObject.FindProperty("stats");
        }

        public override void OnInspectorGUI() {
            serializedObject.Update();

            EnsureStatsList(statsProperty);

            DrawPropertiesExcluding(serializedObject, "m_Script", "stats");

            EditorGUILayout.Space(6f);
            statsExpanded = EditorGUILayout.Foldout(statsExpanded, "Authored Actor Stats", true);

            if (statsExpanded) {
                EditorGUI.indentLevel++;

                for (int i = 0; i < statsProperty.arraySize; i++) {
                    SerializedProperty element = statsProperty.GetArrayElementAtIndex(i);
                    SerializedProperty statIdProperty = element.FindPropertyRelative("statId");
                    SerializedProperty baseValueProperty = element.FindPropertyRelative("baseValue");

                    StatId statId = (StatId)statIdProperty.enumValueIndex;

                    EditorGUI.BeginChangeCheck();
                    float value = EditorGUILayout.FloatField(statId.ToString(), baseValueProperty.floatValue);

                    if (EditorGUI.EndChangeCheck()) {
                        baseValueProperty.floatValue = Mathf.Max(0f, value);
                    }
                }

                EditorGUI.indentLevel--;
            }

            serializedObject.ApplyModifiedProperties();
        }

        private static void EnsureStatsList(SerializedProperty statsProperty) {
            StatId[] ids = (StatId[])Enum.GetValues(typeof(StatId));

            for (int i = 0; i < ids.Length; i++) {
                StatId id = ids[i];

                if (!IsAuthoredActorStat(id)) {
                    continue;
                }

                int existingIndex = FindStatIndex(statsProperty, id);

                if (existingIndex >= 0) {
                    SerializedProperty existing = statsProperty.GetArrayElementAtIndex(existingIndex);
                    existing.FindPropertyRelative("wholeNumber").boolValue = true;
                    continue;
                }

                int newIndex = statsProperty.arraySize;
                statsProperty.InsertArrayElementAtIndex(newIndex);

                SerializedProperty element = statsProperty.GetArrayElementAtIndex(newIndex);
                element.FindPropertyRelative("statId").enumValueIndex = (int)id;
                element.FindPropertyRelative("baseValue").floatValue = 0f;
                element.FindPropertyRelative("wholeNumber").boolValue = true;
            }

            for (int i = statsProperty.arraySize - 1; i >= 0; i--) {
                SerializedProperty element = statsProperty.GetArrayElementAtIndex(i);
                StatId id = (StatId)element.FindPropertyRelative("statId").enumValueIndex;

                if (!IsAuthoredActorStat(id)) {
                    statsProperty.DeleteArrayElementAtIndex(i);
                }
            }

            SortStats(statsProperty);
        }

        private static int FindStatIndex(SerializedProperty statsProperty, StatId id) {
            for (int i = 0; i < statsProperty.arraySize; i++) {
                SerializedProperty element = statsProperty.GetArrayElementAtIndex(i);
                StatId currentId = (StatId)element.FindPropertyRelative("statId").enumValueIndex;

                if (currentId == id) {
                    return i;
                }
            }

            return -1;
        }

        private static void SortStats(SerializedProperty statsProperty) {
            for (int i = 0; i < statsProperty.arraySize - 1; i++) {
                for (int j = i + 1; j < statsProperty.arraySize; j++) {
                    SerializedProperty left = statsProperty.GetArrayElementAtIndex(i);
                    SerializedProperty right = statsProperty.GetArrayElementAtIndex(j);

                    int leftId = left.FindPropertyRelative("statId").enumValueIndex;
                    int rightId = right.FindPropertyRelative("statId").enumValueIndex;

                    if (leftId > rightId) {
                        statsProperty.MoveArrayElement(j, i);
                    }
                }
            }
        }

        private static bool IsAuthoredActorStat(StatId statId) {
            switch (statId) {
                case StatId.Health:
                case StatId.MaxHealth:
                case StatId.Stamina:
                case StatId.MaxStamina:
                case StatId.MoveSpeed:
                    return false;

                default:
                    return true;
            }
        }
    }
}
#endif
