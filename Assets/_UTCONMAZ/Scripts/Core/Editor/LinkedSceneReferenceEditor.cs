#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Utconmaz.Core {
    [CustomEditor(typeof(LinkedSceneReference))]
    public sealed class LinkedSceneReferenceEditor : Editor {
        private const float ArrowHeadLength = 0.35f;
        private const float ArrowHeadAngle = 25f;
        private const int MaxChainDepth = 32;

        private void OnSceneGUI() {
            LinkedSceneReference linkedReference = (LinkedSceneReference)target;
            DrawReferenceChain(linkedReference);
        }

        private static void DrawReferenceChain(LinkedSceneReference startReference) {
            LinkedSceneReference currentReference = startReference;
            Color previousColor = Handles.color;

            for (int i = 0; i < MaxChainDepth; i++) {
                if (currentReference == null) {
                    break;
                }

                Transform source = currentReference.transform;
                Transform targetTransform = currentReference.TargetTransform;

                if (targetTransform == null) {
                    break;
                }

                Handles.color = i == 0 ? Color.green : Color.yellow;
                DrawArrow(source.position, targetTransform.position);

                currentReference = targetTransform.GetComponent<LinkedSceneReference>();

                if (currentReference == startReference) {
                    Handles.color = Color.red;
                    DrawArrow(targetTransform.position, startReference.transform.position);
                    break;
                }
            }

            Handles.color = previousColor;
        }

        private static void DrawArrow(Vector3 from, Vector3 to) {
            Vector3 direction = to - from;

            if (direction.sqrMagnitude <= 0.0001f) {
                return;
            }

            Vector3 normalizedDirection = direction.normalized;
            Handles.DrawAAPolyLine(4f, from, to);

            Quaternion lookRotation = Quaternion.LookRotation(normalizedDirection);
            Vector3 right = lookRotation * Quaternion.Euler(0f, 180f + ArrowHeadAngle, 0f) * Vector3.forward;
            Vector3 left = lookRotation * Quaternion.Euler(0f, 180f - ArrowHeadAngle, 0f) * Vector3.forward;

            Handles.DrawAAPolyLine(4f, to, to + right * ArrowHeadLength);
            Handles.DrawAAPolyLine(4f, to, to + left * ArrowHeadLength);
        }
    }
}
#endif
