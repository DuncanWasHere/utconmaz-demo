using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Utconmaz.Items.Editor {
    [CustomPropertyDrawer(typeof(InventoryData))]
    public sealed class InventoryDataPropertyDrawer : PropertyDrawer {
        private const float VerticalGap = 4f;
        private const float RowHeight = 22f;
        private const float HeaderHeight = 22f;
        private const float ButtonWidth = 24f;
        private const int MaxVisibleRows = 10;

        private static readonly Dictionary<string, int> SelectedIndices = new();
        private static readonly Dictionary<string, Vector2> ScrollPositions = new();
        private static readonly Dictionary<string, int> DraggedIndices = new();

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            EditorGUI.BeginProperty(position, label, property);

            SerializedProperty capacityProperty = property.FindPropertyRelative("capacity");
            SerializedProperty entriesProperty = property.FindPropertyRelative("entries");

            string key = GetKey(property);
            int selectedIndex = GetSelectedIndex(key, entriesProperty.arraySize);

            EditorGUI.indentLevel++;

            float y = position.y;

            float capacityHeight = EditorGUI.GetPropertyHeight(capacityProperty, true);
            Rect capacityRect = new(position.x, y, position.width, capacityHeight);
            EditorGUI.PropertyField(capacityRect, capacityProperty, true);
            capacityProperty.intValue = Mathf.Max(1, capacityProperty.intValue);
            y += capacityHeight + VerticalGap;

            Rect headerRect = new(position.x, y, position.width, HeaderHeight);
            DrawHeader(headerRect, entriesProperty, key);
            y += HeaderHeight;

            Rect columnHeaderRect = new(position.x, y, position.width, HeaderHeight);
            DrawColumnHeaders(columnHeaderRect);
            y += HeaderHeight;

            selectedIndex = GetSelectedIndex(key, entriesProperty.arraySize);
            HandleKeyboardReorder(key, entriesProperty, selectedIndex);

            Rect listRect = new(position.x, y, position.width, GetVisibleListHeight(entriesProperty));
            DrawList(listRect, entriesProperty, key, selectedIndex);
            HandleAssetDrop(listRect, entriesProperty, key);
            y += listRect.height + VerticalGap;

            selectedIndex = GetSelectedIndex(key, entriesProperty.arraySize);

            if (selectedIndex >= 0 && selectedIndex < entriesProperty.arraySize) {
                SerializedProperty entryProperty = entriesProperty.GetArrayElementAtIndex(selectedIndex);
                SerializedProperty stackProperty = entryProperty.FindPropertyRelative("stack");
                SerializedProperty cellIndexProperty = entryProperty.FindPropertyRelative("cellIndex");

                cellIndexProperty.intValue = Mathf.Max(0, cellIndexProperty.intValue);
                ItemStackEditorFields.Normalize(stackProperty);

                Rect detailsHeaderRect = new(position.x, y, position.width, HeaderHeight);
                EditorGUI.LabelField(detailsHeaderRect, "Selected Stack", EditorStyles.boldLabel);
                y += HeaderHeight;

                Rect stackRect = new(position.x, y, position.width, ItemStackEditorFields.GetHeight(stackProperty));
                ItemStackEditorFields.Draw(stackRect, stackProperty);
            }

            EditorGUI.indentLevel--;
            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
            SerializedProperty capacityProperty = property.FindPropertyRelative("capacity");
            SerializedProperty entriesProperty = property.FindPropertyRelative("entries");

            float height = 0f;
            height += EditorGUI.GetPropertyHeight(capacityProperty, true) + VerticalGap;
            height += HeaderHeight;
            height += HeaderHeight;
            height += GetVisibleListHeight(entriesProperty) + VerticalGap;

            string key = GetKey(property);
            int selectedIndex = GetSelectedIndex(key, entriesProperty.arraySize);

            if (selectedIndex >= 0 && selectedIndex < entriesProperty.arraySize) {
                SerializedProperty entryProperty = entriesProperty.GetArrayElementAtIndex(selectedIndex);
                SerializedProperty stackProperty = entryProperty.FindPropertyRelative("stack");

                height += HeaderHeight;
                height += ItemStackEditorFields.GetHeight(stackProperty);
            }

            return height;
        }

        private static void DrawHeader(Rect rect, SerializedProperty entriesProperty, string key) {
            Rect labelRect = new(rect.x, rect.y + 2f, rect.width - ButtonWidth * 2f - 6f, EditorGUIUtility.singleLineHeight);
            Rect addRect = new(labelRect.xMax + 2f, rect.y, ButtonWidth, EditorGUIUtility.singleLineHeight);
            Rect removeRect = new(addRect.xMax + 2f, rect.y, ButtonWidth, EditorGUIUtility.singleLineHeight);

            EditorGUI.LabelField(labelRect, "Item Stacks (" + entriesProperty.arraySize + ")", EditorStyles.boldLabel);

            if (GUI.Button(addRect, "+")) {
                int index = AddEntry(entriesProperty, null);
                SelectedIndices[key] = index;
                ScrollToSelected(key, entriesProperty.arraySize, index);
                GUI.changed = true;
            }

            using (new EditorGUI.DisabledScope(entriesProperty.arraySize == 0)) {
                if (GUI.Button(removeRect, "-")) {
                    int selectedIndex = GetSelectedIndex(key, entriesProperty.arraySize);

                    if (selectedIndex >= 0 && selectedIndex < entriesProperty.arraySize) {
                        entriesProperty.DeleteArrayElementAtIndex(selectedIndex);
                        SelectedIndices[key] = Mathf.Clamp(selectedIndex, 0, entriesProperty.arraySize - 1);
                        GUI.changed = true;
                    }
                }
            }
        }

        private static void DrawColumnHeaders(Rect rect) {
            SplitRow(rect, out Rect itemRect, out Rect quantityRect, out Rect conditionRect, out Rect ammoRect);

            GUIStyle style = new(EditorStyles.miniBoldLabel) {
                alignment = TextAnchor.MiddleLeft
            };

            EditorGUI.DrawRect(rect, new Color(0.13f, 0.13f, 0.13f, 1f));
            EditorGUI.LabelField(itemRect, "Item", style);
            EditorGUI.LabelField(quantityRect, "Qty", style);
            EditorGUI.LabelField(conditionRect, "Cond", style);
            EditorGUI.LabelField(ammoRect, "Ammo", style);
        }

        private static void DrawList(Rect rect, SerializedProperty entriesProperty, string key, int selectedIndex) {
            if (entriesProperty.arraySize == 0) {
                Rect emptyRect = new(rect.x + 6f, rect.y + 2f, rect.width - 12f, EditorGUIUtility.singleLineHeight);
                EditorGUI.DrawRect(rect, new Color(0.15f, 0.15f, 0.15f, 1f));
                EditorGUI.LabelField(emptyRect, "Drag item assets here or press +.");
                return;
            }

            if (!ScrollPositions.ContainsKey(key)) {
                ScrollPositions[key] = Vector2.zero;
            }

            Rect viewRect = new(rect.x, rect.y, rect.width, entriesProperty.arraySize * RowHeight);
            bool needsScroll = entriesProperty.arraySize > MaxVisibleRows;

            if (needsScroll) {
                ScrollPositions[key] = GUI.BeginScrollView(rect, ScrollPositions[key], viewRect);
                DrawRows(viewRect, entriesProperty, key, selectedIndex, true);
                GUI.EndScrollView();
                return;
            }

            DrawRows(rect, entriesProperty, key, selectedIndex, false);
        }

        private static void DrawRows(Rect rect, SerializedProperty entriesProperty, string key, int selectedIndex, bool scrollView) {
            Event currentEvent = Event.current;

            for (int i = 0; i < entriesProperty.arraySize; i++) {
                SerializedProperty entryProperty = entriesProperty.GetArrayElementAtIndex(i);
                SerializedProperty stackProperty = entryProperty.FindPropertyRelative("stack");
                SerializedProperty cellIndexProperty = entryProperty.FindPropertyRelative("cellIndex");

                cellIndexProperty.intValue = Mathf.Max(0, cellIndexProperty.intValue);
                ItemStackEditorFields.Normalize(stackProperty);

                Rect rowRect = new(rect.x, rect.y + i * RowHeight, rect.width, RowHeight);
                bool selected = i == selectedIndex;

                Color rowColor = selected
                    ? new Color(0.24f, 0.34f, 0.52f, 1f)
                    : i % 2 == 0
                        ? new Color(0.19f, 0.19f, 0.19f, 1f)
                        : new Color(0.155f, 0.155f, 0.155f, 1f);

                EditorGUI.DrawRect(rowRect, rowColor);

                SplitRow(rowRect, out Rect itemRect, out Rect quantityRect, out Rect conditionRect, out Rect ammoRect);

                InventoryRowSummary summary = GetRowSummary(stackProperty);

                GUIStyle itemStyle = new(EditorStyles.label) {
                    alignment = TextAnchor.MiddleLeft,
                    fontStyle = selected ? FontStyle.Bold : FontStyle.Normal
                };

                GUIStyle valueStyle = new(EditorStyles.label) {
                    alignment = TextAnchor.MiddleLeft
                };

                EditorGUI.LabelField(itemRect, summary.Item, itemStyle);
                EditorGUI.LabelField(quantityRect, summary.Quantity, valueStyle);
                EditorGUI.LabelField(conditionRect, summary.Condition, valueStyle);
                EditorGUI.LabelField(ammoRect, summary.Ammo, valueStyle);

                HandleRowMouse(key, entriesProperty, i, rowRect, currentEvent);
            }

            if (scrollView) {
                return;
            }

            Rect bottomLine = new(rect.x, rect.y + entriesProperty.arraySize * RowHeight, rect.width, 1f);
            EditorGUI.DrawRect(bottomLine, new Color(0.10f, 0.10f, 0.10f, 1f));
        }

        private static void HandleAssetDrop(Rect dropRect, SerializedProperty entriesProperty, string key) {
            Event currentEvent = Event.current;

            if (!dropRect.Contains(currentEvent.mousePosition)) {
                return;
            }

            bool hasItem = false;

            for (int i = 0; i < DragAndDrop.objectReferences.Length; i++) {
                if (DragAndDrop.objectReferences[i] is Item) {
                    hasItem = true;
                    break;
                }
            }

            if (!hasItem) {
                return;
            }

            if (currentEvent.type == EventType.DragUpdated) {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                currentEvent.Use();
                return;
            }

            if (currentEvent.type != EventType.DragPerform) {
                return;
            }

            DragAndDrop.AcceptDrag();

            int lastAddedIndex = -1;

            for (int i = 0; i < DragAndDrop.objectReferences.Length; i++) {
                if (DragAndDrop.objectReferences[i] is not Item item) {
                    continue;
                }

                lastAddedIndex = AddEntry(entriesProperty, item);
            }

            if (lastAddedIndex >= 0) {
                SelectedIndices[key] = lastAddedIndex;
                ScrollToSelected(key, entriesProperty.arraySize, lastAddedIndex);
                GUI.changed = true;
            }

            currentEvent.Use();
        }

        private static void HandleRowMouse(string key, SerializedProperty entriesProperty, int index, Rect rowRect, Event currentEvent) {
            if (!rowRect.Contains(currentEvent.mousePosition)) {
                return;
            }

            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0) {
                SelectedIndices[key] = index;
                DraggedIndices[key] = index;
                GUI.changed = true;
                currentEvent.Use();
                return;
            }

            if (currentEvent.type == EventType.MouseDrag && DraggedIndices.TryGetValue(key, out int draggedIndex)) {
                int targetIndex = Mathf.Clamp(index, 0, entriesProperty.arraySize - 1);

                if (draggedIndex != targetIndex) {
                    entriesProperty.MoveArrayElement(draggedIndex, targetIndex);
                    DraggedIndices[key] = targetIndex;
                    SelectedIndices[key] = targetIndex;
                    GUI.changed = true;
                    currentEvent.Use();
                }

                return;
            }

            if (currentEvent.type == EventType.MouseUp) {
                DraggedIndices.Remove(key);
            }
        }

        private static void HandleKeyboardReorder(string key, SerializedProperty entriesProperty, int selectedIndex) {
            Event currentEvent = Event.current;

            if (currentEvent.type != EventType.KeyDown || selectedIndex < 0 || selectedIndex >= entriesProperty.arraySize) {
                return;
            }

            if (currentEvent.keyCode == KeyCode.LeftArrow && selectedIndex > 0) {
                entriesProperty.MoveArrayElement(selectedIndex, selectedIndex - 1);
                SelectedIndices[key] = selectedIndex - 1;
                ScrollToSelected(key, entriesProperty.arraySize, selectedIndex - 1);
                GUI.changed = true;
                currentEvent.Use();
                return;
            }

            if (currentEvent.keyCode == KeyCode.RightArrow && selectedIndex < entriesProperty.arraySize - 1) {
                entriesProperty.MoveArrayElement(selectedIndex, selectedIndex + 1);
                SelectedIndices[key] = selectedIndex + 1;
                ScrollToSelected(key, entriesProperty.arraySize, selectedIndex + 1);
                GUI.changed = true;
                currentEvent.Use();
            }
        }

        private static void SplitRow(
            Rect rect,
            out Rect itemRect,
            out Rect quantityRect,
            out Rect conditionRect,
            out Rect ammoRect
        ) {
            float padding = 8f;
            float quantityWidth = 44f;
            float conditionWidth = 54f;
            float ammoWidth = 150f;

            itemRect = new Rect(
                rect.x + padding,
                rect.y + 3f,
                rect.width - quantityWidth - conditionWidth - ammoWidth - padding * 4f,
                EditorGUIUtility.singleLineHeight
            );

            quantityRect = new Rect(
                itemRect.xMax + padding,
                rect.y + 3f,
                quantityWidth,
                EditorGUIUtility.singleLineHeight
            );

            conditionRect = new Rect(
                quantityRect.xMax + padding,
                rect.y + 3f,
                conditionWidth,
                EditorGUIUtility.singleLineHeight
            );

            ammoRect = new Rect(
                conditionRect.xMax + padding,
                rect.y + 3f,
                ammoWidth,
                EditorGUIUtility.singleLineHeight
            );
        }

        private static InventoryRowSummary GetRowSummary(SerializedProperty stackProperty) {
            SerializedProperty itemProperty = stackProperty.FindPropertyRelative("item");
            SerializedProperty quantityProperty = stackProperty.FindPropertyRelative("quantity");
            SerializedProperty conditionProperty = stackProperty.FindPropertyRelative("condition");
            SerializedProperty loadedAmmoProperty = stackProperty.FindPropertyRelative("loadedAmmo");

            Item item = itemProperty.objectReferenceValue as Item;

            if (item == null) {
                return new InventoryRowSummary("Empty", "--", "--", "--");
            }

            string itemLabel = GetItemLabel(item);
            string quantity = item is IStackableItem ? Mathf.Max(1, quantityProperty.intValue).ToString() : "--";
            string condition = item is IDegradableItem ? FormatCondition(conditionProperty.floatValue) : "--";
            string ammo = "--";

            if (item is AmmoMagazineItem) {
                ammo = ItemStackEditorFields.GetLoadedAmmoSummary(loadedAmmoProperty);
            }

            return new InventoryRowSummary(itemLabel, quantity, condition, ammo);
        }

        private static string FormatCondition(float value) {
            float condition = value < 0f ? 1f : Mathf.Clamp01(value);
            return Mathf.RoundToInt(condition * 100f) + "%";
        }

        private static float GetVisibleListHeight(SerializedProperty entriesProperty) {
            int rowCount = Mathf.Clamp(entriesProperty.arraySize, 1, MaxVisibleRows);
            return rowCount * RowHeight;
        }

        private static int GetSelectedIndex(string key, int count) {
            if (count <= 0) {
                SelectedIndices[key] = -1;
                return -1;
            }

            if (!SelectedIndices.TryGetValue(key, out int selectedIndex)) {
                selectedIndex = 0;
            }

            selectedIndex = Mathf.Clamp(selectedIndex, 0, count - 1);
            SelectedIndices[key] = selectedIndex;
            return selectedIndex;
        }

        private static void ScrollToSelected(string key, int count, int selectedIndex) {
            if (count <= MaxVisibleRows) {
                return;
            }

            float minimumY = Mathf.Max(0, selectedIndex - MaxVisibleRows + 1) * RowHeight;
            ScrollPositions[key] = new Vector2(0f, minimumY);
        }

        private static int AddEntry(SerializedProperty entriesProperty, Item item) {
            int index = entriesProperty.arraySize;
            entriesProperty.arraySize++;

            entriesProperty.serializedObject.ApplyModifiedProperties();
            entriesProperty.serializedObject.Update();

            SerializedProperty entryProperty = entriesProperty.GetArrayElementAtIndex(index);
            InitializeEntry(entryProperty, item);

            return index;
        }

        private static void InitializeEntry(SerializedProperty entryProperty, Item item) {
            SerializedProperty stackProperty = entryProperty.FindPropertyRelative("stack");
            SerializedProperty cellIndexProperty = entryProperty.FindPropertyRelative("cellIndex");

            SerializedProperty itemProperty = stackProperty.FindPropertyRelative("item");
            SerializedProperty quantityProperty = stackProperty.FindPropertyRelative("quantity");
            SerializedProperty conditionProperty = stackProperty.FindPropertyRelative("condition");
            SerializedProperty loadedAmmoProperty = stackProperty.FindPropertyRelative("loadedAmmo");

            itemProperty.objectReferenceValue = item;
            quantityProperty.intValue = 1;
            conditionProperty.floatValue = item is IDegradableItem ? 1f : -1f;
            ClearLoadedAmmo(loadedAmmoProperty);
            cellIndexProperty.intValue = 0;

            ItemStackEditorFields.Normalize(stackProperty);
        }

        private static void ClearLoadedAmmo(SerializedProperty loadedAmmoProperty) {
            if (loadedAmmoProperty == null) {
                return;
            }

            loadedAmmoProperty.managedReferenceValue = null;
        }

        private static string GetKey(SerializedProperty property) {
            return property.serializedObject.targetObject.GetInstanceID() + ":" + property.propertyPath;
        }

        private static string GetItemLabel(Item item) {
            if (item == null) {
                return "<null>";
            }

            if (!string.IsNullOrWhiteSpace(item.id)) {
                return item.id;
            }

            return item.name;
        }

        private readonly struct InventoryRowSummary {
            public readonly string Item;
            public readonly string Quantity;
            public readonly string Condition;
            public readonly string Ammo;

            public InventoryRowSummary(string item, string quantity, string condition, string ammo) {
                Item = item;
                Quantity = quantity;
                Condition = condition;
                Ammo = ammo;
            }
        }
    }
}
