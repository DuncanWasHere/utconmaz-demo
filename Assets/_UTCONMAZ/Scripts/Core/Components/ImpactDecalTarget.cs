using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Core {
    public sealed class ImpactDecalTarget : MonoBehaviour {
        private static readonly HumanBodyBones[] Bones = {
            HumanBodyBones.Head,
            HumanBodyBones.Neck,
            HumanBodyBones.Chest,
            HumanBodyBones.UpperChest,
            HumanBodyBones.Spine,
            HumanBodyBones.Hips,
            HumanBodyBones.LeftUpperArm,
            HumanBodyBones.LeftLowerArm,
            HumanBodyBones.LeftHand,
            HumanBodyBones.RightUpperArm,
            HumanBodyBones.RightLowerArm,
            HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg,
            HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.LeftFoot,
            HumanBodyBones.RightUpperLeg,
            HumanBodyBones.RightLowerLeg,
            HumanBodyBones.RightFoot
        };

        private Animator animator;
        private SkinnedMeshRenderer[] skinnedMeshRenderers;
        private readonly Transform[] bones = new Transform[Bones.Length];

        private void Awake() {
            animator = GetComponentInChildren<Animator>();
            skinnedMeshRenderers = GetComponentsInChildren<SkinnedMeshRenderer>();

            for (int i = 0; i < Bones.Length; i++) {
                bones[i] = animator.GetBoneTransform(Bones[i]);
            }
        }

        public Transform GetClosestDecalParent(Vector3 point) {
            Transform closestBone = transform;
            float closestDistance = float.PositiveInfinity;

            for (int i = 0; i < bones.Length; i++) {
                Transform bone = bones[i];

                if (bone == null) {
                    continue;
                }

                float distance = Vector3.SqrMagnitude(bone.position - point);

                if (distance >= closestDistance) {
                    continue;
                }

                closestDistance = distance;
                closestBone = bone;
            }

            return closestBone;
        }

        public MeshDecalPlacement GetClosestMeshDecalPlacement(Vector3 approximatePoint, Vector3 approximateNormal) {
            MeshDecalPlacement bestPlacement = MeshDecalPlacement.Failed;
            float closestDistance = float.PositiveInfinity;

            for (int i = 0; i < skinnedMeshRenderers.Length; i++) {
                SkinnedMeshRenderer skinnedMeshRenderer = skinnedMeshRenderers[i];

                if (skinnedMeshRenderer == null || !skinnedMeshRenderer.enabled || skinnedMeshRenderer.sharedMesh == null) {
                    continue;
                }

                Mesh bakedMesh = new Mesh();
                skinnedMeshRenderer.BakeMesh(bakedMesh, false);

                Vector3[] vertices = bakedMesh.vertices;
                int[] triangles = bakedMesh.triangles;
                Transform rendererTransform = skinnedMeshRenderer.transform;

                for (int j = 0; j < triangles.Length; j += 3) {
                    Vector3 a = rendererTransform.TransformPoint(vertices[triangles[j]]);
                    Vector3 b = rendererTransform.TransformPoint(vertices[triangles[j + 1]]);
                    Vector3 c = rendererTransform.TransformPoint(vertices[triangles[j + 2]]);

                    Vector3 trianglePoint = ClosestPointOnTriangle(approximatePoint, a, b, c);
                    float distance = Vector3.SqrMagnitude(trianglePoint - approximatePoint);

                    if (distance >= closestDistance) {
                        continue;
                    }

                    Vector3 triangleNormal = Vector3.Cross(b - a, c - a).normalized;

                    if (Vector3.Dot(triangleNormal, approximateNormal) < 0f) {
                        triangleNormal = -triangleNormal;
                    }

                    closestDistance = distance;
                    bestPlacement = new MeshDecalPlacement(
                        true,
                        GetClosestDecalParent(trianglePoint),
                        trianglePoint,
                        triangleNormal
                    );
                }

                Destroy(bakedMesh);
            }

            return bestPlacement;
        }

        public MeshDecalResult CreateMeshDecal(
            MeshDecalPlacement placement,
            float decalSize,
            int atlasIndex,
            float normalOffset
        ) {
            if (!placement.succeeded) {
                return MeshDecalResult.Failed;
            }

            Mesh decalMesh = CreateMeshDecal(
                placement.decalParent,
                placement.point,
                placement.normal,
                decalSize,
                atlasIndex,
                normalOffset
            );

            if (decalMesh.vertexCount == 0) {
                Destroy(decalMesh);
                return MeshDecalResult.Failed;
            }

            return new MeshDecalResult(true, placement.decalParent, decalMesh);
        }

        private Mesh CreateMeshDecal(
            Transform decalParent,
            Vector3 decalCenter,
            Vector3 decalNormal,
            float decalSize,
            int atlasIndex,
            float normalOffset
        ) {
            float decalRadius = decalSize * 0.5f;
            float decalRadiusSquared = decalRadius * decalRadius;

            GetProjectionAxes(decalNormal, out Vector3 tangent, out Vector3 bitangent);

            List<Vector3> vertices = new();
            List<Vector2> uvs = new();
            List<int> triangles = new();

            for (int i = 0; i < skinnedMeshRenderers.Length; i++) {
                SkinnedMeshRenderer skinnedMeshRenderer = skinnedMeshRenderers[i];

                if (skinnedMeshRenderer == null || !skinnedMeshRenderer.enabled || skinnedMeshRenderer.sharedMesh == null) {
                    continue;
                }

                Mesh bakedMesh = new Mesh();
                skinnedMeshRenderer.BakeMesh(bakedMesh, false);

                Vector3[] bakedVertices = bakedMesh.vertices;
                int[] bakedTriangles = bakedMesh.triangles;
                Transform rendererTransform = skinnedMeshRenderer.transform;

                for (int j = 0; j < bakedTriangles.Length; j += 3) {
                    Vector3 a = rendererTransform.TransformPoint(bakedVertices[bakedTriangles[j]]);
                    Vector3 b = rendererTransform.TransformPoint(bakedVertices[bakedTriangles[j + 1]]);
                    Vector3 c = rendererTransform.TransformPoint(bakedVertices[bakedTriangles[j + 2]]);

                    Vector3 closestPoint = ClosestPointOnTriangle(decalCenter, a, b, c);

                    if (Vector3.SqrMagnitude(closestPoint - decalCenter) > decalRadiusSquared) {
                        continue;
                    }

                    Vector3 triangleNormal = Vector3.Cross(b - a, c - a).normalized;

                    if (Vector3.Dot(triangleNormal, decalNormal) < 0.05f) {
                        continue;
                    }

                    List<DecalVertex> polygon = new() {
                        CreateDecalVertex(a, decalCenter, tangent, bitangent),
                        CreateDecalVertex(b, decalCenter, tangent, bitangent),
                        CreateDecalVertex(c, decalCenter, tangent, bitangent)
                    };

                    ClipPolygon(polygon, -decalRadius, true, true);
                    ClipPolygon(polygon, decalRadius, true, false);
                    ClipPolygon(polygon, -decalRadius, false, true);
                    ClipPolygon(polygon, decalRadius, false, false);

                    if (polygon.Count < 3) {
                        continue;
                    }

                    int startIndex = vertices.Count;

                    for (int k = 0; k < polygon.Count; k++) {
                        Vector3 worldPosition = polygon[k].worldPosition + triangleNormal * normalOffset;
                        vertices.Add(decalParent.InverseTransformPoint(worldPosition));
                        uvs.Add(GetAtlasUv(polygon[k].projection, decalRadius, atlasIndex));
                    }

                    for (int k = 1; k < polygon.Count - 1; k++) {
                        triangles.Add(startIndex);
                        triangles.Add(startIndex + k);
                        triangles.Add(startIndex + k + 1);
                    }
                }

                Destroy(bakedMesh);
            }

            Mesh mesh = new Mesh {
                name = "Impact Actor Decal Mesh"
            };

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            return mesh;
        }

        private static DecalVertex CreateDecalVertex(Vector3 worldPosition, Vector3 decalCenter, Vector3 tangent, Vector3 bitangent) {
            Vector3 offset = worldPosition - decalCenter;

            return new DecalVertex(
                worldPosition,
                new Vector2(Vector3.Dot(offset, tangent), Vector3.Dot(offset, bitangent))
            );
        }

        private static Vector2 GetAtlasUv(Vector2 projection, float decalRadius, int atlasIndex) {
            int column = atlasIndex % 2;
            int row = atlasIndex / 2;

            float minimumU = column * 0.5f;
            float maximumU = minimumU + 0.5f;
            float maximumV = 1f - row * 0.5f;
            float minimumV = maximumV - 0.5f;

            float u = Mathf.InverseLerp(-decalRadius, decalRadius, projection.x);
            float v = Mathf.InverseLerp(-decalRadius, decalRadius, projection.y);

            return new Vector2(
                Mathf.Lerp(minimumU, maximumU, u),
                Mathf.Lerp(minimumV, maximumV, v)
            );
        }

        private static void GetProjectionAxes(Vector3 normal, out Vector3 tangent, out Vector3 bitangent) {
                    Vector3 reference = Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;

            tangent = Vector3.Cross(reference, normal).normalized;
            bitangent = Vector3.Cross(normal, tangent).normalized;
        }

        private static void ClipPolygon(List<DecalVertex> polygon, float boundary, bool clipX, bool keepGreater) {
            if (polygon.Count == 0) {
                return;
            }

            List<DecalVertex> clippedPolygon = new();

            DecalVertex previousVertex = polygon[polygon.Count - 1];
            bool previousInside = IsInside(previousVertex, boundary, clipX, keepGreater);

            for (int i = 0; i < polygon.Count; i++) {
                DecalVertex currentVertex = polygon[i];
                bool currentInside = IsInside(currentVertex, boundary, clipX, keepGreater);

                if (currentInside != previousInside) {
                    clippedPolygon.Add(Interpolate(previousVertex, currentVertex, boundary, clipX));
                }

                if (currentInside) {
                    clippedPolygon.Add(currentVertex);
                }

                previousVertex = currentVertex;
                previousInside = currentInside;
            }

            polygon.Clear();
            polygon.AddRange(clippedPolygon);
        }

        private static bool IsInside(DecalVertex vertex, float boundary, bool clipX, bool keepGreater) {
            float value = clipX ? vertex.projection.x : vertex.projection.y;
            return keepGreater ? value >= boundary : value <= boundary;
        }

        private static DecalVertex Interpolate(DecalVertex a, DecalVertex b, float boundary, bool clipX) {
            float aValue = clipX ? a.projection.x : a.projection.y;
            float bValue = clipX ? b.projection.x : b.projection.y;
            float amount = Mathf.InverseLerp(aValue, bValue, boundary);

            return new DecalVertex(
                Vector3.Lerp(a.worldPosition, b.worldPosition, amount),
                Vector2.Lerp(a.projection, b.projection, amount)
            );
        }

        private static Vector3 ClosestPointOnTriangle(Vector3 point, Vector3 a, Vector3 b, Vector3 c) {
            Vector3 ab = b - a;
            Vector3 ac = c - a;
            Vector3 ap = point - a;

            float d1 = Vector3.Dot(ab, ap);
            float d2 = Vector3.Dot(ac, ap);

            if (d1 <= 0f && d2 <= 0f) {
                return a;
            }

            Vector3 bp = point - b;
            float d3 = Vector3.Dot(ab, bp);
            float d4 = Vector3.Dot(ac, bp);

            if (d3 >= 0f && d4 <= d3) {
                return b;
            }

            float vc = d1 * d4 - d3 * d2;

            if (vc <= 0f && d1 >= 0f && d3 <= 0f) {
                float v = d1 / (d1 - d3);
                return a + ab * v;
            }

            Vector3 cp = point - c;
            float d5 = Vector3.Dot(ab, cp);
            float d6 = Vector3.Dot(ac, cp);

            if (d6 >= 0f && d5 <= d6) {
                return c;
            }

            float vb = d5 * d2 - d1 * d6;

            if (vb <= 0f && d2 >= 0f && d6 <= 0f) {
                float w = d2 / (d2 - d6);
                return a + ac * w;
            }

            float va = d3 * d6 - d5 * d4;

            if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) {
                float w = (d4 - d3) / ((d4 - d3) + (d5 - d6));
                return b + (c - b) * w;
            }

            float denominator = 1f / (va + vb + vc);
            float triangleV = vb * denominator;
            float triangleW = vc * denominator;

            return a + ab * triangleV + ac * triangleW;
        }

        public readonly struct MeshDecalPlacement {
            public static readonly MeshDecalPlacement Failed = new(false, null, Vector3.zero, Vector3.up);

            public readonly bool succeeded;
            public readonly Transform decalParent;
            public readonly Vector3 point;
            public readonly Vector3 normal;

            public MeshDecalPlacement(bool succeeded, Transform decalParent, Vector3 point, Vector3 normal) {
                this.succeeded = succeeded;
                this.decalParent = decalParent;
                this.point = point;
                this.normal = normal;
            }
        }

        public readonly struct MeshDecalResult {
            public static readonly MeshDecalResult Failed = new(false, null, null);

            public readonly bool succeeded;
            public readonly Transform decalParent;
            public readonly Mesh mesh;

            public MeshDecalResult(bool succeeded, Transform decalParent, Mesh mesh) {
                this.succeeded = succeeded;
                this.decalParent = decalParent;
                this.mesh = mesh;
            }
        }

        private readonly struct DecalVertex {
            public readonly Vector3 worldPosition;
            public readonly Vector2 projection;

            public DecalVertex(Vector3 worldPosition, Vector2 projection) {
                this.worldPosition = worldPosition;
                this.projection = projection;
            }
        }
    }
}
