using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    public class BackgroundSlideshow : MonoBehaviour {
        [Header("Image Loading")] [SerializeField]
        private string resourcesFolder = "MenuBackgrounds";

        [Header("Timing")] [SerializeField] private float holdTime = 6.5f;
        [SerializeField] private float crossfadeTime = 2.5f;

        [Header("Motion")] [SerializeField] private float panRangeX = 120f;
        [SerializeField] private float panRangeY = 55f;
        [SerializeField] private float minZoom = 1.08f;
        [SerializeField] private float maxZoom = 1.22f;
        [SerializeField] private float moveSmoothTime = 5f;
        [SerializeField] private float zoomSmoothTime = 7f;
        [SerializeField] private float targetThreshold = 6f;
        [SerializeField] private float zoomTargetThreshold = 0.01f;
        private VisualElement backgroundA;
        private VisualElement backgroundB;
        private int currentIndex;

        private UIDocument doc;

        private Texture2D[] images;

        private LayerMotion motionA;
        private LayerMotion motionB;
        private bool showingA = true;

        private void Update() {
            UpdateMotion(ref motionA, backgroundA, Time.deltaTime);
            UpdateMotion(ref motionB, backgroundB, Time.deltaTime);
        }

        private void OnEnable() {
            doc = GetComponent<UIDocument>();

            backgroundA = doc.rootVisualElement.Q<VisualElement>("backgroundA");
            backgroundB = doc.rootVisualElement.Q<VisualElement>("backgroundB");

            images = Resources.LoadAll<Texture2D>(resourcesFolder);

            if (images == null || images.Length == 0) {
                Debug.LogWarning("No slideshow images found in Resources/" + resourcesFolder);
                return;
            }

            InitializeMotion(ref motionA);
            InitializeMotion(ref motionB);

            StopAllCoroutines();
            StartCoroutine(RunSlideshow());
        }

        private IEnumerator RunSlideshow() {
            currentIndex = 0;

            SetImage(backgroundA, images[currentIndex]);
            backgroundA.style.opacity = 1f;

            if (images.Length > 1) {
                SetImage(backgroundB, images[(currentIndex + 1) % images.Length]);
            } else {
                SetImage(backgroundB, images[currentIndex]);
            }

            backgroundB.style.opacity = 0f;

            while (true) {
                yield return new WaitForSeconds(holdTime);

                var from = showingA ? backgroundA : backgroundB;
                var to = showingA ? backgroundB : backgroundA;

                currentIndex = (currentIndex + 1) % images.Length;
                SetImage(to, images[currentIndex]);

                if (to == backgroundA) {
                    ResetLayerMotion(ref motionA);
                } else {
                    ResetLayerMotion(ref motionB);
                }

                var t = 0f;

                while (t < crossfadeTime) {
                    t += Time.deltaTime;

                    var fade = Mathf.Clamp01(t / crossfadeTime);
                    fade = EaseInOutCubic(fade);

                    from.style.opacity = 1f - fade;
                    to.style.opacity = fade;

                    yield return null;
                }

                from.style.opacity = 0f;
                to.style.opacity = 1f;

                showingA = !showingA;
            }
        }

        private void SetImage(VisualElement element, Texture2D texture) {
            element.style.backgroundImage = new StyleBackground(texture);
        }

        private void InitializeMotion(ref LayerMotion motion) {
            motion.currentOffset = RandomOffset();
            motion.targetOffset = RandomOffset();
            motion.currentZoom = Random.Range(minZoom, maxZoom);
            motion.targetZoom = Random.Range(minZoom, maxZoom);
            motion.offsetVelocity = Vector2.zero;
            motion.zoomVelocity = 0f;
        }

        private void ResetLayerMotion(ref LayerMotion motion) {
            motion.currentOffset = RandomOffset();
            motion.targetOffset = RandomOffset();
            motion.currentZoom = Random.Range(minZoom, maxZoom);
            motion.targetZoom = Random.Range(minZoom, maxZoom);
            motion.offsetVelocity = Vector2.zero;
            motion.zoomVelocity = 0f;
        }

        private void UpdateMotion(ref LayerMotion motion, VisualElement element, float deltaTime) {
            motion.currentOffset = Vector2.SmoothDamp(
                motion.currentOffset,
                motion.targetOffset,
                ref motion.offsetVelocity,
                moveSmoothTime,
                Mathf.Infinity,
                deltaTime
            );

            motion.currentZoom = Mathf.SmoothDamp(
                motion.currentZoom,
                motion.targetZoom,
                ref motion.zoomVelocity,
                zoomSmoothTime,
                Mathf.Infinity,
                deltaTime
            );

            if (Vector2.Distance(motion.currentOffset, motion.targetOffset) <= targetThreshold) {
                motion.targetOffset = RandomOffsetFarFrom(motion.currentOffset);
            }

            if (Mathf.Abs(motion.currentZoom - motion.targetZoom) <= zoomTargetThreshold) {
                motion.targetZoom = Random.Range(minZoom, maxZoom);
            }

            element.style.translate = new Translate(motion.currentOffset.x, motion.currentOffset.y, 0);
            element.style.scale = new Scale(new Vector2(motion.currentZoom, motion.currentZoom));
        }

        private Vector2 RandomOffset() {
            return new Vector2(
                Random.Range(-panRangeX, panRangeX),
                Random.Range(-panRangeY, panRangeY)
            );
        }

        private Vector2 RandomOffsetFarFrom(Vector2 current) {
            var candidate = RandomOffset();

            var safety = 0;

            while (Vector2.Distance(candidate, current) < 45f && safety < 16) {
                candidate = RandomOffset();
                safety++;
            }

            return candidate;
        }

        private float EaseInOutCubic(float t) {
            if (t < 0.5f) {
                return 4f * t * t * t;
            }

            var f = -2f * t + 2f;
            return 1f - f * f * f / 2f;
        }

        private struct LayerMotion {
            public Vector2 currentOffset;
            public Vector2 targetOffset;
            public Vector2 offsetVelocity;
            public float currentZoom;
            public float targetZoom;
            public float zoomVelocity;
        }
    }
}