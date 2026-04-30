using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Utconmaz.Core;

namespace Utconmaz.Interface {
    public partial class HudMenuController {
        [Header("Prompt Layout")]
        [Tooltip("Horizontal gap in panel pixels between the target frame and prompt stack.")]
        public float promptGap = 14f;

        [Tooltip("Padding in panel pixels from the screen edges.")]
        public float screenPadding = 18f;

        [Tooltip("How far the connector line extends horizontally after leaving the target frame, in panel pixels.")]
        public float elbowInset = 12f;

        [Tooltip("Gap in panel pixels between the end of the connector line and the prompt stack.")]
        public float lineToPromptGap = 10f;

        [Tooltip("Minimum size of the target frame in panel pixels.")]
        public Vector2 minimumFrameSize = new(64f, 48f);

        [Tooltip("Extra padding in panel pixels added around the projected target bounds.")]
        public Vector2 framePadding = new(10f, 8f);

        [Tooltip("How quickly the prompt frame moves toward its target position, in seconds.")]
        public float frameSmoothTime = 0.045f;

        private readonly List<ActiveInteractionEntry> activeInteractionEntries = new();
        private readonly List<PromptEntryState> promptEntries = new();

        private Interactable currentInteractable;
        private TargetFrameElement targetFrame;
        private PromptConnectorElement promptConnector;

        private bool promptDirty;
        private bool hasValidPanelSize;
        private bool loggedMissingPanelSize;
        private bool hasSmoothedRect;

        private Vector2 panelSize;
        private Vector2 smoothedCenter;
        private Vector2 smoothedSize;
        private Vector2 centerVelocity;
        private Vector2 sizeVelocity;

        private float[] holdTimes = Array.Empty<float>();
        private bool[] holdStarted = Array.Empty<bool>();
        private int activeInteractionIndex = -1;

        partial void InitializePromptController() {
            root.RegisterCallback<GeometryChangedEvent>(OnRootGeometryChanged);

            InitializePromptVisuals();
            RefreshPanelSize();
            ClearPrompt();

            GameplayEvents.Subscribe<InteractionFocusEnteredEvent>(OnInteractionFocusEntered);
            GameplayEvents.Subscribe<InteractionFocusExitedEvent>(OnInteractionFocusExited);
            GameplayEvents.Subscribe<InteractionPerformedEvent>(OnInteractionPerformed);
        }

        partial void UpdatePromptController() {
            if (promptDirty) {
                promptDirty = false;
                RebuildPrompt();
            }

            UpdatePromptInteractionInput();
            UpdatePromptPosition();
        }

        partial void CleanUpPromptController() {
            GameplayEvents.Unsubscribe<InteractionFocusEnteredEvent>(OnInteractionFocusEntered);
            GameplayEvents.Unsubscribe<InteractionFocusExitedEvent>(OnInteractionFocusExited);
            GameplayEvents.Unsubscribe<InteractionPerformedEvent>(OnInteractionPerformed);

            if (root != null) {
                root.UnregisterCallback<GeometryChangedEvent>(OnRootGeometryChanged);
            }

            CancelAllPromptHolds();

            activeInteractionEntries.Clear();
            promptEntries.Clear();

            currentInteractable = null;
            targetFrame = null;
            promptConnector = null;

            holdTimes = Array.Empty<float>();
            holdStarted = Array.Empty<bool>();
            activeInteractionIndex = -1;

            hasSmoothedRect = false;
            hasValidPanelSize = false;
            loggedMissingPanelSize = false;
            panelSize = Vector2.zero;
        }

        private void InitializePromptVisuals() {
            promptStack.FrameLayer.Clear();
            promptStack.LineLayer.Clear();

            targetFrame = new TargetFrameElement {
                pickingMode = PickingMode.Ignore
            };

            targetFrame.AddToClassList("prompt-stack__target-frame");
            targetFrame.style.position = Position.Absolute;
            targetFrame.style.left = 0f;
            targetFrame.style.top = 0f;
            targetFrame.style.right = 0f;
            targetFrame.style.bottom = 0f;

            promptConnector = new PromptConnectorElement {
                pickingMode = PickingMode.Ignore
            };

            promptConnector.AddToClassList("prompt-stack__connector");
            promptConnector.style.position = Position.Absolute;
            promptConnector.style.left = 0f;
            promptConnector.style.top = 0f;
            promptConnector.style.right = 0f;
            promptConnector.style.bottom = 0f;

            promptStack.FrameLayer.Add(targetFrame);
            promptStack.FrameLayer.Add(promptStack.FrameLabelShellElement);
            promptStack.LineLayer.Add(promptConnector);
        }

        private void OnRootGeometryChanged(GeometryChangedEvent evt) {
            RefreshPanelSize();
        }

        private void RefreshPanelSize() {
            float width = root.layout.width;
            float height = root.layout.height;

            bool valid =
                !float.IsNaN(width) &&
                !float.IsNaN(height) &&
                !float.IsInfinity(width) &&
                !float.IsInfinity(height) &&
                width > 0f &&
                height > 0f;

            hasValidPanelSize = valid;

            if (!valid) {
                panelSize = Vector2.zero;
                return;
            }

            panelSize = new Vector2(width, height);
            loggedMissingPanelSize = false;
        }

        private void OnInteractionFocusEntered(InteractionFocusEnteredEvent interactionEvent) {
            SetCurrentInteractable(interactionEvent.Interactable);
        }

        private void OnInteractionFocusExited(InteractionFocusExitedEvent interactionEvent) {
            if (interactionEvent.Interactable != currentInteractable) {
                return;
            }

            ClearCurrentInteractable();
        }

        private void OnInteractionPerformed(InteractionPerformedEvent interactionEvent) {
            if (interactionEvent.Interactable != currentInteractable) {
                return;
            }

            promptDirty = true;
        }

        private void SetCurrentInteractable(Interactable interactable) {
            CancelAllPromptHolds();

            currentInteractable = interactable;
            hasSmoothedRect = false;
            centerVelocity = Vector2.zero;
            sizeVelocity = Vector2.zero;

            RebuildPrompt();
        }

        private void ClearCurrentInteractable() {
            CancelAllPromptHolds();

            currentInteractable = null;
            activeInteractionEntries.Clear();
            promptEntries.Clear();

            holdTimes = Array.Empty<float>();
            holdStarted = Array.Empty<bool>();
            activeInteractionIndex = -1;
            hasSmoothedRect = false;

            ClearPrompt();
        }

        private void RebuildPrompt() {
            activeInteractionEntries.Clear();
            promptEntries.Clear();
            activeInteractionIndex = -1;

            if (currentInteractable == null || !currentInteractable.isActiveAndEnabled) {
                holdTimes = Array.Empty<float>();
                holdStarted = Array.Empty<bool>();
                ClearPrompt();
                return;
            }

            IReadOnlyList<Interaction> interactions = currentInteractable.Interactions;

            holdTimes = new float[interactions.Count];
            holdStarted = new bool[interactions.Count];

            string targetName = string.Empty;
            bool targetNameAssigned = false;

            DisplayName displayName = currentInteractable.GetComponentInParent<DisplayName>();

            if (displayName != null) {
                targetName = displayName.GetName();
                targetNameAssigned = !string.IsNullOrWhiteSpace(targetName);
            }

            for (int i = 0; i < interactions.Count; i++) {
                Interaction interaction = interactions[i];

                if (!IsPromptInteractionVisible(interaction)) {
                    continue;
                }

                activeInteractionEntries.Add(new ActiveInteractionEntry {
                    interactionIndex = i,
                    interaction = interaction
                });

                promptEntries.Add(new PromptEntryState {
                    interactionIndex = i,
                    binding = GetBindingDisplayString(interaction.action),
                    label = GetInteractionLabel(interaction),
                    targetName = targetNameAssigned ? string.Empty : targetName,
                    progress = 0f,
                    showProgress = false
                });

                targetNameAssigned = true;
            }

            if (promptEntries.Count == 0) {
                holdTimes = Array.Empty<float>();
                holdStarted = Array.Empty<bool>();
                ClearPrompt();
                return;
            }

            RefreshPromptRows();
            promptStack.style.display = DisplayStyle.Flex;
            UpdatePromptPosition();
        }

        private void UpdatePromptInteractionInput() {
            if (currentInteractable == null || activeInteractionEntries.Count == 0 || playerObject == null) {
                return;
            }

            bool progressChanged = false;

            for (int i = 0; i < activeInteractionEntries.Count; i++) {
                ActiveInteractionEntry entry = activeInteractionEntries[i];

                if (!IsPromptInteractionVisible(entry.interaction)) {
                    continue;
                }

                int interactionIndex = entry.interactionIndex;

                if (interactionIndex < 0 || interactionIndex >= holdTimes.Length ||
                    interactionIndex >= holdStarted.Length) {
                    continue;
                }

                InputAction action = entry.interaction.action.action;
                float holdDuration = Mathf.Max(0.01f, entry.interaction.holdDuration);

                if (action.WasPressedThisFrame()) {
                    if (activeInteractionIndex != -1 && activeInteractionIndex != interactionIndex) {
                        continue;
                    }

                    activeInteractionIndex = interactionIndex;
                    holdStarted[interactionIndex] = true;
                    holdTimes[interactionIndex] = 0f;
                    currentInteractable.NotifyInteractionStarted(interactionIndex, playerObject);
                    SetPromptProgress(interactionIndex, 0f, true);
                    progressChanged = true;
                }

                if (activeInteractionIndex != interactionIndex) {
                    continue;
                }

                if (action.IsPressed()) {
                    holdTimes[interactionIndex] += Time.unscaledDeltaTime;

                    float linearProgress = Mathf.Clamp01(holdTimes[interactionIndex] / holdDuration);
                    float curvedProgress = EvaluateExponentialProgress(linearProgress);

                    SetPromptProgress(interactionIndex, curvedProgress, curvedProgress > 0f);
                    progressChanged = true;

                    if (linearProgress >= 1f) {
                        currentInteractable.NotifyInteractionPerformed(interactionIndex, playerObject);
                        ResetHold(interactionIndex);
                        progressChanged = true;
                        break;
                    }
                } else if (holdStarted[interactionIndex]) {
                    currentInteractable.NotifyInteractionCancelled(interactionIndex, playerObject);
                    ResetHold(interactionIndex);
                    progressChanged = true;
                }
            }

            if (progressChanged) {
                RefreshPromptRows();
            }
        }

        private bool IsPromptInteractionVisible(Interaction interaction) {
            return interaction != null &&
                   interaction.enabled &&
                   !interaction.hidden &&
                   interaction.action != null &&
                   interaction.action.action != null;
        }

        private void SetPromptProgress(int interactionIndex, float progress, bool showProgress) {
            for (int i = 0; i < promptEntries.Count; i++) {
                if (promptEntries[i].interactionIndex != interactionIndex) {
                    continue;
                }

                PromptEntryState entry = promptEntries[i];
                entry.progress = Mathf.Clamp01(progress);
                entry.showProgress = showProgress;
                promptEntries[i] = entry;
                return;
            }
        }

        private void ResetHold(int interactionIndex) {
            if (interactionIndex < 0 || interactionIndex >= holdTimes.Length ||
                interactionIndex >= holdStarted.Length) {
                return;
            }

            holdTimes[interactionIndex] = 0f;
            holdStarted[interactionIndex] = false;
            activeInteractionIndex = -1;
            SetPromptProgress(interactionIndex, 0f, false);
        }

        private void CancelAllPromptHolds() {
            if (currentInteractable != null && playerObject != null) {
                for (int i = 0; i < activeInteractionEntries.Count; i++) {
                    int interactionIndex = activeInteractionEntries[i].interactionIndex;

                    if (interactionIndex >= 0 && interactionIndex < holdStarted.Length && holdStarted[interactionIndex]) {
                        currentInteractable.NotifyInteractionCancelled(interactionIndex, playerObject);
                    }
                }
            }

            for (int i = 0; i < holdTimes.Length; i++) {
                holdTimes[i] = 0f;
            }

            for (int i = 0; i < holdStarted.Length; i++) {
                holdStarted[i] = false;
            }

            activeInteractionIndex = -1;

            for (int i = 0; i < promptEntries.Count; i++) {
                PromptEntryState entry = promptEntries[i];
                entry.progress = 0f;
                entry.showProgress = false;
                promptEntries[i] = entry;
            }

            RefreshPromptRows();
        }

        private void RefreshPromptRows() {
            if (promptStack == null || promptEntries.Count == 0) {
                return;
            }

            List<InteractionPromptViewData> rows = new(promptEntries.Count);

            for (int i = 0; i < promptEntries.Count; i++) {
                PromptEntryState entry = promptEntries[i];

                rows.Add(new InteractionPromptViewData(
                    entry.binding,
                    entry.label,
                    entry.targetName,
                    entry.progress,
                    entry.showProgress
                ));
            }

            promptStack.SetPrompts(rows);
        }

        private void UpdatePromptPosition() {
            if (currentInteractable == null || promptStack == null || root == null) {
                return;
            }

            if (viewCamera == null) {
                viewCamera = Camera.main;
            }

            if (viewCamera == null) {
                Debug.LogError("HudMenuController: No main camera was found while updating prompt position.", this);
                ClearPrompt();
                return;
            }

            RefreshPanelSize();

            if (!hasValidPanelSize) {
                if (!loggedMissingPanelSize) {
                    Debug.LogWarning("HudMenuController: HUD panel layout is not ready yet, so prompt positioning was skipped.", this);
                    loggedMissingPanelSize = true;
                }

                ClearPrompt();
                return;
            }

            if (!TryCalculateTargetRect(currentInteractable, out Rect targetRect)) {
                ClearPrompt();
                return;
            }

            Vector2 targetCenter = targetRect.center;
            Vector2 targetSize = targetRect.size;

            if (!hasSmoothedRect) {
                smoothedCenter = targetCenter;
                smoothedSize = targetSize;
                hasSmoothedRect = true;
            } else {
                smoothedCenter = Vector2.SmoothDamp(smoothedCenter, targetCenter, ref centerVelocity, frameSmoothTime);
                smoothedSize = Vector2.SmoothDamp(smoothedSize, targetSize, ref sizeVelocity, frameSmoothTime);
            }

            Rect smoothedRect = new(
                smoothedCenter.x - smoothedSize.x * 0.5f,
                smoothedCenter.y - smoothedSize.y * 0.5f,
                smoothedSize.x,
                smoothedSize.y
            );

            UpdatePromptLayout(smoothedRect);
        }

        private bool TryCalculateTargetRect(Interactable interactable, out Rect rect) {
            rect = default;

            if (root == null || root.panel == null) {
                Debug.LogError("HudMenuController: Cannot calculate prompt rect because the HUD panel is null.", this);
                return false;
            }

            if (!hasValidPanelSize) {
                return false;
            }

            if (!TryGetInteractableBounds(interactable, out Bounds bounds)) {
                Debug.LogError($"HudMenuController: Failed to get bounds for interactable '{interactable.name}'.", interactable);
                return false;
            }

            Vector3 center = bounds.center;
            Vector3 extents = bounds.extents;

            Vector3[] corners = {
                center + new Vector3(-extents.x, -extents.y, -extents.z),
                center + new Vector3(-extents.x, -extents.y, extents.z),
                center + new Vector3(-extents.x, extents.y, -extents.z),
                center + new Vector3(-extents.x, extents.y, extents.z),
                center + new Vector3(extents.x, -extents.y, -extents.z),
                center + new Vector3(extents.x, -extents.y, extents.z),
                center + new Vector3(extents.x, extents.y, -extents.z),
                center + new Vector3(extents.x, extents.y, extents.z)
            };

            bool anyVisible = false;
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;
            float maxY = float.MinValue;

            for (int i = 0; i < corners.Length; i++) {
                Vector3 viewportPoint = viewCamera.WorldToViewportPoint(corners[i]);

                if (viewportPoint.z <= 0f) {
                    continue;
                }

                float panelX = viewportPoint.x * panelSize.x;
                float panelY = (1f - viewportPoint.y) * panelSize.y;

                if (float.IsNaN(panelX) || float.IsNaN(panelY) || float.IsInfinity(panelX) || float.IsInfinity(panelY)) {
                    Debug.LogWarning(
                        $"HudMenuController: Invalid viewport-to-panel conversion for interactable '{interactable.name}'. " +
                        $"Viewport point: {viewportPoint}, panel size: {panelSize.x}x{panelSize.y}.",
                        interactable
                    );
                    continue;
                }

                anyVisible = true;
                minX = Mathf.Min(minX, panelX);
                maxX = Mathf.Max(maxX, panelX);
                minY = Mathf.Min(minY, panelY);
                maxY = Mathf.Max(maxY, panelY);
            }

            if (!anyVisible) {
                return false;
            }

            float width = Mathf.Max(minimumFrameSize.x, maxX - minX + framePadding.x * 2f);
            float height = Mathf.Max(minimumFrameSize.y, maxY - minY + framePadding.y * 2f);

            float centerX = (minX + maxX) * 0.5f;
            float centerY = (minY + maxY) * 0.5f;

            rect = new Rect(
                centerX - width * 0.5f,
                centerY - height * 0.5f,
                width,
                height
            );

            return true;
        }

        private bool TryGetInteractableBounds(Interactable interactable, out Bounds bounds) {
            bounds = default;

            Collider[] colliders = interactable.GetComponentsInChildren<Collider>();

            bool found = false;

            for (int i = 0; i < colliders.Length; i++) {
                Collider collider = colliders[i];

                if (collider == null || !collider.enabled) {
                    continue;
                }

                if (!found) {
                    bounds = collider.bounds;
                    found = true;
                } else {
                    bounds.Encapsulate(collider.bounds);
                }
            }

            if (found) {
                return true;
            }

            Renderer[] renderers = interactable.GetComponentsInChildren<Renderer>();

            for (int i = 0; i < renderers.Length; i++) {
                Renderer renderer = renderers[i];

                if (renderer == null || !renderer.enabled) {
                    continue;
                }

                if (!found) {
                    bounds = renderer.bounds;
                    found = true;
                } else {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            if (!found) {
                bounds = new Bounds(interactable.transform.position, Vector3.one * 0.5f);
            }

            return true;
        }

        private void UpdatePromptLayout(Rect targetRect) {
            targetFrame.TargetRect = targetRect;
            targetFrame.MarkDirtyRepaint();

            float labelY = targetRect.yMin - 18f;

            if (labelY < screenPadding) {
                labelY = targetRect.yMin + 4f;
            }

            promptStack.SetFrameLabelPosition(new Vector2(targetRect.xMin + 4f, labelY));

            Rect promptRect = MeasurePromptRect();
            bool placeLeft = targetRect.center.x > panelSize.x * 0.5f;

            float promptX = placeLeft
                ? targetRect.xMin - promptGap - promptRect.width
                : targetRect.xMax + promptGap;

            float promptY = targetRect.center.y - promptRect.height * 0.5f;

            float maxX = panelSize.x - promptRect.width - screenPadding;
            float maxY = panelSize.y - promptRect.height - screenPadding;

            promptX = Mathf.Clamp(promptX, screenPadding, Mathf.Max(screenPadding, maxX));
            promptY = Mathf.Clamp(promptY, screenPadding, Mathf.Max(screenPadding, maxY));

            promptStack.SetPosition(new Vector2(promptX, promptY));

            float topRowCenterY = promptY + GetTopRowCenterOffset();
            float promptEdgeX = placeLeft ? promptX + promptRect.width : promptX;
            float lineEndX = placeLeft ? promptEdgeX + lineToPromptGap : promptEdgeX - lineToPromptGap;
            float dir = Mathf.Sign(lineEndX - targetRect.center.x);
            float elbowX = targetRect.center.x + dir * elbowInset;

            promptConnector.Start = new Vector2(targetRect.center.x, targetRect.center.y);
            promptConnector.Elbow = new Vector2(elbowX, topRowCenterY);
            promptConnector.End = new Vector2(lineEndX, topRowCenterY);
            promptConnector.MarkDirtyRepaint();

            promptStack.style.display = DisplayStyle.Flex;
        }

        private Rect MeasurePromptRect() {
            VisualElement container = promptStack.Container;

            float width = 0f;
            float height = 0f;

            for (int i = 0; i < container.childCount; i++) {
                Rect childRect = container[i].layout;

                width = Mathf.Max(width, childRect.width);
                height += childRect.height;
            }

            if (container.childCount > 1) {
                height += (container.childCount - 1) * 3f;
            }

            if (width <= 1f) {
                width = 170f;
            }

            if (height <= 1f) {
                height = container.childCount * 20f + Mathf.Max(0, container.childCount - 1) * 3f;
            }

            return new Rect(0f, 0f, width, height);
        }

        private float GetTopRowCenterOffset() {
            VisualElement container = promptStack.Container;

            if (container.childCount == 0) {
                return 0f;
            }

            Rect firstRect = container[0].layout;

            if (firstRect.height <= 1f) {
                return 10f;
            }

            return firstRect.y + firstRect.height * 0.5f;
        }

        private void ClearPrompt() {
            promptStack.ClearPrompts();

            if (targetFrame != null) {
                targetFrame.TargetRect = Rect.zero;
                targetFrame.MarkDirtyRepaint();
            }

            if (promptConnector != null) {
                promptConnector.Start = Vector2.zero;
                promptConnector.Elbow = Vector2.zero;
                promptConnector.End = Vector2.zero;
                promptConnector.MarkDirtyRepaint();
            }
        }

        private float EvaluateExponentialProgress(float linearProgress) {
            const float exponent = 4f;
            float numerator = Mathf.Exp(exponent * linearProgress) - 1f;
            float denominator = Mathf.Exp(exponent) - 1f;
            return denominator > 0f ? numerator / denominator : linearProgress;
        }

        private string GetBindingDisplayString(InputActionReference actionReference) {
            if (actionReference == null || actionReference.action == null) {
                return "?";
            }

            string display = actionReference.action.GetBindingDisplayString();

            if (string.IsNullOrWhiteSpace(display)) {
                return "?";
            }

            return display.ToUpperInvariant();
        }

        private string GetInteractionLabel(Interaction interaction) {
            if (interaction == null) {
                return string.Empty;
            }

            if (interaction.label == null) {
                return interaction.Id;
            }

            string localizedText = interaction.label.GetLocalizedString();

            if (string.IsNullOrWhiteSpace(localizedText)) {
                return interaction.Id;
            }

            return localizedText;
        }

        private class ActiveInteractionEntry {
            public Interaction interaction;
            public int interactionIndex;
        }

        private struct PromptEntryState {
            public int interactionIndex;
            public string binding;
            public string label;
            public string targetName;
            public float progress;
            public bool showProgress;
        }

        private class PromptConnectorElement : VisualElement {
            private static readonly CustomStyleProperty<Color> ConnectorColorProperty = new("--prompt-connector-color");

            private Color connectorColor = new(0.85f, 0.87f, 0.83f, 0.72f);

            public Vector2 Start { get; set; }
            public Vector2 Elbow { get; set; }
            public Vector2 End { get; set; }

            public PromptConnectorElement() {
                RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyleResolved);
                generateVisualContent += OnGenerateVisualContent;
            }

            private void OnCustomStyleResolved(CustomStyleResolvedEvent evt) {
                if (evt.customStyle.TryGetValue(ConnectorColorProperty, out Color resolvedColor)) {
                    connectorColor = resolvedColor;
                    MarkDirtyRepaint();
                }
            }

            private void OnGenerateVisualContent(MeshGenerationContext context) {
                if (Start == Vector2.zero && Elbow == Vector2.zero && End == Vector2.zero) {
                    return;
                }

                Painter2D painter = context.painter2D;
                painter.lineWidth = 1f;
                painter.strokeColor = connectorColor;

                painter.BeginPath();
                painter.MoveTo(Start);
                painter.LineTo(Elbow);
                painter.LineTo(End);
                painter.Stroke();
            }
        }

        private class TargetFrameElement : VisualElement {
            private static readonly CustomStyleProperty<Color> FrameColorProperty = new("--prompt-frame-color");

            private const float SegmentLength = 12f;
            private const float LineWidth = 1f;

            private Color frameColor = new(0.85f, 0.87f, 0.83f, 0.8f);

            public Rect TargetRect { get; set; }

            public TargetFrameElement() {
                RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyleResolved);
                generateVisualContent += OnGenerateVisualContent;
            }

            private void OnCustomStyleResolved(CustomStyleResolvedEvent evt) {
                if (evt.customStyle.TryGetValue(FrameColorProperty, out Color resolvedColor)) {
                    frameColor = resolvedColor;
                    MarkDirtyRepaint();
                }
            }

            private void OnGenerateVisualContent(MeshGenerationContext context) {
                if (TargetRect.width <= 0f || TargetRect.height <= 0f) {
                    return;
                }

                Painter2D painter = context.painter2D;
                painter.lineWidth = LineWidth;
                painter.strokeColor = frameColor;

                float xMin = TargetRect.xMin;
                float xMax = TargetRect.xMax;
                float yMin = TargetRect.yMin;
                float yMax = TargetRect.yMax;

                float horizontal = Mathf.Min(SegmentLength, TargetRect.width * 0.35f);
                float vertical = Mathf.Min(SegmentLength, TargetRect.height * 0.35f);

                DrawCorner(painter, new Vector2(xMin, yMin), new Vector2(xMin + horizontal, yMin), new Vector2(xMin, yMin + vertical));
                DrawCorner(painter, new Vector2(xMax, yMin), new Vector2(xMax - horizontal, yMin), new Vector2(xMax, yMin + vertical));
                DrawCorner(painter, new Vector2(xMin, yMax), new Vector2(xMin + horizontal, yMax), new Vector2(xMin, yMax - vertical));
                DrawCorner(painter, new Vector2(xMax, yMax), new Vector2(xMax - horizontal, yMax), new Vector2(xMax, yMax - vertical));
            }

            private void DrawCorner(Painter2D painter, Vector2 corner, Vector2 horizontal, Vector2 vertical) {
                painter.BeginPath();
                painter.MoveTo(corner);
                painter.LineTo(horizontal);
                painter.Stroke();

                painter.BeginPath();
                painter.MoveTo(corner);
                painter.LineTo(vertical);
                painter.Stroke();
            }
        }
    }
}
