#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace Utconmaz.Editor {
    public static class EditorDropSelectionToGround {
        private const float RayStartHeight = 10000f;
        private const float RayDistance = 20000f;
        private const string EditorMarkersLayerName = "EditorMarkers";
        private const string EditorOnlyLayerName = "EditorOnly";

        [Shortcut("UTCONMAZ/Drop Selection To Ground", KeyCode.G)]
        private static void DropSelectionToGround() {
            if (EditorGUIUtility.editingTextField) {
                return;
            }

            Transform[] selectedTransforms = Selection.GetTransforms(SelectionMode.TopLevel | SelectionMode.Editable);

            for (int i = 0; i < selectedTransforms.Length; i++) {
                DropTransformToGround(selectedTransforms[i], selectedTransforms);
            }
        }

        private static void DropTransformToGround(Transform target, Transform[] selectedRoots) {
            if (target == null) {
                return;
            }

            List<Vector3> supportPoints = new();
            GetSupportPoints(target, supportPoints);

            if (supportPoints.Count == 0) {
                Debug.LogWarning("Could not drop '" + target.name + "' because it has no usable mesh vertices or renderer bounds.", target);
                return;
            }

            bool foundGround = false;
            float requiredOffset = float.NegativeInfinity;

            for (int i = 0; i < supportPoints.Count; i++) {
                Vector3 point = supportPoints[i];
                Ray ray = new(point + Vector3.up * RayStartHeight, Vector3.down);

                if (!TryFindGroundHit(ray, selectedRoots, out Vector3 hitPoint)) {
                    continue;
                }

                float offset = hitPoint.y - point.y;

                if (offset > requiredOffset) {
                    requiredOffset = offset;
                }

                foundGround = true;
            }

            if (!foundGround) {
                Debug.LogWarning("Could not find geometry below '" + target.name + "'.", target);
                return;
            }

            Undo.RecordObject(target, "Drop Selection To Ground");
            target.position += Vector3.up * requiredOffset;
            EditorUtility.SetDirty(target);
        }

        private static void GetSupportPoints(Transform target, List<Vector3> results) {
            MeshFilter[] meshFilters = target.GetComponentsInChildren<MeshFilter>(true);

            for (int i = 0; i < meshFilters.Length; i++) {
                MeshFilter meshFilter = meshFilters[i];

                if (meshFilter == null || meshFilter.sharedMesh == null || IsEditorMarkerLayer(meshFilter.gameObject.layer)) {
                    continue;
                }

                Renderer renderer = meshFilter.GetComponent<Renderer>();

                if (renderer == null || !renderer.enabled) {
                    continue;
                }

                Mesh mesh = meshFilter.sharedMesh;
                Vector3[] vertices = mesh.vertices;
                Matrix4x4 localToWorld = meshFilter.transform.localToWorldMatrix;

                for (int j = 0; j < vertices.Length; j++) {
                    results.Add(localToWorld.MultiplyPoint3x4(vertices[j]));
                }
            }

            if (results.Count > 0) {
                return;
            }

            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < renderers.Length; i++) {
                Renderer renderer = renderers[i];

                if (renderer == null || !renderer.enabled || IsEditorMarkerLayer(renderer.gameObject.layer)) {
                    continue;
                }

                AddBoundsCorners(renderer.bounds, results);
            }
        }

        private static void AddBoundsCorners(Bounds bounds, List<Vector3> results) {
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;

            results.Add(new Vector3(min.x, min.y, min.z));
            results.Add(new Vector3(min.x, min.y, max.z));
            results.Add(new Vector3(max.x, min.y, min.z));
            results.Add(new Vector3(max.x, min.y, max.z));
            results.Add(new Vector3(min.x, max.y, min.z));
            results.Add(new Vector3(min.x, max.y, max.z));
            results.Add(new Vector3(max.x, max.y, min.z));
            results.Add(new Vector3(max.x, max.y, max.z));
        }

        private static bool TryFindGroundHit(Ray ray, Transform[] selectedRoots, out Vector3 hitPoint) {
            hitPoint = default;
            float bestDistance = float.PositiveInfinity;
            bool found = false;

            MeshFilter[] meshFilters = Object.FindObjectsByType<MeshFilter>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None
            );

            for (int i = 0; i < meshFilters.Length; i++) {
                MeshFilter meshFilter = meshFilters[i];

                if (!CanUseMeshFilter(meshFilter, selectedRoots)) {
                    continue;
                }

                if (!TryIntersectMesh(ray, meshFilter, out float distance, out Vector3 point)) {
                    continue;
                }

                if (distance >= bestDistance) {
                    continue;
                }

                bestDistance = distance;
                hitPoint = point;
                found = true;
            }

            Terrain[] terrains = Terrain.activeTerrains;

            for (int i = 0; i < terrains.Length; i++) {
                Terrain terrain = terrains[i];

                if (terrain == null || !terrain.gameObject.activeInHierarchy) {
                    continue;
                }

                if (!TryIntersectTerrain(ray, terrain, out float distance, out Vector3 point)) {
                    continue;
                }

                if (distance >= bestDistance) {
                    continue;
                }

                bestDistance = distance;
                hitPoint = point;
                found = true;
            }

            return found;
        }

        private static bool CanUseMeshFilter(MeshFilter meshFilter, Transform[] selectedRoots) {
            if (meshFilter == null || meshFilter.sharedMesh == null || meshFilter.transform == null) {
                return false;
            }

            GameObject gameObject = meshFilter.gameObject;

            if (IsEditorMarkerLayer(gameObject.layer)) {
                return false;
            }

            Renderer renderer = meshFilter.GetComponent<Renderer>();

            if (renderer == null || !renderer.enabled) {
                return false;
            }

            for (int i = 0; i < selectedRoots.Length; i++) {
                if (selectedRoots[i] != null && meshFilter.transform.IsChildOf(selectedRoots[i])) {
                    return false;
                }
            }

            return true;
        }

        private static bool TryIntersectMesh(Ray ray, MeshFilter meshFilter, out float closestDistance, out Vector3 closestPoint) {
            closestDistance = float.PositiveInfinity;
            closestPoint = default;

            Renderer renderer = meshFilter.GetComponent<Renderer>();

            if (renderer == null || !renderer.bounds.IntersectRay(ray)) {
                return false;
            }

            Mesh mesh = meshFilter.sharedMesh;
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            Matrix4x4 localToWorld = meshFilter.transform.localToWorldMatrix;
            bool found = false;

            for (int i = 0; i < triangles.Length; i += 3) {
                Vector3 a = localToWorld.MultiplyPoint3x4(vertices[triangles[i]]);
                Vector3 b = localToWorld.MultiplyPoint3x4(vertices[triangles[i + 1]]);
                Vector3 c = localToWorld.MultiplyPoint3x4(vertices[triangles[i + 2]]);

                if (!TryIntersectTriangle(ray, a, b, c, out float distance)) {
                    continue;
                }

                if (distance < 0f || distance > RayDistance || distance >= closestDistance) {
                    continue;
                }

                closestDistance = distance;
                closestPoint = ray.origin + ray.direction * distance;
                found = true;
            }

            return found;
        }

        private static bool TryIntersectTriangle(Ray ray, Vector3 a, Vector3 b, Vector3 c, out float distance) {
            distance = 0f;

            Vector3 edgeA = b - a;
            Vector3 edgeB = c - a;
            Vector3 h = Vector3.Cross(ray.direction, edgeB);
            float determinant = Vector3.Dot(edgeA, h);

            if (Mathf.Abs(determinant) < 0.000001f) {
                return false;
            }

            float inverseDeterminant = 1f / determinant;
            Vector3 s = ray.origin - a;
            float u = inverseDeterminant * Vector3.Dot(s, h);

            if (u < 0f || u > 1f) {
                return false;
            }

            Vector3 q = Vector3.Cross(s, edgeA);
            float v = inverseDeterminant * Vector3.Dot(ray.direction, q);

            if (v < 0f || u + v > 1f) {
                return false;
            }

            distance = inverseDeterminant * Vector3.Dot(edgeB, q);
            return distance >= 0f;
        }

        private static bool TryIntersectTerrain(Ray ray, Terrain terrain, out float distance, out Vector3 point) {
            distance = 0f;
            point = default;

            Vector3 terrainPosition = terrain.transform.position;
            TerrainData terrainData = terrain.terrainData;
            Vector3 size = terrainData.size;

            if (ray.origin.x < terrainPosition.x || ray.origin.x > terrainPosition.x + size.x ||
                ray.origin.z < terrainPosition.z || ray.origin.z > terrainPosition.z + size.z) {
                return false;
            }

            float y = terrain.SampleHeight(ray.origin) + terrainPosition.y;
            distance = ray.origin.y - y;

            if (distance < 0f || distance > RayDistance) {
                return false;
            }

            point = new Vector3(ray.origin.x, y, ray.origin.z);
            return true;
        }

        private static bool IsEditorMarkerLayer(int layer) {
            int editorMarkersLayer = LayerMask.NameToLayer(EditorMarkersLayerName);
            int editorOnlyLayer = LayerMask.NameToLayer(EditorOnlyLayerName);

            return layer == editorMarkersLayer || layer == editorOnlyLayer;
        }
    }
}
#endif
