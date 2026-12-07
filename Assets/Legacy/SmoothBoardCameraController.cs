using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Arrow-puzzle smooth orthographic board camera controller:
/// - ~0.65s cubic ease-out start reveal from 1.12x to 0.94x (or 0.68x on 70+ snake boards) with HUD fade-in
/// - Finger-midpoint 2-touch pinch zoom & cursor-point mouse wheel zoom
/// - Frame-rate-independent exponential damping: 1 - exp(-18 * unscaledDeltaTime)
/// - Elastic rubber-band overscroll outside [minZoomOrtho, maxZoomOrtho] and pan bounds
/// - Inertial momentum pan glide & strict 14px tap-vs-drag discrimination
/// </summary>
public sealed class SmoothBoardCameraController
{
    public const float TapDragThresholdPx = 14f;
    private const float ExponentialRate = 18f;
    private const float RevealDurationSeconds = 0.65f;

    public float FullBoardOrthoSize { get; private set; } = 5.5f;
    public float PlayableOrthoSize { get; private set; } = 5.17f;
    public float MinZoomOrtho { get; private set; } = 1.6f;
    public float MaxZoomOrtho { get; private set; } = 7.2f;
    public Vector2 BoardCenter { get; private set; } = new Vector2(0f, -0.20f);
    public Vector2 BoardHalfExtents { get; private set; } = new Vector2(2.75f, 2.75f);
    public float CellSpacing { get; private set; } = 0.35f;

    public bool IsRevealPlaying { get; private set; }
    public bool SuppressTapThisRelease { get; private set; }

    private float targetOrtho = 5.5f;
    private float currentOrtho = 5.5f;
    private Vector2 targetPos = Vector2.zero;
    private Vector2 currentPos = Vector2.zero;
    private Vector2 panVelocity = Vector2.zero;

    private float revealStartOrtho = 6.16f;
    private float revealEndOrtho = 5.17f;
    private float revealElapsed = 0f;
    private int activeRevealGeneration = -1;
    private Action<float> onHudAlphaChanged;
    private Action<bool> onResetZoomVisibilityChanged;
    private Action onRevealCompleted;
    private bool lastResetZoomVisible = false;

    // Gesture state
    private bool pointerDownSeenForTap = false;
    private bool pointerStartedOverUI = false;
    private bool isDraggingBoard = false;
    private bool wasMultiTouchPinching = false;
    private Vector2 pointerPressScreenPos;
    private Vector2 pointerLastScreenPos;
    private Vector2 pinchLastMidScreen;
    private bool hasPrevPinchMid = false;

    public void ConfigureBoard(
        Camera cam,
        Vector2 center,
        Vector2 halfExtents,
        float fullBoardOrtho,
        float minOrtho,
        float maxOrtho,
        float spacing,
        int snakeCount,
        bool playReveal,
        int generation,
        Action<float> hudAlphaCallback,
        Action<bool> resetZoomCallback,
        Action revealDoneCallback)
    {
        BoardCenter = center;
        BoardHalfExtents = halfExtents;
        CellSpacing = Mathf.Max(0.05f, spacing);
        FullBoardOrthoSize = Mathf.Max(2.5f, fullBoardOrtho);
        MinZoomOrtho = Mathf.Clamp(minOrtho, 0.85f, FullBoardOrthoSize * 0.85f);
        MaxZoomOrtho = Mathf.Max(FullBoardOrthoSize * 1.08f, maxOrtho);

        float endFactor = snakeCount >= 70 ? 0.68f : 0.94f;
        PlayableOrthoSize = Mathf.Clamp(FullBoardOrthoSize * endFactor, MinZoomOrtho, MaxZoomOrtho);

        onHudAlphaChanged = hudAlphaCallback;
        onResetZoomVisibilityChanged = resetZoomCallback;
        onRevealCompleted = revealDoneCallback;
        activeRevealGeneration = generation;

        ResetGestureState();
        panVelocity = Vector2.zero;

        if (!playReveal || cam == null)
        {
            IsRevealPlaying = false;
            targetOrtho = PlayableOrthoSize;
            currentOrtho = PlayableOrthoSize;
            targetPos = BoardCenter;
            currentPos = BoardCenter;
            if (cam != null)
            {
                cam.orthographicSize = currentOrtho;
                cam.transform.position = new Vector3(currentPos.x, currentPos.y, -10f);
            }
            onHudAlphaChanged?.Invoke(1f);
            UpdateResetButtonState(true);
            return;
        }

        revealStartOrtho = FullBoardOrthoSize * 1.12f;
        revealEndOrtho = PlayableOrthoSize;
        revealElapsed = 0f;
        IsRevealPlaying = true;
        currentOrtho = revealStartOrtho;
        targetOrtho = revealStartOrtho;
        currentPos = BoardCenter;
        targetPos = BoardCenter;

        cam.orthographicSize = currentOrtho;
        cam.transform.position = new Vector3(currentPos.x, currentPos.y, -10f);
        onHudAlphaChanged?.Invoke(0f);
        onResetZoomVisibilityChanged?.Invoke(false);
        lastResetZoomVisible = false;
    }

    public void StopRevealAndSnapHud()
    {
        if (!IsRevealPlaying) return;
        IsRevealPlaying = false;
        onHudAlphaChanged?.Invoke(1f);
    }

    public void ResetZoom(Camera cam, bool immediate)
    {
        IsRevealPlaying = false;
        ResetGestureState();
        panVelocity = Vector2.zero;
        targetOrtho = FullBoardOrthoSize;
        targetPos = BoardCenter;

        if (immediate)
        {
            currentOrtho = targetOrtho;
            currentPos = targetPos;
            if (cam != null)
            {
                cam.orthographicSize = currentOrtho;
                cam.transform.position = new Vector3(currentPos.x, currentPos.y, -10f);
            }
        }
        onHudAlphaChanged?.Invoke(1f);
        UpdateResetButtonState(true);
    }

    public void TickReveal(Camera cam, bool isPaused, bool isMenuOverlayOpen, float unscaledDt, int generation)
    {
        if (!IsRevealPlaying) return;

        if (cam == null || isMenuOverlayOpen || generation != activeRevealGeneration)
        {
            IsRevealPlaying = false;
            onHudAlphaChanged?.Invoke(1f);
            return;
        }

        if (isPaused) return;

        float dt = Mathf.Min(unscaledDt, 0.05f);
        revealElapsed += dt;
        float u = Mathf.Clamp01(revealElapsed / RevealDurationSeconds);
        float eased = 1f - Mathf.Pow(1f - u, 3f);

        currentOrtho = Mathf.Lerp(revealStartOrtho, revealEndOrtho, eased);
        targetOrtho = currentOrtho;
        currentPos = BoardCenter;
        targetPos = BoardCenter;

        cam.orthographicSize = currentOrtho;
        cam.transform.position = new Vector3(currentPos.x, currentPos.y, -10f);
        onHudAlphaChanged?.Invoke(Mathf.Clamp01((u - 0.12f) / 0.72f));

        if (u >= 1f)
        {
            IsRevealPlaying = false;
            currentOrtho = revealEndOrtho;
            targetOrtho = revealEndOrtho;
            onHudAlphaChanged?.Invoke(1f);
            UpdateResetButtonState(true);
            onRevealCompleted?.Invoke();
        }
    }

    public void TickInputAndCamera(Camera cam, Func<bool> isPointerOverUI, float unscaledDt, out bool tapTriggered, out Vector2 tapScreenPos)
    {
        tapTriggered = false;
        tapScreenPos = Vector2.zero;
        if (cam == null || IsRevealPlaying) return;

        float dt = Mathf.Clamp(unscaledDt, 0.0001f, 0.05f);
        float aspect = Mathf.Max(0.42f, cam.aspect);
        bool uiBlocked = isPointerOverUI != null && isPointerOverUI();
        int activeTouchCount = GetActiveTouches(out TouchControl touch0, out TouchControl touch1);
        ReadPrimaryPointerState(
            out bool pointerDown,
            out bool pointerHeld,
            out bool pointerUp,
            out Vector2 pointerScreenPos,
            out float scrollWheelDelta);

        // 1. Two-finger pinch zoom anchored cleanly at finger midpoint
        if (activeTouchCount >= 2 && touch0 != null && touch1 != null)
        {
            Vector2 p0 = touch0.position.ReadValue();
            Vector2 p1 = touch1.position.ReadValue();
            Vector2 d0 = touch0.press.wasPressedThisFrame ? Vector2.zero : touch0.delta.ReadValue();
            Vector2 d1 = touch1.press.wasPressedThisFrame ? Vector2.zero : touch1.delta.ReadValue();
            Vector2 prevP0 = p0 - d0;
            Vector2 prevP1 = p1 - d1;
            float prevMag = (prevP0 - prevP1).magnitude;
            float currMag = (p0 - p1).magnitude;
            Vector2 midScreen = (p0 + p1) * 0.5f;

            if (prevMag > 4f && currMag > 4f)
            {
                Vector2 worldBefore = ScreenToWorldAtState(midScreen, targetPos, targetOrtho, aspect);
                float nextRawOrtho = targetOrtho * (prevMag / currMag);
                targetOrtho = ApplyElasticZoom(nextRawOrtho);
                Vector2 worldAfter = ScreenToWorldAtState(midScreen, targetPos, targetOrtho, aspect);
                targetPos += (worldBefore - worldAfter);
            }

            if (hasPrevPinchMid)
            {
                Vector2 prevW = ScreenToWorldAtState(pinchLastMidScreen, targetPos, targetOrtho, aspect);
                Vector2 currW = ScreenToWorldAtState(midScreen, targetPos, targetOrtho, aspect);
                targetPos += (prevW - currW);
            }

            pinchLastMidScreen = midScreen;
            hasPrevPinchMid = true;
            wasMultiTouchPinching = true;
            isDraggingBoard = true;
            pointerDownSeenForTap = false;
            panVelocity = Vector2.zero;
        }
        else
        {
            hasPrevPinchMid = false;

            if (wasMultiTouchPinching)
            {
                if (activeTouchCount == 0 && !pointerHeld && !pointerUp)
                {
                    wasMultiTouchPinching = false;
                    isDraggingBoard = false;
                    pointerDownSeenForTap = false;
                }
            }
            else
            {
                // 2. Cursor-anchored mouse wheel zoom
                if (Mathf.Abs(scrollWheelDelta) > 0.0005f)
                {
                    Vector2 worldBefore = ScreenToWorldAtState(pointerScreenPos, targetPos, targetOrtho, aspect);
                    targetOrtho = Mathf.Clamp(targetOrtho * (1f - scrollWheelDelta * 0.85f), MinZoomOrtho, MaxZoomOrtho);
                    Vector2 worldAfter = ScreenToWorldAtState(pointerScreenPos, targetPos, targetOrtho, aspect);
                    targetPos += (worldBefore - worldAfter);
                    targetPos = ClampPanTarget(targetPos, targetOrtho, aspect);
                    panVelocity = Vector2.zero;
                }

                // 3. Single-pointer pan / 14px tap discrimination
                if (pointerDown)
                {
                    pointerStartedOverUI = uiBlocked;
                    pointerDownSeenForTap = !pointerStartedOverUI;
                    pointerPressScreenPos = pointerScreenPos;
                    pointerLastScreenPos = pointerPressScreenPos;
                    isDraggingBoard = false;
                    panVelocity = Vector2.zero;
                }

                if (pointerUp)
                {
                    bool movedTooFar = Vector2.Distance(pointerScreenPos, pointerPressScreenPos) >= TapDragThresholdPx;
                    tapTriggered = pointerDownSeenForTap && !isDraggingBoard && !movedTooFar && !pointerStartedOverUI && !uiBlocked;
                    tapScreenPos = pointerScreenPos;
                    pointerDownSeenForTap = false;
                    pointerStartedOverUI = false;
                    isDraggingBoard = false;
                }
                else if (!pointerDown && pointerHeld && !pointerStartedOverUI)
                {
                    Vector2 currScreen = pointerScreenPos;
                    if (!isDraggingBoard && Vector2.Distance(currScreen, pointerPressScreenPos) >= TapDragThresholdPx)
                    {
                        isDraggingBoard = true;
                        pointerDownSeenForTap = false;
                        pointerLastScreenPos = currScreen;
                    }

                    if (isDraggingBoard)
                    {
                        Vector2 prevW = ScreenToWorldAtState(pointerLastScreenPos, targetPos, targetOrtho, aspect);
                        Vector2 currW = ScreenToWorldAtState(currScreen, targetPos, targetOrtho, aspect);
                        Vector2 deltaW = prevW - currW;

                        Vector2 desired = targetPos + deltaW;
                        Vector2 clamped = ClampPanTarget(desired, targetOrtho, aspect);
                        float maxElastic = Mathf.Max(CellSpacing * 2.2f, targetOrtho * 0.25f);

                        // Apply elastic rubber-band resistance if pulled outside pan bounds
                        Vector2 appliedPos = new Vector2(
                            Mathf.Abs(desired.x - clamped.x) > 0.001f
                                ? clamped.x + Mathf.Clamp((desired.x - clamped.x) * 0.35f, -maxElastic, maxElastic)
                                : desired.x,
                            Mathf.Abs(desired.y - clamped.y) > 0.001f
                                ? clamped.y + Mathf.Clamp((desired.y - clamped.y) * 0.35f, -maxElastic, maxElastic)
                                : desired.y);

                        Vector2 effectiveDelta = appliedPos - targetPos;
                        targetPos = appliedPos;

                        bool atEdge = Mathf.Abs(desired.x - clamped.x) > 0.01f || Mathf.Abs(desired.y - clamped.y) > 0.01f;
                        if (atEdge)
                        {
                            panVelocity = Vector2.zero;
                        }
                        else
                        {
                            Vector2 instVel = Vector2.ClampMagnitude(effectiveDelta / dt, 26f);
                            float velBlend = 1f - Mathf.Exp(-ExponentialRate * dt);
                            panVelocity = Vector2.Lerp(panVelocity, instVel, velBlend);
                        }

                        pointerLastScreenPos = currScreen;
                    }
                }
            }
        }

        // 4. Release spring-back & inertial momentum glide when not actively gesturing
        bool activelyGesturing = activeTouchCount >= 2 || isDraggingBoard;
        if (!activelyGesturing)
        {
            targetOrtho = Mathf.Clamp(targetOrtho, MinZoomOrtho, MaxZoomOrtho);

            if (panVelocity.sqrMagnitude > 0.0004f)
            {
                targetPos += panVelocity * dt;
                panVelocity *= Mathf.Exp(-6.8f * dt);
            }
            else
            {
                panVelocity = Vector2.zero;
            }

            Vector2 clampedTarget = ClampPanTarget(targetPos, targetOrtho, aspect);
            if ((targetPos - clampedTarget).sqrMagnitude > 0.00001f)
            {
                float springK = 1f - Mathf.Exp(-14f * dt);
                targetPos = Vector2.Lerp(targetPos, clampedTarget, springK);
                panVelocity *= 0.55f;
            }
        }

        // 5. Frame-rate-independent exponential smoothing applied to Camera
        float damp = 1f - Mathf.Exp(-ExponentialRate * dt);
        currentOrtho = Mathf.Lerp(currentOrtho, targetOrtho, damp);
        currentPos = Vector2.Lerp(currentPos, targetPos, damp);

        if (Mathf.Abs(currentOrtho - targetOrtho) < 0.0002f) currentOrtho = targetOrtho;
        if ((currentPos - targetPos).sqrMagnitude < 0.000001f) currentPos = targetPos;

        cam.orthographicSize = currentOrtho;
        cam.transform.position = new Vector3(currentPos.x, currentPos.y, -10f);

        UpdateResetButtonState(false);
    }

    public void ResetGestureState()
    {
        pointerDownSeenForTap = false;
        pointerStartedOverUI = false;
        isDraggingBoard = false;
        wasMultiTouchPinching = false;
        hasPrevPinchMid = false;
    }

    private static int GetActiveTouches(out TouchControl first, out TouchControl second)
    {
        first = null;
        second = null;
        Touchscreen ts = Touchscreen.current;
        if (ts == null) return 0;

        int count = 0;
        var touches = ts.touches;
        for (int i = 0; i < touches.Count; i++)
        {
            TouchControl touch = touches[i];
            if (!touch.press.isPressed) continue;
            if (count == 0) first = touch;
            else if (count == 1) second = touch;
            count++;
        }
        return count;
    }

    private static void ReadPrimaryPointerState(
        out bool pressedDown,
        out bool held,
        out bool releasedUp,
        out Vector2 screenPos,
        out float scrollDelta)
    {
        pressedDown = false;
        held = false;
        releasedUp = false;
        screenPos = Vector2.zero;
        scrollDelta = 0f;

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            scrollDelta = mouse.scroll.ReadValue().y / 1200f;
            screenPos = mouse.position.ReadValue();
        }

        Touchscreen ts = Touchscreen.current;
        if (ts != null)
        {
            TouchControl pt = ts.primaryTouch;
            bool touchDown = pt.press.wasPressedThisFrame;
            bool touchHeld = pt.press.isPressed;
            bool touchUp = pt.press.wasReleasedThisFrame;
            if (touchDown || touchHeld || touchUp)
            {
                pressedDown = touchDown;
                held = touchHeld;
                releasedUp = touchUp;
                screenPos = pt.position.ReadValue();
                return;
            }
        }

        if (mouse != null)
        {
            pressedDown = mouse.leftButton.wasPressedThisFrame;
            held = mouse.leftButton.isPressed;
            releasedUp = mouse.leftButton.wasReleasedThisFrame;
        }
    }

    private float ApplyElasticZoom(float rawOrtho)
    {
        if (rawOrtho < MinZoomOrtho)
        {
            float overshoot = MinZoomOrtho - rawOrtho;
            return Mathf.Max(MinZoomOrtho * 0.78f, MinZoomOrtho - overshoot * 0.42f);
        }
        if (rawOrtho > MaxZoomOrtho)
        {
            float overshoot = rawOrtho - MaxZoomOrtho;
            return Mathf.Min(MaxZoomOrtho * 1.18f, MaxZoomOrtho + overshoot * 0.42f);
        }
        return rawOrtho;
    }

    private Vector2 ClampPanTarget(Vector2 desiredPos, float ortho, float aspect)
    {
        if (ortho >= FullBoardOrthoSize - 0.05f)
            return BoardCenter;

        float fallbackOffset = Mathf.Max(0f, (FullBoardOrthoSize - ortho) * 0.85f);
        float maxOffsetX = Mathf.Max(
            fallbackOffset,
            BoardHalfExtents.x + CellSpacing * 0.7f - ortho * aspect * 0.55f);
        float maxOffsetY = Mathf.Max(
            fallbackOffset,
            BoardHalfExtents.y + CellSpacing * 1.1f - ortho * 0.45f);

        return new Vector2(
            Mathf.Clamp(desiredPos.x, BoardCenter.x - maxOffsetX, BoardCenter.x + maxOffsetX),
            Mathf.Clamp(desiredPos.y, BoardCenter.y - maxOffsetY, BoardCenter.y + maxOffsetY));
    }

    private static Vector2 ScreenToWorldAtState(Vector2 screenPt, Vector2 camXY, float orthoSize, float aspect)
    {
        float nx = (screenPt.x / Mathf.Max(1f, Screen.width)) * 2f - 1f;
        float ny = (screenPt.y / Mathf.Max(1f, Screen.height)) * 2f - 1f;
        return new Vector2(camXY.x + nx * orthoSize * aspect, camXY.y + ny * orthoSize);
    }

    private void UpdateResetButtonState(bool force)
    {
        bool shouldShow = !IsRevealPlaying
            && (currentOrtho < FullBoardOrthoSize * 0.88f - 0.08f
                || Vector2.Distance(currentPos, BoardCenter) > 0.25f);
        if (force || shouldShow != lastResetZoomVisible)
        {
            lastResetZoomVisible = shouldShow;
            onResetZoomVisibilityChanged?.Invoke(shouldShow);
        }
    }
}
