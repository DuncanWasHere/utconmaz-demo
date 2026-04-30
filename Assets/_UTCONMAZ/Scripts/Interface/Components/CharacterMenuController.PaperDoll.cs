using UnityEngine;

namespace Utconmaz.Interface {
    public partial class CharacterMenuController {
        private RenderTexture previewTexture;
        private GameObject previewStageRoot;
        private GameObject previewInstance;
        private Camera previewCamera;
        private Light previewKeyLight;
        private Light previewFillLight;
        private bool warnedMissingPreviewSource;

        partial void InitializeCharacterPreview() {
            CreatePreviewStage();
            RebuildCharacterPreview();
        }

        partial void UpdateCharacterPreview() {
            if (previewCamera == null || previewInstance == null) {
                return;
            }

            if (rotatePreview) {
                previewInstance.transform.Rotate(Vector3.up, previewRotationSpeed * Time.unscaledDeltaTime, Space.World);
            }

            previewCamera.Render();
        }

        partial void CleanUpCharacterPreview() {
            ClearPreviewInstance();

            if (equipmentDiagram != null) {
                equipmentDiagram.ClearPaperDoll();
            }

            if (previewCamera != null) {
                previewCamera.targetTexture = null;
            }

            if (previewTexture != null) {
                previewTexture.Release();
                Destroy(previewTexture);
                previewTexture = null;
            }

            if (previewStageRoot != null) {
                Destroy(previewStageRoot);
                previewStageRoot = null;
            }

            previewCamera = null;
            previewKeyLight = null;
            previewFillLight = null;
        }

        public void RebuildCharacterPreview() {
            if (equipmentDiagram == null) {
                return;
            }

            ClearPreviewInstance();

            if (!TryCreatePreviewInstance(out previewInstance)) {
                if (!warnedMissingPreviewSource) {
                    Debug.LogWarning("CharacterMenuController: No third-person ActorRenderer source was found for the character menu preview.", this);
                    warnedMissingPreviewSource = true;
                }

                equipmentDiagram.ClearPaperDoll();
                return;
            }

            warnedMissingPreviewSource = false;

            SetLayerRecursively(previewInstance, previewLayer);
            PreparePreviewInstance(previewInstance);
            FitPreviewInstance(previewInstance);

            equipmentDiagram.SetPaperDollTexture(previewTexture);
            previewCamera.Render();
        }

        private bool TryCreatePreviewInstance(out GameObject instance) {
            instance = null;

            GameObject previewSource = GetPreviewSourceObject();

            if (previewSource == null) {
                return false;
            }

            instance = Instantiate(previewSource, previewStageRoot.transform);
            instance.name = previewSource.name + " (Character Menu Preview)";
            instance.SetActive(true);

            return true;
        }

        private GameObject GetPreviewSourceObject() {
            if (actorRenderer != null) {
                return actorRenderer.gameObject;
            }

            if (playerRenderer != null) {
                return playerRenderer.gameObject;
            }

            return null;
        }

        private void PreparePreviewInstance(GameObject instance) {
            Behaviour[] behaviours = instance.GetComponentsInChildren<Behaviour>(true);

            for (int i = 0; i < behaviours.Length; i++) {
                Behaviour behaviour = behaviours[i];

                if (behaviour is Animator) {
                    continue;
                }

                behaviour.enabled = false;
            }

            Collider[] colliders = instance.GetComponentsInChildren<Collider>(true);

            for (int i = 0; i < colliders.Length; i++) {
                colliders[i].enabled = false;
            }

            Rigidbody[] rigidbodies = instance.GetComponentsInChildren<Rigidbody>(true);

            for (int i = 0; i < rigidbodies.Length; i++) {
                rigidbodies[i].isKinematic = true;
                rigidbodies[i].detectCollisions = false;
            }
        }

        private void CreatePreviewStage() {
            previewTexture = new RenderTexture(previewTextureWidth, previewTextureHeight, 16, RenderTextureFormat.ARGB32) {
                name = "Character Menu Preview"
            };
            previewTexture.Create();

            previewStageRoot = new GameObject("Character Menu Preview Stage") {
                hideFlags = HideFlags.HideAndDontSave
            };
            previewStageRoot.transform.position = new Vector3(10000f, 10000f, 10000f);

            GameObject cameraObject = new GameObject("Character Menu Preview Camera") {
                hideFlags = HideFlags.HideAndDontSave
            };
            cameraObject.transform.SetParent(previewStageRoot.transform, false);

            previewCamera = cameraObject.AddComponent<Camera>();
            previewCamera.enabled = false;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            previewCamera.cullingMask = 1 << previewLayer;
            previewCamera.fieldOfView = previewFieldOfView;
            previewCamera.nearClipPlane = 0.01f;
            previewCamera.farClipPlane = 20f;
            previewCamera.targetTexture = previewTexture;
            previewCamera.transform.localPosition = new Vector3(0f, previewCameraHeight, -previewCameraDistance);
            previewCamera.transform.LookAt(previewStageRoot.transform.position + new Vector3(0f, previewCameraHeight, 0f));

            GameObject keyLightObject = new GameObject("Character Menu Preview Key Light") {
                hideFlags = HideFlags.HideAndDontSave
            };
            keyLightObject.transform.SetParent(previewStageRoot.transform, false);

            previewKeyLight = keyLightObject.AddComponent<Light>();
            previewKeyLight.type = LightType.Directional;
            previewKeyLight.intensity = 2.2f;
            previewKeyLight.cullingMask = 1 << previewLayer;
            previewKeyLight.transform.localRotation = Quaternion.Euler(35f, -25f, 0f);

            GameObject fillLightObject = new GameObject("Character Menu Preview Fill Light") {
                hideFlags = HideFlags.HideAndDontSave
            };
            fillLightObject.transform.SetParent(previewStageRoot.transform, false);

            previewFillLight = fillLightObject.AddComponent<Light>();
            previewFillLight.type = LightType.Directional;
            previewFillLight.intensity = 0.75f;
            previewFillLight.cullingMask = 1 << previewLayer;
            previewFillLight.transform.localRotation = Quaternion.Euler(20f, 145f, 0f);
        }

        private void FitPreviewInstance(GameObject instance) {
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);

            if (renderers.Length == 0) {
                Debug.LogWarning($"CharacterMenuController: Preview instance '{instance.name}' has no renderers.", instance);
                return;
            }

            Bounds bounds = renderers[0].bounds;

            for (int i = 1; i < renderers.Length; i++) {
                bounds.Encapsulate(renderers[i].bounds);
            }

            float height = Mathf.Max(0.01f, bounds.size.y);
            float scale = previewTargetModelHeight / height;

            instance.transform.localScale *= scale;

            renderers = instance.GetComponentsInChildren<Renderer>(true);
            bounds = renderers[0].bounds;

            for (int i = 1; i < renderers.Length; i++) {
                bounds.Encapsulate(renderers[i].bounds);
            }

            Vector3 targetCenter = previewStageRoot.transform.position + new Vector3(0f, previewTargetModelHeight * 0.5f, 0f);
            Vector3 offset = targetCenter - bounds.center;

            instance.transform.position += offset;
        }

        private void ClearPreviewInstance() {
            if (previewInstance == null) {
                return;
            }

            Destroy(previewInstance);
            previewInstance = null;
        }

        private static void SetLayerRecursively(GameObject target, int layer) {
            target.layer = layer;

            for (int i = 0; i < target.transform.childCount; i++) {
                SetLayerRecursively(target.transform.GetChild(i).gameObject, layer);
            }
        }
    }
}
