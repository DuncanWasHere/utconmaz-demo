using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    public sealed class DesktopAppWindowController {
        private const float ResizeBorder = 6f;
        private const float CornerResizeBorder = 12f;
        private const float MinimumWidth = 220f;
        private const float MinimumHeight = 140f;
        private const float RestoredWidthRatio = 0.6f;
        private const float RestoredHeightRatio = 0.6f;
        private const float FullscreenEpsilon = 2f;

        private DesktopMenuController desktop;
        private VisualElement dragHandle;
        private Vector2 dragOffset;

        private bool isDragging;
        private bool isResizing;
        private bool restoredFromFullscreenDuringDrag;
        private ResizeMode resizeMode;
        private float startHeight;

        private float startLeft;
        private Vector2 startPointerPosition;
        private float startTop;
        private float startWidth;

        private VisualElement windowShell;

        public void Initialize(
            VisualElement windowRoot,
            VisualElement titleBar,
            DesktopMenuController desktopController
        ) {
            windowShell = windowRoot;
            dragHandle = titleBar;
            desktop = desktopController;

            dragHandle.RegisterCallback<PointerDownEvent>(OnTitleBarPointerDown);
            dragHandle.RegisterCallback<PointerMoveEvent>(OnTitleBarPointerMove);
            dragHandle.RegisterCallback<PointerUpEvent>(OnTitleBarPointerUp);
            dragHandle.RegisterCallback<PointerCaptureOutEvent>(OnTitleBarPointerCaptureOut);

            windowShell.RegisterCallback<PointerDownEvent>(OnWindowPointerDown);
            windowShell.RegisterCallback<PointerMoveEvent>(OnWindowPointerMove);
            windowShell.RegisterCallback<PointerUpEvent>(OnWindowPointerUp);
            windowShell.RegisterCallback<PointerCaptureOutEvent>(OnWindowPointerCaptureOut);
        }

        private void OnTitleBarPointerDown(PointerDownEvent evt) {
            if (isResizing) {
                return;
            }

            if (!IsPointerPositionValid(evt.position) || !IsLocalPositionValid(evt.localPosition)) {
                return;
            }

            isDragging = true;
            restoredFromFullscreenDuringDrag = false;
            dragOffset = evt.localPosition;
            dragHandle.CapturePointer(evt.pointerId);
            desktop.FocusWindow(windowShell);
            evt.StopPropagation();
        }

        private void OnTitleBarPointerMove(PointerMoveEvent evt) {
            if (!isDragging) {
                return;
            }

            if (!IsPointerPositionValid(evt.position)) {
                evt.StopPropagation();
                return;
            }

            if (!restoredFromFullscreenDuringDrag && IsFullscreenWindow()) {
                RestoreFromFullscreenForDrag(evt.position);
                restoredFromFullscreenDuringDrag = true;
            }

            Vector2 position = evt.position;
            windowShell.style.left = position.x - dragOffset.x;
            windowShell.style.top = position.y - dragOffset.y;

            evt.StopPropagation();
        }

        private void OnTitleBarPointerUp(PointerUpEvent evt) {
            isDragging = false;
            restoredFromFullscreenDuringDrag = false;

            if (dragHandle.HasPointerCapture(evt.pointerId)) {
                dragHandle.ReleasePointer(evt.pointerId);
            }

            evt.StopPropagation();
        }

        private void OnTitleBarPointerCaptureOut(PointerCaptureOutEvent evt) {
            isDragging = false;
            restoredFromFullscreenDuringDrag = false;
        }

        private void OnWindowPointerDown(PointerDownEvent evt) {
            if (evt.target == dragHandle || dragHandle.Contains((VisualElement)evt.target)) {
                return;
            }

            if (!IsLocalPositionValid(evt.localPosition) ||
                !TryGetWindowRect(out startLeft, out startTop, out startWidth, out startHeight)) {
                return;
            }

            resizeMode = GetResizeMode(evt.localPosition);

            if (resizeMode == ResizeMode.None) {
                return;
            }

            if (!IsPointerPositionValid(evt.position)) {
                resizeMode = ResizeMode.None;
                return;
            }

            isResizing = true;
            desktop.FocusWindow(windowShell);
            startPointerPosition = evt.position;

            windowShell.CapturePointer(evt.pointerId);
            evt.StopPropagation();
        }

        private void OnWindowPointerMove(PointerMoveEvent evt) {
            if (!isResizing) {
                return;
            }

            if (!IsPointerPositionValid(evt.position)) {
                evt.StopPropagation();
                return;
            }

            float deltaX = evt.position.x - startPointerPosition.x;
            float deltaY = evt.position.y - startPointerPosition.y;

            float newLeft = startLeft;
            float newTop = startTop;
            float newWidth = startWidth;
            float newHeight = startHeight;

            switch (resizeMode) {
                case ResizeMode.Left:
                    ResizeFromLeft(deltaX, ref newLeft, ref newWidth);
                    break;
                case ResizeMode.Right:
                    ResizeFromRight(deltaX, ref newWidth);
                    break;
                case ResizeMode.Top:
                    ResizeFromTop(deltaY, ref newTop, ref newHeight);
                    break;
                case ResizeMode.Bottom:
                    ResizeFromBottom(deltaY, ref newHeight);
                    break;
                case ResizeMode.TopLeft:
                    ResizeFromLeft(deltaX, ref newLeft, ref newWidth);
                    ResizeFromTop(deltaY, ref newTop, ref newHeight);
                    break;
                case ResizeMode.TopRight:
                    ResizeFromRight(deltaX, ref newWidth);
                    ResizeFromTop(deltaY, ref newTop, ref newHeight);
                    break;
                case ResizeMode.BottomLeft:
                    ResizeFromLeft(deltaX, ref newLeft, ref newWidth);
                    ResizeFromBottom(deltaY, ref newHeight);
                    break;
                case ResizeMode.BottomRight:
                    ResizeFromRight(deltaX, ref newWidth);
                    ResizeFromBottom(deltaY, ref newHeight);
                    break;
            }

            if (!AreLayoutValuesValid(newLeft, newTop, newWidth, newHeight)) {
                evt.StopPropagation();
                return;
            }

            windowShell.style.left = newLeft;
            windowShell.style.top = newTop;
            windowShell.style.width = newWidth;
            windowShell.style.height = newHeight;

            evt.StopPropagation();
        }

        private void OnWindowPointerUp(PointerUpEvent evt) {
            isResizing = false;
            resizeMode = ResizeMode.None;

            if (windowShell.HasPointerCapture(evt.pointerId)) {
                windowShell.ReleasePointer(evt.pointerId);
            }

            evt.StopPropagation();
        }

        private void OnWindowPointerCaptureOut(PointerCaptureOutEvent evt) {
            isResizing = false;
            resizeMode = ResizeMode.None;
        }

        private bool IsFullscreenWindow() {
            VisualElement parent = windowShell.parent;
            if (parent == null) {
                return false;
            }

            float parentWidth = parent.resolvedStyle.width;
            float parentHeight = parent.resolvedStyle.height;

            if (!IsFinite(parentWidth) || !IsFinite(parentHeight) || parentWidth <= 0f || parentHeight <= 0f) {
                return false;
            }

            float left = GetCurrentStyleValue(windowShell.style.left, windowShell.resolvedStyle.left);
            float top = GetCurrentStyleValue(windowShell.style.top, windowShell.resolvedStyle.top);
            float width = GetCurrentStyleValue(windowShell.style.width, windowShell.resolvedStyle.width);
            float height = GetCurrentStyleValue(windowShell.style.height, windowShell.resolvedStyle.height);

            if (!AreLayoutValuesValid(left, top, width, height)) {
                return false;
            }

            return Mathf.Abs(left) <= FullscreenEpsilon &&
                   Mathf.Abs(top) <= FullscreenEpsilon &&
                   Mathf.Abs(width - parentWidth) <= FullscreenEpsilon &&
                   Mathf.Abs(height - parentHeight) <= FullscreenEpsilon;
        }

        private void RestoreFromFullscreenForDrag(Vector2 pointerPosition) {
            VisualElement parent = windowShell.parent;
            if (parent == null) {
                return;
            }

            float parentWidth = parent.resolvedStyle.width;
            float parentHeight = parent.resolvedStyle.height;

            if (!IsFinite(parentWidth) || !IsFinite(parentHeight) || parentWidth <= 0f || parentHeight <= 0f) {
                return;
            }

            float restoredWidth = Mathf.Clamp(parentWidth * RestoredWidthRatio, MinimumWidth, parentWidth);
            float restoredHeight = Mathf.Clamp(parentHeight * RestoredHeightRatio, MinimumHeight, parentHeight);

            float normalizedGrabX = 0.5f;
            float titleBarWidth = dragHandle.resolvedStyle.width;
            if (IsFinite(titleBarWidth) && titleBarWidth > 0f) {
                normalizedGrabX = Mathf.Clamp01(dragOffset.x / titleBarWidth);
            }

            float left = pointerPosition.x - restoredWidth * normalizedGrabX;
            float top = pointerPosition.y - Mathf.Min(dragOffset.y, 24f);

            float maxLeft = Mathf.Max(0f, parentWidth - restoredWidth);
            float maxTop = Mathf.Max(0f, parentHeight - restoredHeight);

            left = Mathf.Clamp(left, 0f, maxLeft);
            top = Mathf.Clamp(top, 0f, maxTop);

            if (desktop != null && desktop.TryRestoreDraggedMaximizedWindow(
                    windowShell,
                    left,
                    top,
                    restoredWidth,
                    restoredHeight
                )) {
                dragOffset = new Vector2(pointerPosition.x - left, pointerPosition.y - top);
                return;
            }

            windowShell.style.left = left;
            windowShell.style.top = top;
            windowShell.style.width = restoredWidth;
            windowShell.style.height = restoredHeight;

            dragOffset = new Vector2(pointerPosition.x - left, pointerPosition.y - top);
        }

        private ResizeMode GetResizeMode(Vector2 localPosition) {
            float width = windowShell.resolvedStyle.width;
            float height = windowShell.resolvedStyle.height;

            if (!IsFinite(width) || !IsFinite(height) || width <= 0f || height <= 0f) {
                return ResizeMode.None;
            }

            bool left = localPosition.x >= 0f && localPosition.x <= ResizeBorder;
            bool right = localPosition.x >= width - ResizeBorder && localPosition.x <= width;
            bool top = localPosition.y >= 0f && localPosition.y <= ResizeBorder;
            bool bottom = localPosition.y >= height - ResizeBorder && localPosition.y <= height;

            bool topLeft = localPosition.x >= 0f && localPosition.x <= CornerResizeBorder &&
                           localPosition.y >= 0f && localPosition.y <= CornerResizeBorder;
            bool topRight = localPosition.x >= width - CornerResizeBorder && localPosition.x <= width &&
                            localPosition.y >= 0f && localPosition.y <= CornerResizeBorder;
            bool bottomLeft = localPosition.x >= 0f && localPosition.x <= CornerResizeBorder &&
                              localPosition.y >= height - CornerResizeBorder && localPosition.y <= height;
            bool bottomRight = localPosition.x >= width - CornerResizeBorder && localPosition.x <= width &&
                               localPosition.y >= height - CornerResizeBorder && localPosition.y <= height;

            if (topLeft) {
                return ResizeMode.TopLeft;
            }

            if (topRight) {
                return ResizeMode.TopRight;
            }

            if (bottomLeft) {
                return ResizeMode.BottomLeft;
            }

            if (bottomRight) {
                return ResizeMode.BottomRight;
            }

            if (left) {
                return ResizeMode.Left;
            }

            if (right) {
                return ResizeMode.Right;
            }

            if (top) {
                return ResizeMode.Top;
            }

            if (bottom) {
                return ResizeMode.Bottom;
            }

            return ResizeMode.None;
        }

        private void ResizeFromLeft(float deltaX, ref float newLeft, ref float newWidth) {
            float targetWidth = startWidth - deltaX;

            if (targetWidth < MinimumWidth) {
                float appliedDelta = startWidth - MinimumWidth;
                newLeft = startLeft + appliedDelta;
                newWidth = MinimumWidth;
                return;
            }

            newLeft = startLeft + deltaX;
            newWidth = targetWidth;
        }

        private void ResizeFromRight(float deltaX, ref float newWidth) {
            float targetWidth = startWidth + deltaX;
            newWidth = targetWidth < MinimumWidth ? MinimumWidth : targetWidth;
        }

        private void ResizeFromTop(float deltaY, ref float newTop, ref float newHeight) {
            float targetHeight = startHeight - deltaY;

            if (targetHeight < MinimumHeight) {
                float appliedDelta = startHeight - MinimumHeight;
                newTop = startTop + appliedDelta;
                newHeight = MinimumHeight;
                return;
            }

            newTop = startTop + deltaY;
            newHeight = targetHeight;
        }

        private void ResizeFromBottom(float deltaY, ref float newHeight) {
            float targetHeight = startHeight + deltaY;
            newHeight = targetHeight < MinimumHeight ? MinimumHeight : targetHeight;
        }

        private bool TryGetWindowRect(out float left, out float top, out float width, out float height) {
            left = GetCurrentStyleValue(windowShell.style.left, windowShell.resolvedStyle.left);
            top = GetCurrentStyleValue(windowShell.style.top, windowShell.resolvedStyle.top);
            width = GetCurrentStyleValue(windowShell.style.width, windowShell.resolvedStyle.width);
            height = GetCurrentStyleValue(windowShell.style.height, windowShell.resolvedStyle.height);

            return AreLayoutValuesValid(left, top, width, height);
        }

        private static float GetCurrentStyleValue(StyleLength styleValue, float resolvedValue) {
            if (styleValue.keyword == StyleKeyword.Auto || styleValue.keyword == StyleKeyword.Null) {
                return resolvedValue;
            }

            return styleValue.value.value;
        }

        private static bool AreLayoutValuesValid(float left, float top, float width, float height) {
            return IsFinite(left) && IsFinite(top) && IsFinite(width) && IsFinite(height) && width > 0f && height > 0f;
        }

        private static bool IsPointerPositionValid(Vector2 position) {
            return IsFinite(position.x) && IsFinite(position.y);
        }

        private static bool IsLocalPositionValid(Vector2 position) {
            return IsFinite(position.x) && IsFinite(position.y);
        }

        private static bool IsFinite(float value) {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private enum ResizeMode {
            None,
            Left,
            Right,
            Top,
            Bottom,
            TopLeft,
            TopRight,
            BottomLeft,
            BottomRight
        }
    }
}
