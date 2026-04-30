#if UNITY_EDITOR
using UnityEngine;
using Utconmaz.Core;

namespace Utconmaz.Editor {
    public readonly struct ObjectPalettePlacement {
        public readonly Quaternion rotation;
        public readonly float sink;
        public readonly float scale;

        public ObjectPalettePlacement(Quaternion rotation, float sink, float scale) {
            this.rotation = rotation;
            this.sink = sink;
            this.scale = scale;
        }

        public static ObjectPalettePlacement Sample(ObjectPaletteEntry entry) {
            Vector3 angle = new(
                SampleSymmetric(entry.angle.x, entry.angleRandom.x),
                SampleSymmetric(entry.angle.y, entry.angleRandom.y),
                SampleSymmetric(entry.angle.z, entry.angleRandom.z)
            );

            float sink = SampleSymmetric(entry.sink, entry.sinkRandom);
            float scale = Mathf.Max(0.0001f, SampleSymmetric(entry.scale, entry.scaleRandom));

            return new ObjectPalettePlacement(Quaternion.Euler(angle), sink, scale);
        }

        public Vector3 ResolvePosition(Vector3 hitPoint, Vector3 hitNormal) {
            Vector3 normal = hitNormal.sqrMagnitude > 0.0001f ? hitNormal.normalized : Vector3.up;
            return hitPoint - normal * sink;
        }

        public Quaternion ResolveRotation(ObjectPaletteEntry entry, Vector3 hitNormal) {
            if (!entry.conformToSlope) {
                return rotation;
            }

            Vector3 normal = hitNormal.sqrMagnitude > 0.0001f ? hitNormal.normalized : Vector3.up;
            return Quaternion.FromToRotation(Vector3.up, normal) * rotation;
        }

        private static float SampleSymmetric(float value, float random) {
            return value + Random.Range(-random, random);
        }
    }
}
#endif
