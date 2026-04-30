#if UNITY_EDITOR
using UnityEngine;

namespace Utconmaz.Editor {
    public readonly struct ObjectPaletteGeometryHit {
        public readonly Vector3 point;
        public readonly Vector3 normal;
        public readonly float distance;

        public ObjectPaletteGeometryHit(Vector3 point, Vector3 normal, float distance) {
            this.point = point;
            this.normal = normal;
            this.distance = distance;
        }
    }

    public static class ObjectPaletteSceneGeometry {
        private const float MaxDistance = 20000f;
        private const string EditorMarkersLayerName = "EditorMarkers";
        private const string EditorOnlyLayerName = "EditorOnly";

        public static bool Raycast(Ray ray, out ObjectPaletteGeometryHit geometryHit) {
            geometryHit = default;
            float bestDistance = float.PositiveInfinity;
            bool found = false;

            MeshFilter[] meshFilters = Object.FindObjectsByType<MeshFilter>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None
            );

            for (int i = 0; i < meshFilters.Length; i++) {
                MeshFilter meshFilter = meshFilters[i];

                if (!CanUseMeshFilter(meshFilter)) {
                    continue;
                }

                if (!TryIntersectMesh(ray, meshFilter, out ObjectPaletteGeometryHit hit)) {
                    continue;
                }

                if (hit.distance >= bestDistance) {
                    continue;
                }

                bestDistance = hit.distance;
                geometryHit = hit;
                found = true;
            }

            Terrain[] terrains = Terrain.activeTerrains;

            for (int i = 0; i < terrains.Length; i++) {
                Terrain terrain = terrains[i];

                if (terrain == null || !terrain.gameObject.activeInHierarchy) {
                    continue;
                }

                if (!TryIntersectTerrain(ray, terrain, out ObjectPaletteGeometryHit hit)) {
                    continue;
                }

                if (hit.distance >= bestDistance) {
                    continue;
                }

                bestDistance = hit.distance;
                geometryHit = hit;
                found = true;
            }

            return found;
        }

        private static bool CanUseMeshFilter(MeshFilter meshFilter) {
            if (meshFilter == null || meshFilter.sharedMesh == null || meshFilter.transform == null) {
                return false;
            }

            if (IsEditorMarkerLayer(meshFilter.gameObject.layer)) {
                return false;
            }

            Renderer renderer = meshFilter.GetComponent<Renderer>();

            return renderer != null && renderer.enabled;
        }

        private static bool TryIntersectMesh(Ray ray, MeshFilter meshFilter, out ObjectPaletteGeometryHit geometryHit) {
            geometryHit = default;

            Renderer renderer = meshFilter.GetComponent<Renderer>();

            if (renderer == null || !renderer.bounds.IntersectRay(ray)) {
                return false;
            }

            Mesh mesh = meshFilter.sharedMesh;
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            Matrix4x4 localToWorld = meshFilter.transform.localToWorldMatrix;
            float bestDistance = float.PositiveInfinity;
            Vector3 bestPoint = default;
            Vector3 bestNormal = Vector3.up;
            bool found = false;

            for (int i = 0; i < triangles.Length; i += 3) {
                Vector3 a = localToWorld.MultiplyPoint3x4(vertices[triangles[i]]);
                Vector3 b = localToWorld.MultiplyPoint3x4(vertices[triangles[i + 1]]);
                Vector3 c = localToWorld.MultiplyPoint3x4(vertices[triangles[i + 2]]);

                if (!TryIntersectTriangle(ray, a, b, c, out float distance)) {
                    continue;
                }

                if (distance < 0f || distance > MaxDistance || distance >= bestDistance) {
                    continue;
                }

                bestDistance = distance;
                bestPoint = ray.origin + ray.direction * distance;
                bestNormal = Vector3.Cross(b - a, c - a).normalized;
                found = true;
            }

            if (!found) {
                return false;
            }

            if (Vector3.Dot(bestNormal, ray.direction) > 0f) {
                bestNormal = -bestNormal;
            }

            geometryHit = new ObjectPaletteGeometryHit(bestPoint, bestNormal, bestDistance);
            return true;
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

        private static bool TryIntersectTerrain(Ray ray, Terrain terrain, out ObjectPaletteGeometryHit geometryHit) {
            geometryHit = default;

            Vector3 terrainPosition = terrain.transform.position;
            TerrainData terrainData = terrain.terrainData;
            Vector3 size = terrainData.size;

            if (ray.origin.x < terrainPosition.x || ray.origin.x > terrainPosition.x + size.x ||
                ray.origin.z < terrainPosition.z || ray.origin.z > terrainPosition.z + size.z) {
                return false;
            }

            float y = terrain.SampleHeight(ray.origin) + terrainPosition.y;
            float distance = ray.origin.y - y;

            if (distance < 0f || distance > MaxDistance) {
                return false;
            }

            Vector3 point = new(ray.origin.x, y, ray.origin.z);
            Vector3 normal = terrainData.GetInterpolatedNormal(
                Mathf.InverseLerp(terrainPosition.x, terrainPosition.x + size.x, point.x),
                Mathf.InverseLerp(terrainPosition.z, terrainPosition.z + size.z, point.z)
            );

            geometryHit = new ObjectPaletteGeometryHit(point, normal, distance);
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
