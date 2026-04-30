#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Utconmaz.Core;

namespace Utconmaz.Editor {
    public sealed class ObjectPaletteWindow : EditorWindow {
        private const float DefaultLeftColumnWidth = 220f;
        private const float MinimumLeftColumnWidth = 140f;
        private const float MaximumLeftColumnWidth = 520f;
        private const float SplitterWidth = 4f;

        private const float DefaultPreviewHeight = 270f;
        private const float MinimumPreviewHeight = 140f;
        private const float MinimumTransformPanelHeight = 145f;
        private const float PreviewSplitterHeight = 4f;
        private const float PreviewOrbitSensitivity = 0.4f;
        private const float PreviewZoomSensitivity = 0.08f;
        private const float MinimumPreviewZoom = 0.6f;
        private const float MaximumPreviewZoom = 5f;
        
        private const float FieldHeight = 18f;
        private const float FieldGap = 4f;
        private const float LabelWidth = 44f;
        private const float AxisWidth = 18f;

        private ObjectPalette palette;
        private Vector2 listScroll;
        private int selectedIndex = -1;

        private float leftColumnWidth = DefaultLeftColumnWidth;
        private float previewHeight = DefaultPreviewHeight;
        private bool resizingList;
        private bool resizingPreview;
        private bool autoSave;

        private PreviewRenderUtility previewUtility;
        private readonly List<GameObject> previewObjects = new();
        private GameObject previewObject;
        private GameObject previewGround;
        private Material previewGroundMaterial;
        private Material previewFallbackMaterial;
        private ObjectPalettePlacement previewPlacement;
        private Vector2 previewOrbit = new(25f, -35f);
        private bool draggingPreview;
        private float previewZoom = 2.5f;
        
        [MenuItem("Window/UTCONMAZ/Object Palette")]
        public static void Open() {
            GetWindow<ObjectPaletteWindow>("Object Palette");
        }

        private void OnEnable() {
            SceneView.duringSceneGui += OnSceneGui;
            CreatePreviewUtility();
        }

        private void OnDisable() {
            SceneView.duringSceneGui -= OnSceneGui;
            CleanupPreviewUtility();
        }

        private void OnGUI() {
            HandleWindowDragAndDrop();
            DrawToolbar();

            if (palette == null) {
                EditorGUILayout.HelpBox("Assign, create, or drag in an Object Palette asset.", MessageType.Info);
                return;
            }

            float toolbarHeight = EditorGUIUtility.singleLineHeight + 3f;
            Rect contentRect = new(0f, toolbarHeight, position.width, position.height - toolbarHeight);
            DrawContent(contentRect);
            HandleResizeInput();
        }

        private void DrawToolbar() {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            EditorGUI.BeginChangeCheck();
            palette = (ObjectPalette)EditorGUILayout.ObjectField(palette, typeof(ObjectPalette), false, GUILayout.Width(225f));

            if (EditorGUI.EndChangeCheck()) {
                selectedIndex = Mathf.Clamp(selectedIndex, -1, palette != null ? palette.Entries.Count - 1 : -1);
                RebuildPreview();
            }

            if (GUILayout.Button("Create", EditorStyles.toolbarButton, GUILayout.Width(70f))) {
                CreatePaletteAsset();
            }

            using (new EditorGUI.DisabledScope(palette == null)) {
                if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(55f))) {
                    SavePalette();
                }

                if (GUILayout.Button("Save As", EditorStyles.toolbarButton, GUILayout.Width(70f))) {
                    SavePaletteAs();
                }

                autoSave = GUILayout.Toggle(autoSave, "Autosave", EditorStyles.toolbarButton, GUILayout.Width(75f));

                using (new EditorGUI.DisabledScope(GetSelectedEntry() == null)) {
                    if (GUILayout.Button("Reroll", EditorStyles.toolbarButton, GUILayout.Width(70f))) {
                        float preservedPreviewHeight = previewHeight;
                        RerollPreview();
                        previewHeight = preservedPreviewHeight;
                    }
                }
            }

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawContent(Rect contentRect) {
            leftColumnWidth = Mathf.Clamp(leftColumnWidth, MinimumLeftColumnWidth, Mathf.Min(MaximumLeftColumnWidth, contentRect.width - 220f));

            Rect listRect = new(contentRect.x, contentRect.y, leftColumnWidth, contentRect.height);
            Rect listSplitterRect = new(listRect.xMax, contentRect.y, SplitterWidth, contentRect.height);
            Rect rightRect = new(listSplitterRect.xMax, contentRect.y, contentRect.width - leftColumnWidth - SplitterWidth, contentRect.height);

            DrawEntryList(listRect);
            DrawListSplitter(listSplitterRect);
            DrawSelectedEntryPanel(rightRect);
        }

        private void DrawEntryList(Rect rect) {
                    GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);

            Rect paddedRect = new(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 36f);
            Rect buttonRect = new(rect.x + 4f, rect.yMax - 28f, rect.width - 8f, 24f);

            Rect scrollViewRect = paddedRect;
            Rect contentRect = new(0f, 0f, paddedRect.width - 16f, Mathf.Max(paddedRect.height, palette.Entries.Count * 22f + 4f));

            listScroll = GUI.BeginScrollView(scrollViewRect, listScroll, contentRect, false, true);

            for (int i = 0; i < palette.Entries.Count; i++) {
                Rect itemRect = new(2f, 2f + i * 22f, contentRect.width - 4f, 20f);
                DrawEntryListItem(itemRect, palette.Entries[i], i);
            }

            GUI.EndScrollView();

            HandleEntryListDragAndDrop(rect);

            Rect addRect = new(buttonRect.x, buttonRect.y, (buttonRect.width - 4f) * 0.5f, buttonRect.height);
            Rect removeRect = new(addRect.xMax + 4f, buttonRect.y, addRect.width, buttonRect.height);

            if (GUI.Button(addRect, "Add")) {
                Undo.RecordObject(palette, "Add Object Palette Entry");
                palette.Entries.Add(new ObjectPaletteEntry());
                selectedIndex = palette.Entries.Count - 1;
                MarkPaletteChanged();
                RebuildPreview();
            }

            using (new EditorGUI.DisabledScope(selectedIndex < 0 || selectedIndex >= palette.Entries.Count)) {
                if (GUI.Button(removeRect, "Remove")) {
                    Undo.RecordObject(palette, "Remove Object Palette Entry");
                    palette.Entries.RemoveAt(selectedIndex);
                    selectedIndex = Mathf.Clamp(selectedIndex, -1, palette.Entries.Count - 1);
                    MarkPaletteChanged();
                    RebuildPreview();
                }
            }
        }

        private void DrawEntryListItem(Rect rect, ObjectPaletteEntry entry, int index) {
            Rect toggleRect = new(rect.x, rect.y + 2f, 18f, 18f);
            Rect buttonRect = new(toggleRect.xMax + 2f, rect.y, rect.width - toggleRect.width - 2f, rect.height);

            EditorGUI.BeginChangeCheck();
            entry.enabled = GUI.Toggle(toggleRect, entry.enabled, GUIContent.none);

            bool selected = selectedIndex == index;
            GUIStyle style = selected ? EditorStyles.toolbarButton : GUI.skin.button;

            if (GUI.Button(buttonRect, entry.DisplayName, style)) {
                selectedIndex = index;
                RebuildPreview();
            }

            if (EditorGUI.EndChangeCheck()) {
                MarkPaletteChanged();
            }
        }

        private void DrawListSplitter(Rect rect) {
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeHorizontal);
            EditorGUI.DrawRect(rect, new Color(0.18f, 0.18f, 0.18f, 1f));

            Event currentEvent = Event.current;

            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && rect.Contains(currentEvent.mousePosition)) {
                resizingList = true;
                currentEvent.Use();
            }
        }

        private void DrawSelectedEntryPanel(Rect rect) {
            ObjectPaletteEntry entry = GetSelectedEntry();

            if (entry == null) {
                GUI.Box(rect, "Select an entry or drag prefab assets into the palette list.", EditorStyles.helpBox);
                return;
            }

            float maximumPreviewHeight = Mathf.Max(MinimumPreviewHeight, rect.height - MinimumTransformPanelHeight - PreviewSplitterHeight);
            previewHeight = Mathf.Clamp(previewHeight, MinimumPreviewHeight, maximumPreviewHeight);

            Rect previewRect = new(rect.x, rect.y, rect.width, previewHeight);
            Rect splitterRect = new(rect.x, previewRect.yMax, rect.width, PreviewSplitterHeight);
            Rect inspectorRect = new(rect.x, splitterRect.yMax + 4f, rect.width, rect.height - previewHeight - PreviewSplitterHeight - 4f);

            DrawPreview(previewRect);
            HandlePreviewInput(previewRect);
            DrawPreviewSplitter(splitterRect);
            DrawEntryInspector(inspectorRect, entry);
        }

        private void DrawPreviewSplitter(Rect rect) {
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeVertical);
            EditorGUI.DrawRect(rect, new Color(0.18f, 0.18f, 0.18f, 1f));

            Event currentEvent = Event.current;

            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && rect.Contains(currentEvent.mousePosition)) {
                resizingPreview = true;
                currentEvent.Use();
            }
        }

                private void DrawEntryInspector(Rect rect, ObjectPaletteEntry entry) {
            GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);

            Rect contentRect = new(rect.x + 6f, rect.y + 6f, rect.width - 12f, rect.height - 12f);

            EditorGUI.BeginChangeCheck();

            Rect rowRect = new(contentRect.x, contentRect.y, contentRect.width, FieldHeight);
            entry.label = DrawTightTextField(rowRect, "Name", entry.label);

            rowRect.y += FieldHeight + FieldGap;
            entry.prefab = DrawTightObjectField(rowRect, "Object", entry.prefab);

            rowRect.y += FieldHeight + FieldGap + 2f;

            float columnGap = 12f;
            float leftWidth = Mathf.Min(264f, contentRect.width * 0.55f);
            float rightWidth = contentRect.width - leftWidth - columnGap;

            if (rightWidth < 190f) {
                leftWidth = contentRect.width;
                rightWidth = 0f;
            }

            Rect angleRect = new(contentRect.x, rowRect.y, leftWidth, contentRect.yMax - rowRect.y);
            float angleRowsTop = DrawAngleFields(angleRect, entry);

            if (rightWidth > 0f) {
                Rect transformRect = new(angleRect.xMax + columnGap, angleRowsTop, rightWidth, contentRect.yMax - angleRowsTop);
                DrawTransformFields(transformRect, entry);
            }
            else {
                Rect transformRect = new(contentRect.x, angleRect.y + FieldHeight * 6f + FieldGap * 5f, contentRect.width, contentRect.yMax - angleRect.y);
                DrawTransformFields(transformRect, entry);
            }

            Rect conformRect = new(angleRect.x, angleRect.y + FieldHeight * 6f + FieldGap * 5f, angleRect.width, FieldHeight);
            entry.conformToSlope = DrawTightToggle(conformRect, "Conform To Slope", entry.conformToSlope);

            if (EditorGUI.EndChangeCheck()) {
                entry.scale = Mathf.Max(0.0001f, entry.scale);
                entry.scaleRandom = Mathf.Max(0f, entry.scaleRandom);
                MarkPaletteChanged();
                RebuildPreview();
            }
        }

        private string DrawTightTextField(Rect rect, string label, string value) {
            Rect labelRect = new(rect.x, rect.y, LabelWidth, FieldHeight);
            Rect fieldRect = new(labelRect.xMax + FieldGap, rect.y, rect.width - LabelWidth - FieldGap, FieldHeight);

            EditorGUI.LabelField(labelRect, label);
            return EditorGUI.TextField(fieldRect, value);
        }

        private GameObject DrawTightObjectField(Rect rect, string label, GameObject value) {
            Rect labelRect = new(rect.x, rect.y, LabelWidth, FieldHeight);
            Rect fieldRect = new(labelRect.xMax + FieldGap, rect.y, rect.width - LabelWidth - FieldGap, FieldHeight);

            EditorGUI.LabelField(labelRect, label);
            return (GameObject)EditorGUI.ObjectField(fieldRect, value, typeof(GameObject), false);
        }

        private bool DrawTightToggle(Rect rect, string label, bool value) {
            float toggleWidth = 18f;
            float tightLabelWidth = EditorStyles.label.CalcSize(new GUIContent(label)).x;

            Rect labelRect = new(rect.x, rect.y, tightLabelWidth, FieldHeight);
            Rect toggleRect = new(labelRect.xMax + FieldGap, rect.y, toggleWidth, FieldHeight);

            EditorGUI.LabelField(labelRect, label);
            return EditorGUI.Toggle(toggleRect, value);
        }

        private float DrawAngleFields(Rect rect, ObjectPaletteEntry entry) {
            Rect rowRect = new(rect.x, rect.y, rect.width, FieldHeight);
            EditorGUI.LabelField(rowRect, "Angle", EditorStyles.boldLabel);

            rowRect.y += FieldHeight + FieldGap;

            float fieldWidth = Mathf.Max(48f, (rect.width - AxisWidth - FieldGap * 2f) * 0.5f);

            Rect axisRect = new(rowRect.x, rowRect.y, AxisWidth, FieldHeight);
            Rect baseLabelRect = new(axisRect.xMax + FieldGap, rowRect.y, fieldWidth, FieldHeight);
            Rect randomLabelRect = new(baseLabelRect.xMax + FieldGap, rowRect.y, fieldWidth, FieldHeight);

            EditorGUI.LabelField(baseLabelRect, "Base");
            EditorGUI.LabelField(randomLabelRect, "+/-");

            rowRect.y += FieldHeight + FieldGap;
            float rowsTop = rowRect.y;

            DrawAngleRow(rowRect, "X", ref entry.angle.x, ref entry.angleRandom.x, fieldWidth);

            rowRect.y += FieldHeight + FieldGap;
            DrawAngleRow(rowRect, "Y", ref entry.angle.y, ref entry.angleRandom.y, fieldWidth);

            rowRect.y += FieldHeight + FieldGap;
            DrawAngleRow(rowRect, "Z", ref entry.angle.z, ref entry.angleRandom.z, fieldWidth);

            return rowsTop;
        }

        private void DrawAngleRow(Rect rect, string axis, ref float value, ref float random, float fieldWidth) {
            Rect axisRect = new(rect.x, rect.y, AxisWidth, FieldHeight);
            Rect valueRect = new(axisRect.xMax + FieldGap, rect.y, fieldWidth, FieldHeight);
            Rect randomRect = new(valueRect.xMax + FieldGap, rect.y, fieldWidth, FieldHeight);

            EditorGUI.LabelField(axisRect, axis);
            value = EditorGUI.FloatField(valueRect, value);
            random = Mathf.Max(0f, EditorGUI.FloatField(randomRect, random));
        }

        private void DrawTransformFields(Rect rect, ObjectPaletteEntry entry) {
            float fieldWidth = Mathf.Max(42f, (rect.width - LabelWidth - FieldGap * 2f) * 0.5f);

            Rect rowRect = new(rect.x, rect.y - FieldHeight - FieldGap, rect.width, FieldHeight);
            Rect baseLabelRect = new(rect.x + LabelWidth + FieldGap, rowRect.y, fieldWidth, FieldHeight);
            Rect randomLabelRect = new(baseLabelRect.xMax + FieldGap, rowRect.y, fieldWidth, FieldHeight);

            EditorGUI.LabelField(baseLabelRect, "Base");
            EditorGUI.LabelField(randomLabelRect, "+/-");

            rowRect.y += FieldHeight + FieldGap;
            DrawFloatRandomRow(rowRect, "Sink", ref entry.sink, ref entry.sinkRandom, fieldWidth);

            rowRect.y += FieldHeight + FieldGap;
            DrawFloatRandomRow(rowRect, "Scale", ref entry.scale, ref entry.scaleRandom, fieldWidth);
        }

        private void DrawFloatRandomRow(Rect rect, string label, ref float value, ref float random, float fieldWidth) {
            Rect labelRect = new(rect.x, rect.y, LabelWidth, FieldHeight);
            Rect valueRect = new(labelRect.xMax + FieldGap, rect.y, fieldWidth, FieldHeight);
            Rect randomRect = new(valueRect.xMax + FieldGap, rect.y, fieldWidth, FieldHeight);

            EditorGUI.LabelField(labelRect, label);
            value = EditorGUI.FloatField(valueRect, value);
            random = Mathf.Max(0f, EditorGUI.FloatField(randomRect, random));
        }

        private void HandleResizeInput() {
            Event currentEvent = Event.current;

            if (currentEvent.type == EventType.MouseDrag && currentEvent.button == 0) {
                if (resizingList) {
                    leftColumnWidth = Mathf.Clamp(currentEvent.mousePosition.x, MinimumLeftColumnWidth, MaximumLeftColumnWidth);
                    Repaint();
                    currentEvent.Use();
                    return;
                }

                if (resizingPreview) {
                    previewHeight = Mathf.Max(MinimumPreviewHeight, previewHeight + currentEvent.delta.y);
                    Repaint();
                    currentEvent.Use();
                    return;
                }
            }

            if (currentEvent.type == EventType.MouseUp && currentEvent.button == 0) {
                resizingList = false;
                resizingPreview = false;
            }
        }

        private void HandleWindowDragAndDrop() {
            Event currentEvent = Event.current;

            if (currentEvent.type != EventType.DragUpdated && currentEvent.type != EventType.DragPerform) {
                return;
            }

            bool hasPalette = false;

            for (int i = 0; i < DragAndDrop.objectReferences.Length; i++) {
                if (DragAndDrop.objectReferences[i] is ObjectPalette) {
                    hasPalette = true;
                    break;
                }
            }

            if (!hasPalette) {
                return;
            }

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

            if (currentEvent.type == EventType.DragPerform) {
                DragAndDrop.AcceptDrag();

                for (int i = 0; i < DragAndDrop.objectReferences.Length; i++) {
                    if (DragAndDrop.objectReferences[i] is not ObjectPalette droppedPalette) {
                        continue;
                    }

                    if (palette == null) {
                        palette = droppedPalette;
                        selectedIndex = palette.Entries.Count > 0 ? 0 : -1;
                        RebuildPreview();
                        continue;
                    }

                    MergePalette(droppedPalette);
                }
            }

            currentEvent.Use();
        }

        private void HandleEntryListDragAndDrop(Rect listRect) {
            Event currentEvent = Event.current;

            if (!listRect.Contains(currentEvent.mousePosition)) {
                return;
            }

            if (currentEvent.type != EventType.DragUpdated && currentEvent.type != EventType.DragPerform) {
                return;
            }

            bool hasPrefab = false;

            for (int i = 0; i < DragAndDrop.objectReferences.Length; i++) {
                if (DragAndDrop.objectReferences[i] is GameObject gameObject && PrefabUtility.IsPartOfPrefabAsset(gameObject)) {
                    hasPrefab = true;
                    break;
                }
            }

            if (!hasPrefab) {
                return;
            }

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

            if (currentEvent.type == EventType.DragPerform) {
                DragAndDrop.AcceptDrag();
                Undo.RecordObject(palette, "Add Prefabs To Object Palette");

                for (int i = 0; i < DragAndDrop.objectReferences.Length; i++) {
                    if (DragAndDrop.objectReferences[i] is not GameObject gameObject ||
                        !PrefabUtility.IsPartOfPrefabAsset(gameObject)) {
                        continue;
                    }

                    palette.Entries.Add(new ObjectPaletteEntry {
                        prefab = gameObject,
                        label = gameObject.name
                    });

                    selectedIndex = palette.Entries.Count - 1;
                }

                MarkPaletteChanged();
                RebuildPreview();
            }

            currentEvent.Use();
        }

        private void MergePalette(ObjectPalette sourcePalette) {
            if (sourcePalette == null || palette == null || sourcePalette == palette) {
                return;
            }

            Undo.RecordObject(palette, "Merge Object Palette");

            for (int i = 0; i < sourcePalette.Entries.Count; i++) {
                ObjectPaletteEntry sourceEntry = sourcePalette.Entries[i];

                palette.Entries.Add(new ObjectPaletteEntry {
                    enabled = sourceEntry.enabled,
                    label = sourceEntry.label,
                    prefab = sourceEntry.prefab,
                    angle = sourceEntry.angle,
                    angleRandom = sourceEntry.angleRandom,
                    sink = sourceEntry.sink,
                    sinkRandom = sourceEntry.sinkRandom,
                    scale = sourceEntry.scale,
                    scaleRandom = sourceEntry.scaleRandom,
                    conformToSlope = sourceEntry.conformToSlope
                });
            }

            selectedIndex = palette.Entries.Count > 0 ? palette.Entries.Count - 1 : -1;
            MarkPaletteChanged();
            RebuildPreview();
        }

        private void OnSceneGui(SceneView sceneView) {
            Event currentEvent = Event.current;

            if (palette == null || currentEvent == null) {
                return;
            }

            if (currentEvent.type != EventType.MouseDown || currentEvent.button != 0 || !currentEvent.control || currentEvent.alt) {
                return;
            }

            ObjectPaletteEntry entry = currentEvent.capsLock ? GetRandomEnabledEntry() : GetSelectedEntry();

            if (entry == null || entry.prefab == null || !entry.enabled) {
                return;
            }

            Ray ray = HandleUtility.GUIPointToWorldRay(currentEvent.mousePosition);

            if (!ObjectPaletteSceneGeometry.Raycast(ray, out ObjectPaletteGeometryHit hit)) {
                return;
            }

            PlaceEntry(entry, hit);
            currentEvent.Use();
        }

        private void PlaceEntry(ObjectPaletteEntry entry, ObjectPaletteGeometryHit hit) {
            ObjectPalettePlacement placement = ObjectPalettePlacement.Sample(entry);

            GameObject instance = PrefabUtility.InstantiatePrefab(entry.prefab) as GameObject;

            if (instance == null) {
                instance = Instantiate(entry.prefab);
            }

            Undo.RegisterCreatedObjectUndo(instance, "Place Object Palette Entry");

            instance.transform.position = placement.ResolvePosition(hit.point, hit.normal);
            instance.transform.rotation = placement.ResolveRotation(entry, hit.normal);
            instance.transform.localScale = Vector3.one * placement.scale;

            Selection.activeGameObject = instance;
            EditorGUIUtility.PingObject(instance);
        }

        private ObjectPaletteEntry GetSelectedEntry() {
            if (palette == null || selectedIndex < 0 || selectedIndex >= palette.Entries.Count) {
                return null;
            }

            return palette.Entries[selectedIndex];
        }

        private ObjectPaletteEntry GetRandomEnabledEntry() {
            List<ObjectPaletteEntry> enabledEntries = new();

            for (int i = 0; i < palette.Entries.Count; i++) {
                ObjectPaletteEntry entry = palette.Entries[i];

                if (entry != null && entry.enabled && entry.prefab != null) {
                    enabledEntries.Add(entry);
                }
            }

            return enabledEntries.Count > 0
                ? enabledEntries[Random.Range(0, enabledEntries.Count)]
                : null;
        }

        private void CreatePaletteAsset() {
            string path = EditorUtility.SaveFilePanelInProject(
                "Create Object Palette",
                "ObjectPalette",
                "asset",
                "Create an object palette asset."
            );

            if (string.IsNullOrWhiteSpace(path)) {
                return;
            }

            ObjectPalette createdPalette = CreateInstance<ObjectPalette>();
            AssetDatabase.CreateAsset(createdPalette, path);
            AssetDatabase.SaveAssets();

            palette = createdPalette;
            selectedIndex = -1;
            EditorGUIUtility.PingObject(createdPalette);
        }

        private void SavePalette() {
            if (palette == null) {
                return;
            }

            EditorUtility.SetDirty(palette);
            AssetDatabase.SaveAssets();
        }

        private void MarkPaletteChanged() {
            EditorUtility.SetDirty(palette);

            if (autoSave) {
                AssetDatabase.SaveAssets();
            }
        }

        private void SavePaletteAs() {
            if (palette == null) {
                return;
            }

            string path = EditorUtility.SaveFilePanelInProject(
                "Save Object Palette As",
                palette.name + " Copy",
                "asset",
                "Save a copy of the current object palette."
            );

            if (string.IsNullOrWhiteSpace(path)) {
                return;
            }

            ObjectPalette copy = CreateInstance<ObjectPalette>();

            for (int i = 0; i < palette.Entries.Count; i++) {
                ObjectPaletteEntry sourceEntry = palette.Entries[i];

                copy.Entries.Add(new ObjectPaletteEntry {
                    enabled = sourceEntry.enabled,
                    label = sourceEntry.label,
                    prefab = sourceEntry.prefab,
                    angle = sourceEntry.angle,
                    angleRandom = sourceEntry.angleRandom,
                    sink = sourceEntry.sink,
                    sinkRandom = sourceEntry.sinkRandom,
                    scale = sourceEntry.scale,
                    scaleRandom = sourceEntry.scaleRandom,
                    conformToSlope = sourceEntry.conformToSlope
                });
            }

            AssetDatabase.CreateAsset(copy, path);
            AssetDatabase.SaveAssets();

            palette = copy;
            selectedIndex = palette.Entries.Count > 0 ? 0 : -1;
            EditorGUIUtility.PingObject(copy);
            RebuildPreview();
        }

                private void CreatePreviewUtility() {
            previewUtility = new PreviewRenderUtility();
            previewUtility.cameraFieldOfView = 30f;
            previewUtility.camera.clearFlags = CameraClearFlags.Color;
            previewUtility.camera.backgroundColor = new Color(0.13f, 0.13f, 0.13f, 1f);
            previewUtility.camera.cameraType = CameraType.Preview;
            previewUtility.camera.allowHDR = false;
            previewUtility.camera.allowMSAA = false;
            previewUtility.lights[0].intensity = 1.1f;
            previewUtility.lights[0].transform.rotation = Quaternion.Euler(40f, 40f, 0f);
            previewUtility.lights[1].intensity = 0.5f;
        }

        private void CleanupPreviewUtility() {
            CleanupPreviewObjects();

            if (previewGroundMaterial != null) {
                DestroyImmediate(previewGroundMaterial);
                previewGroundMaterial = null;
            }

            previewUtility?.Cleanup();
            previewUtility = null;
        }

        private void CleanupPreviewObjects() {
            for (int i = 0; i < previewObjects.Count; i++) {
                if (previewObjects[i] != null) {
                    DestroyImmediate(previewObjects[i]);
                }
            }

            previewObjects.Clear();
            previewObject = null;
            previewGround = null;
        }

        private void RebuildPreview() {
            CleanupPreviewObjects();
            RerollPreview();

            ObjectPaletteEntry entry = GetSelectedEntry();

            if (previewUtility == null || entry == null || entry.prefab == null) {
                return;
            }

            previewObject = Instantiate(entry.prefab);
            previewObject.hideFlags = HideFlags.HideAndDontSave;
            previewUtility.AddSingleGO(previewObject);
            previewObjects.Add(previewObject);

            previewGround = GameObject.CreatePrimitive(PrimitiveType.Plane);
            previewGround.hideFlags = HideFlags.HideAndDontSave;
            previewGround.transform.position = Vector3.zero;
            previewGround.transform.localScale = Vector3.one * 0.5f;

            Collider groundCollider = previewGround.GetComponent<Collider>();

            if (groundCollider != null) {
                DestroyImmediate(groundCollider);
            }

            Renderer groundRenderer = previewGround.GetComponent<Renderer>();

            if (previewGroundMaterial == null) {
                previewGroundMaterial = CreatePreviewGroundMaterial();
            }

            if (groundRenderer != null) {
                groundRenderer.sharedMaterial = previewGroundMaterial;
            }

            previewUtility.AddSingleGO(previewGround);
            previewObjects.Add(previewGround);

            ApplyPreviewTransform(entry);
        }

        private Material CreatePreviewGroundMaterial() {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");

            if (shader == null) {
                shader = Shader.Find("Standard");
            }

            Material material = new(shader);
            material.hideFlags = HideFlags.HideAndDontSave;

            if (material.HasProperty("_BaseColor")) {
                material.SetColor("_BaseColor", new Color(0.25f, 0.25f, 0.25f, 1f));
            }

            if (material.HasProperty("_Color")) {
                material.SetColor("_Color", new Color(0.25f, 0.25f, 0.25f, 1f));
            }

            return material;
        }

        private void RerollPreview() {
            ObjectPaletteEntry entry = GetSelectedEntry();
            previewPlacement = entry != null ? ObjectPalettePlacement.Sample(entry) : default;

            if (previewObject != null && entry != null) {
                ApplyPreviewTransform(entry);
            }

            Repaint();
        }

        private void DrawPreview(Rect rect) {
            if (Event.current.type != EventType.Repaint) {
                return;
            }

            ObjectPaletteEntry entry = GetSelectedEntry();

            if (previewUtility == null || entry == null || entry.prefab == null || previewObject == null) {
                GUI.Box(rect, "No Preview");
                return;
            }

            ApplyPreviewTransform(entry);

            Bounds bounds = GetPreviewBounds(previewObject);
            Vector3 center = bounds.center;
            float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z, 1f);

            Quaternion orbitRotation = Quaternion.Euler(previewOrbit.x, previewOrbit.y, 0f);
            Vector3 cameraOffset = orbitRotation * new Vector3(0f, 0f, -size * previewZoom);

            previewUtility.camera.transform.position = center + cameraOffset;
            previewUtility.camera.transform.LookAt(center);
            previewUtility.camera.nearClipPlane = 0.01f;
            previewUtility.camera.farClipPlane = 1000f;

            previewUtility.BeginPreview(rect, GUIStyle.none);
            previewUtility.Render(true);
            Texture texture = previewUtility.EndPreview();

            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, false);
        }

        private void HandlePreviewInput(Rect previewRect) {
            Event currentEvent = Event.current;

            if (!previewRect.Contains(currentEvent.mousePosition) && !draggingPreview) {
                return;
            }

            if (currentEvent.type == EventType.ScrollWheel && previewRect.Contains(currentEvent.mousePosition)) {
                previewZoom = Mathf.Clamp(
                    previewZoom + currentEvent.delta.y * PreviewZoomSensitivity,
                    MinimumPreviewZoom,
                    MaximumPreviewZoom
                );

                Repaint();
                currentEvent.Use();
                return;
            }

            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0) {
                draggingPreview = true;
                currentEvent.Use();
                return;
            }

            if (currentEvent.type == EventType.MouseDrag && currentEvent.button == 0 && draggingPreview) {
                previewOrbit.y += currentEvent.delta.x * PreviewOrbitSensitivity;
                previewOrbit.x += currentEvent.delta.y * PreviewOrbitSensitivity;
                previewOrbit.x = Mathf.Clamp(previewOrbit.x, -85f, 85f);
                Repaint();
                currentEvent.Use();
                return;
            }

            if (currentEvent.type == EventType.MouseUp && currentEvent.button == 0) {
                draggingPreview = false;
                currentEvent.Use();
            }
        }

        private void ApplyPreviewTransform(ObjectPaletteEntry entry) {
            previewObject.transform.position = previewPlacement.ResolvePosition(Vector3.zero, Vector3.up);
            previewObject.transform.rotation = previewPlacement.ResolveRotation(entry, Vector3.up);
            previewObject.transform.localScale = Vector3.one * previewPlacement.scale;
        }

        private Bounds GetPreviewBounds(GameObject root) {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = new(root.transform.position, Vector3.one);
            bool hasBounds = false;
            Renderer groundRenderer = previewGround != null ? previewGround.GetComponent<Renderer>() : null;

            for (int i = 0; i < renderers.Length; i++) {
                Renderer renderer = renderers[i];

                if (renderer == null || renderer == groundRenderer) {
                    continue;
                }

                if (!hasBounds) {
                    bounds = renderer.bounds;
                    hasBounds = true;
                    continue;
                }

                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }
    }
}
#endif
