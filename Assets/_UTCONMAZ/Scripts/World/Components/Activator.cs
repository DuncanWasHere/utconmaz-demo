using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Utconmaz.Shaders;

namespace Utconmaz.World {
    [DisallowMultipleComponent]
    public sealed class Activator : MonoBehaviour {
        private const float ClickFlashDuration = 0.10f;
        private const float ClickLightenAmount = 0.35f;

        private const uint OutlineRenderingLayerBit = 1u << 7;
        public static bool InteractionsEnabled = true;

        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineFadeId = Shader.PropertyToID("_OutlineFade");

        [SerializeField] private OutlinePreset outlinePreset;

        [Header("Events")] public UnityEvent onHoverEnter;

        public UnityEvent onHoverExit;
        public UnityEvent onClick;
        private readonly List<uint> originalRenderingLayerMasks = new();

        private readonly List<Renderer> renderers = new();

        private float clickFlashT;

        private float fade;
        private float fadeVel;
        private bool hovered;
        private MaterialPropertyBlock mpb;

        private void Awake() {
            mpb = new MaterialPropertyBlock();

            GetComponentsInChildren(true, renderers);

            originalRenderingLayerMasks.Clear();
            foreach (var r in renderers) {
                originalRenderingLayerMasks.Add(r ? r.renderingLayerMask : 0u);
            }
        }

        private void Update() {
            if (!outlinePreset) {
                return;
            }

            var target = InteractionsEnabled && hovered ? 1f : 0f;
            var time = target > fade ? outlinePreset.fadeInTime : outlinePreset.fadeOutTime;

            fade = Mathf.SmoothDamp(fade, target, ref fadeVel, Mathf.Max(0.0001f, time));
            fade = Mathf.Clamp01(fade);

            var outlinedNow = fade > 0.001f;
            for (var i = 0; i < renderers.Count; i++) {
                var r = renderers[i];
                if (!r) {
                    continue;
                }

                var baseMask = originalRenderingLayerMasks[i];
                r.renderingLayerMask = outlinedNow ? baseMask | OutlineRenderingLayerBit : baseMask;
            }

            if (clickFlashT > 0f) {
                clickFlashT -= Time.deltaTime;
            }

            ApplyMPB();
        }

        public event Action HoverEntered;
        public event Action HoverExited;
        public event Action Clicked;

        public void SetHovered(bool value) {
            if (!InteractionsEnabled) {
                value = false;
            }

            if (hovered == value) {
                return;
            }

            hovered = value;

            if (hovered) {
                GameObject.FindWithTag("InterfaceManager")?.GetComponent<AudioSource>()
                    .PlayOneShot(outlinePreset.hoverSound, outlinePreset.volume);
                onHoverEnter?.Invoke();
                HoverEntered?.Invoke();
            } else {
                onHoverExit?.Invoke();
                HoverExited?.Invoke();
            }
        }

        public void Click() {
            if (!InteractionsEnabled) {
                return;
            }

            clickFlashT = ClickFlashDuration;
            GameObject.FindWithTag("InterfaceManager")?.GetComponent<AudioSource>()
                .PlayOneShot(outlinePreset.clickSound, outlinePreset.volume);

            onClick?.Invoke();
            Clicked?.Invoke();
        }

        private void ApplyMPB() {
            var c = outlinePreset.outlineColor;
            if (clickFlashT > 0f) {
                var k = clickFlashT / ClickFlashDuration;
                c = Color.Lerp(c, Color.white, ClickLightenAmount * k);
            }

            mpb.SetColor(OutlineColorId, c);
            mpb.SetFloat(OutlineFadeId, fade);

            foreach (var r in renderers) {
                if (r) {
                    r.SetPropertyBlock(mpb);
                }
            }
        }
    }
}