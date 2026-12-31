#nullable enable
using ImGuiNET;
using T3.Editor.App.Gestures;
using T3.Core.Animation;
using T3.Core.Operator;
using T3.Core.Operator.Interfaces;
using T3.Core.Utils;
using T3.Core.Utils.Math3d;
using T3.Editor.Gui.Interaction.Keyboard;
using T3.Editor.Gui.Interaction.TransformGizmos;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;

namespace T3.Editor.Gui.Interaction.Camera;

/// <summary>
/// Controls the manipulation of camera view within an 3d output window.
/// Each output window has its own instance. 
/// </summary>
internal sealed class CameraInteraction
{
    internal static ICameraManipulator[] ManipulationDevices = [];

    /// <summary>
    /// Called by a panel drawn over a 3d view while the mouse is over it, before the camera is updated, so scrolling,
    /// dragging or typing there doesn't steer the camera.
    /// </summary>
    internal static void ClaimMouseForPanel()
    {
        _frameMouseWasClaimedByPanel = ImGui.GetFrameCount();
    }

    /// <summary>For content drawn before the panels over it, which therefore only knows about the last frame.</summary>
    internal static bool WasMouseClaimedByPanel => ImGui.GetFrameCount() - _frameMouseWasClaimedByPanel <= 1;

    internal void Update(ICamera? camera, bool allowCameraInteraction)
    {
        TrackWhereDragsStarted();

        if (camera == null)
            return;
        
        if (!camera.CameraTarget._IsFinite() || !camera.CameraPosition._IsFinite() ||  !_intendedSetup.Position._IsFinite() || !_smoothedSetup.Position._IsFinite() || !_intendedSetup.Target._IsFinite() || !_smoothedSetup.Target._IsFinite())
        {
            _intendedSetup.Reset();
            _smoothedSetup.Reset();
            camera.CameraTarget = _intendedSetup.Target;
            camera.CameraPosition = _intendedSetup.Position;
        }
        
        // Writing into an animated camera sets a key at the current time, so any damping or sliding
        // that outlives a time change would leave a key on every frame the time moves on.
        var timeInBars = Playback.Current.TimeInBars;
        var animationTimeChanged = timeInBars != _lastTimeInBars;
        _lastTimeInBars = timeInBars;
        if (animationTimeChanged && IsAnimated(camera))
        {
            StopAndSyncTo(camera);
            return;
        }

        var cameraNodeModified = !_smoothedSetup.Matches(camera) && !_intendedSetup.Matches(camera);
        if (cameraNodeModified)
        {
            StopAndSyncTo(camera);
            return;
        }

        _isOrthographic = camera is ViewCamera { IsOrthographic: true };
        _viewAxis.ComputeForCamera(camera);
        //_deltaTime = ImGui.GetIO().DeltaTime;
        _deltaTime = (float)(Playback.LastFrameDuration).ClampMax(4/60f);

        var cameraSwitched = camera != _lastCameraNode;
        if (cameraSwitched)
        {
            StopAndSyncTo(camera);
            _lastCameraNode = camera;
        }

        var wasManipulated = false;

        if (allowCameraInteraction)
        {
            wasManipulated |= ManipulateCameraByMouse();
            wasManipulated |= ManipulateCameraByKeyboard();
        }

        var frameTime = ImGui.GetTime();

        foreach (var device in ManipulationDevices)
        {
            device.ManipulateCamera(_intendedSetup, frameTime);
        }

        var updateRequired = ComputeSmoothMovement(wasManipulated);
        if (!updateRequired)
            return;

        camera.CameraPosition = _smoothedSetup.Position;
        camera.CameraTarget = _smoothedSetup.Target;
    }

    public void ResetView()
    {
        _moveVelocity = Vector3.Zero;
        _intendedSetup.Reset();
    }

    public void SetView(ICamera camera)
    {
        StopAndSyncTo(camera);
        _lastCameraNode = camera;
    }

    /// <summary>Turns the view to look from the given side of the target.</summary>
    internal void LookFrom(Vector3 side)
    {
        _moveVelocity = Vector3.Zero;
        _orbitVelocity = Vector2.Zero;
        _intendedSetup.LookFrom(side);
    }

    /// <summary>For owners that decide on their own what the key for resetting does.</summary>
    internal bool IsResetHandledByOwner;

    internal void MoveTo(Vector3 position, Vector3 target)
    {
        _moveVelocity = Vector3.Zero;
        _orbitVelocity = Vector2.Zero;
        _intendedSetup.Position = position;
        _intendedSetup.Target = target;
    }

    /// <summary>Moves the target without turning the view.</summary>
    /// <param name="distance">0 keeps the current distance.</param>
    internal void CenterOn(Vector3 target, float distance)
    {
        var fromTarget = _intendedSetup.Position - _intendedSetup.Target;
        if (distance > 0 && fromTarget.LengthSquared() > 0)
            fromTarget = Vector3.Normalize(fromTarget) * distance;

        MoveTo(target + fromTarget, target);
    }

    internal bool IsCenteredOn(Vector3 target, float distance)
    {
        var currentDistance = Vector3.Distance(_intendedSetup.Position, _intendedSetup.Target);
        var tolerance = 0.001f * currentDistance;
        return Vector3.Distance(_intendedSetup.Target, target) <= tolerance
               && (distance <= 0 || MathF.Abs(currentDistance - distance) <= tolerance);
    }

    /// <summary>Moves the target and looks at it from the given side, keeping the distance.</summary>
    internal void LookAt(Vector3 target, Vector3 side)
    {
        _intendedSetup.Position += target - _intendedSetup.Target;
        _intendedSetup.Target = target;
        LookFrom(side);
    }

    internal void OrbitByPixels(Vector2 dragDelta)
    {
        _orbitVelocity += new Vector2(dragDelta.X, -dragDelta.Y) * _deltaTime * -0.1f;
    }

    internal bool IsMovedByKeyboard => ImGui.GetFrameCount() - _lastFrameMovedByKeyboard <= 1;

    private void StopAndSyncTo(ICamera camera)
    {
        _moveVelocity = Vector3.Zero;
        _orbitVelocity = Vector2.Zero;
        _intendedSetup.SetTo(camera);
        _smoothedSetup.SetTo(camera);
    }

    private static bool IsAnimated(ICamera camera)
    {
        return camera is Instance { Parent: not null } instance
               && instance.Parent.Symbol.Animator.IsInstanceAnimated(instance);
    }

    private bool ComputeSmoothMovement(bool isInteracting)
    {
        var stillDamping = !_smoothedSetup.MatchesSetup(_intendedSetup);
        var stillSliding = _moveVelocity.Length() > CameraInteractionParameters.StopDistanceThreshold;
        var stillOrbiting = _orbitVelocity.Length() > 0.0002f;

        var cameraIsStillMoving = stillDamping
                                  || stillSliding
                                  || stillOrbiting
                                  || _manipulatedByMouseWheel
                                  || _manipulatedByKeyboard;

        if (!isInteracting && !cameraIsStillMoving)
        {
            _smoothedSetup.SetTo(_intendedSetup);
            _orbitVelocity = Vector2.Zero;
            _moveVelocity = Vector3.Zero;
            return false;
        }

        if (_orbitVelocity.Length() > 0.0002f)
        {
            ApplyOrbitVelocity(_orbitVelocity);
            _orbitVelocity = Vector2.Lerp(_orbitVelocity, Vector2.Zero, (_deltaTime * CameraInteractionParameters.OrbitHorizontalDamping * 60).ClampMax(1f));
        }

        var maxVelocityForScale = _viewAxis.ViewDistance.Length() * CameraInteractionParameters.MaxMoveVelocity * UserSettings.Config.CameraSpeed;
        if (_moveVelocity.Length() > maxVelocityForScale)
        {
            _moveVelocity *= maxVelocityForScale / _moveVelocity.Length();
        }

        if (!_manipulatedByKeyboard)
        {
            _moveVelocity = Vector3.Lerp(_moveVelocity, Vector3.Zero, (_deltaTime * CameraInteractionParameters.CameraMoveDamping * 60f).ClampMax(1f));
        }

        MoveBy(_moveVelocity * _deltaTime);

        _smoothedSetup.BlendTo(_intendedSetup, (CameraInteractionParameters.CameraDamping * _deltaTime * 60f).Clamp(0,1));

        _manipulatedByMouseWheel = false;
        _manipulatedByKeyboard = false;
        return true;
    }

    private void MoveBy(Vector3 offset)
    {
        if (_isOrthographic)
        {
            // Moving along the view direction wouldn't change an orthographic image, so it zooms at the target instead
            var view = _intendedSetup.Target - _intendedSetup.Position;
            var distance = view.Length();
            if (distance > 0)
            {
                var direction = view / distance;
                var forward = Vector3.Dot(offset, direction);
                offset -= direction * forward;
                _intendedSetup.Position = _intendedSetup.Target - view * MathF.Exp(-forward / distance);
            }
        }

        _intendedSetup.Position += offset;
        _intendedSetup.Target += offset;
    }

    private bool ManipulateCameraByMouse()
    {
        UpdateViewDrag();
        var modified = HandleViewDrag();
        if (!IsViewHovered())
            return modified;

        if (PointerGestures.PansWithScroll)
        {
            modified |= HandleTrackpadScroll();
        }
        else
        {
            modified |= HandleMouseWheel();
        }

        modified |= HandlePinch();
        if (UserSettings.Config.CameraMouseScheme == UserSettings.CameraMouseSchemes.Select)
            return modified;

        if (IsDraggingFromInside(ImGuiMouseButton.Left))
        {
            if (ImGui.GetIO().KeyAlt)
            {
                Pan();
            }
            else if (ImGui.GetIO().KeyCtrl)
            {
                modified |= LookAround();
            }
            else
            {
                modified |= OrbitByMouse();
            }
        }
        else if (IsDraggingFromInside(ImGuiMouseButton.Right) && !CustomComponents.IsDragScrolling && !ScalableCanvas.IsAnyCanvasDragged)
        {
            modified |= Pan();
        }
        else if (IsDraggingFromInside(ImGuiMouseButton.Middle))
        {
            modified |= LookAround();
        }

        return modified;
    }

    /// <summary>
    /// Picks what a drag of the Select scheme does when its button goes down. It stays the same until the button is
    /// released, even if a modifier is let go or the cursor leaves the view. Panning is tracked separately, because it
    /// interrupts the other drags while the middle button is held.
    /// </summary>
    private void UpdateViewDrag()
    {
        if (_viewDrag != ViewDrags.None && !ImGui.IsMouseDown(_viewDragButton))
            _viewDrag = ViewDrags.None;

        if (!ImGui.IsMouseDown(ImGuiMouseButton.Middle))
            _isPanning = false;

        if (UserSettings.Config.CameraMouseScheme != UserSettings.CameraMouseSchemes.Select)
            return;

        var isHovered = IsViewHovered();
        if (ImGui.IsMouseClicked(ImGuiMouseButton.Middle) && (isHovered || _viewDrag != ViewDrags.None))
        {
            _isPanning = true;
            _orbitVelocity = Vector2.Zero;
        }

        if (_viewDrag != ViewDrags.None || !isHovered)
            return;

        var isAltDown = ImGui.GetIO().KeyAlt;
        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left) && isAltDown)
        {
            StartViewDrag(ViewDrags.Orbit, ImGuiMouseButton.Left);
        }
        else if (ImGui.IsMouseClicked(ImGuiMouseButton.Right))
        {
            var viewDrag = isAltDown ? ViewDrags.Zoom
                           : ImGui.GetIO().KeyCtrl ? ViewDrags.LookAround
                           : ViewDrags.OrbitAndFly;
            StartViewDrag(viewDrag, ImGuiMouseButton.Right);

            // ImGui only focuses on a left click, and without focus WASD would also trigger shortcuts of the graph
            ImGui.SetWindowFocus();
        }
    }

    private void StartViewDrag(ViewDrags viewDrag, ImGuiMouseButton button)
    {
        _viewDrag = viewDrag;
        _viewDragButton = button;
    }

    private bool HandleViewDrag()
    {
        var dragButton = _isPanning ? ImGuiMouseButton.Middle : _viewDragButton;
        if ((!_isPanning && _viewDrag == ViewDrags.None) || !ImGui.IsMouseDragging(dragButton) || ScalableCanvas.IsAnyCanvasDragged)
            return false;

        var dragDelta = ImGui.GetIO().MouseDelta;
        if (dragDelta == Vector2.Zero)
            return false;

        if (_isPanning)
        {
            PanByPixels(dragDelta);
            return true;
        }

        switch (_viewDrag)
        {
            case ViewDrags.Orbit:
            case ViewDrags.OrbitAndFly:
                return OrbitByMouse();

            case ViewDrags.Zoom:
                ZoomByPixels(dragDelta.X - dragDelta.Y);
                return true;

            default:
                LookAroundByPixels(dragDelta);
                return true;
        }
    }

    private bool OrbitByMouse()
    {
        var dragDelta = ImGui.GetIO().MouseDelta;
        if (dragDelta == Vector2.Zero)
            return false;

        OrbitByPixels(dragDelta);
        return true;
    }

    /** Positive moves closer. */
    private void ZoomByPixels(float pixels)
    {
        var viewDistance = _intendedSetup.Position - _intendedSetup.Target;
        _intendedSetup.Position = _intendedSetup.Target + viewDistance * MathF.Exp(-pixels * ZoomPerPixel);
        _manipulatedByMouseWheel = true;
    }

    /// <summary>
    /// Remembers for each button whether it was pressed over this view. A drag that started elsewhere, like moving an
    /// operator in the graph, must not steer the camera when it passes over the output.
    /// </summary>
    private void TrackWhereDragsStarted()
    {
        var isHovered = IsViewHovered();
        for (var buttonIndex = 0; buttonIndex < _dragStartedInView.Length; buttonIndex++)
        {
            if (ImGui.IsMouseClicked((ImGuiMouseButton)buttonIndex))
                _dragStartedInView[buttonIndex] = isHovered;
        }
    }

    private static bool IsViewHovered()
    {
        return ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByPopup | ImGuiHoveredFlags.ChildWindows
                                                                                       | ImGuiHoveredFlags.NoPopupHierarchy)
               && _frameMouseWasClaimedByPanel != ImGui.GetFrameCount();
    }

    private bool IsDraggingFromInside(ImGuiMouseButton button)
    {
        return _dragStartedInView[(int)button] && ImGui.IsMouseDragging(button);
    }

    private bool HandleMouseWheel()
    {
        var delta = ImGui.GetIO().MouseWheel;
        if (Math.Abs(delta) < 0.01f)
            return false;

        var viewDistance = _intendedSetup.Position - _intendedSetup.Target;
        var zoomFactorForCurrentFramerate = 1 + (CameraInteractionParameters.ZoomSpeed * FrameDurationFactor);

        if (_viewDrag == ViewDrags.OrbitAndFly)
        {
            if (delta < 0)
            {
                UserSettings.Config.CameraSpeed /= zoomFactorForCurrentFramerate;
            }
            else
            {
                UserSettings.Config.CameraSpeed *= zoomFactorForCurrentFramerate;
            }
        }
        else
        {
            if (delta < 0)
            {
                viewDistance *= zoomFactorForCurrentFramerate;
            }

            if (delta > 0)
            {
                viewDistance /= zoomFactorForCurrentFramerate;
            }

            _intendedSetup.Position = _intendedSetup.Target + viewDistance;
            _manipulatedByMouseWheel = true;
        }

        return true;
    }

    /**
     * Two fingers orbit like a left drag; Shift pans, Alt zooms and Ctrl looks around, so a trackpad needs no buttons.
     */
    private bool HandleTrackpadScroll()
    {
        // Includes the glide after a flick, so the view keeps turning for a moment without input.
        var panInPixels = PointerGestures.PanDelta;
        if (panInPixels.LengthSquared() < 0.0001f)
            return false;

        // The direction a drag would take, so the scene follows the fingers as the graph canvas does.
        var dragDelta = new Vector2(-panInPixels.X, panInPixels.Y);
        var io = ImGui.GetIO();
        if (io.KeyCtrl)
        {
            LookAroundByPixels(dragDelta);
        }
        else if (io.KeyAlt)
        {
            ZoomByPixels(-dragDelta.Y);
        }
        else if (io.KeyShift)
        {
            PanByPixels(dragDelta);
        }
        else
        {
            ApplyOrbitVelocity(new Vector2(-dragDelta.X, dragDelta.Y) * TrackpadOrbitRadiansPerPixel);
        }

        return true;
    }

    private bool HandlePinch()
    {
        var zoomFactor = PointerGestures.ZoomFactor;
        if (zoomFactor == 1)
            return false;

        var viewDistance = _intendedSetup.Position - _intendedSetup.Target;
        _intendedSetup.Position = _intendedSetup.Target + viewDistance / zoomFactor;
        _manipulatedByMouseWheel = true;
        return true;
    }

    private bool LookAround()
    {
        if (!ImGui.IsWindowHovered())
            return false;

        var dragDelta = ImGui.GetIO().MouseDelta;
        if (dragDelta.Length() == 0)
            return false;

        LookAroundByPixels(dragDelta);
        return true;
    }

    private void LookAroundByPixels(Vector2 dragDelta)
    {
        var yawLeft = -dragDelta.X * CameraInteractionParameters.RotateMouseSensitivity * 1.5f;
        var pitchUp = -dragDelta.Y * CameraInteractionParameters.RotateMouseSensitivity * 1.5f;
        _intendedSetup.LookAround(yawLeft, pitchUp);
    }

    /// <summary>
    /// Turns the camera around its target: X turns the view left, Y down (as the drag directions are). Stops at the
    /// poles instead of flipping over.
    /// </summary>
    private void ApplyOrbitVelocity(Vector2 orbitVelocity)
    {
        _intendedSetup.Orbit(orbitVelocity.X, -orbitVelocity.Y);
    }

    private bool Pan()
    {
        if (!ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows))
            return false;

        var dragDelta = ImGui.GetIO().MouseDelta;
        if (dragDelta.Length() == 0)
            return false;

        PanByPixels(dragDelta);
        return false;
    }

    private void PanByPixels(Vector2 dragDelta)
    {
        var factorX = dragDelta.X / CameraInteractionParameters.RenderWindowHeight;
        var factorY = dragDelta.Y / CameraInteractionParameters.RenderWindowHeight;

        var length = (_intendedSetup.Target - _intendedSetup.Position).Length() * UserSettings.Config.CameraSpeed;
        var delta = _viewAxis.Left * factorX * length
                    + _viewAxis.Up * factorY * length;

        _intendedSetup.Position += delta;
        _intendedSetup.Target += delta;
    }

    private bool ManipulateCameraByKeyboard()
    {
        if (!IsViewHovered() || ImGui.GetIO().KeyCtrl)
            return false;

        if (!ImGui.IsWindowFocused(ImGuiFocusedFlags.ChildWindows))
            return false;

        var wasModified = false;
        if (UserSettings.Config.CameraMouseScheme != UserSettings.CameraMouseSchemes.Select || _viewDrag == ViewDrags.OrbitAndFly)
        {
            KeyActionHandling.ClaimCameraKeys();
            wasModified = MoveByKeyboard();
            if (wasModified)
                _lastFrameMovedByKeyboard = ImGui.GetFrameCount();
        }

        if (!IsResetHandledByOwner && UserActions.CameraReset.Triggered())
        {
            _moveVelocity = Vector3.Zero;
            _intendedSetup.Reset();
            wasModified = true;
        }

        if (UserActions.CameraFocusSelection.Triggered())
        {
            _moveVelocity = Vector3.Zero;
            _intendedSetup.Target = TransformGizmoHandling.GetLatestSelectionCenter();
            wasModified = true;
        }

        _manipulatedByKeyboard |= wasModified;
        return wasModified;
    }

    private bool MoveByKeyboard()
    {
        var acc = CameraInteractionParameters.CameraAcceleration * UserSettings.Config.CameraSpeed * _deltaTime * 60;
        var wasModified = false;

        if (UserActions.CameraLeft.Triggered())
        {   
            _moveVelocity += _viewAxis.Left * acc;
            wasModified = true;
        }

        if (UserActions.CameraRight.Triggered())
        {
            _moveVelocity -= _viewAxis.Left * acc;
            wasModified = true;
        }

        if (UserActions.CameraForward.Triggered())
        {
            _moveVelocity += Vector3.Normalize(_viewAxis.ViewDistance) * acc;
            wasModified = true;
        }

        if (UserActions.CameraBackward.Triggered())
        {
            _moveVelocity -= Vector3.Normalize(_viewAxis.ViewDistance) * acc;
            wasModified = true;
        }

        if (UserActions.CameraUp.Triggered())
        {
            _moveVelocity += _viewAxis.Up * acc;
            wasModified = true;
        }

        if (UserActions.CameraDown.Triggered())
        {
            _moveVelocity -= _viewAxis.Up * acc;
            wasModified = true;
        }

        return wasModified;
    }

    private enum ViewDrags
    {
        None,
        Orbit,
        Zoom,
        LookAround,

        /** Orbits, while the keys for moving the camera work and the wheel sets their speed. */
        OrbitAndFly,
    }

    private struct ViewAxis
    {
        public Vector3 Up;
        public Vector3 Left;
        public Vector3 ViewDistance;

        public void ComputeForCamera(ICamera camera)
        {
            ViewDistance = camera.CameraTarget - camera.CameraPosition;

            // Roll is in degrees and turns the camera's up against the view direction, as in CameraDefinition
            var worldUp = Vector3.UnitY;
            var viewDirection = Vector3.Normalize(ViewDistance);
            var rolledUp = Vector3.Normalize(Vector3.Transform(worldUp, Matrix4x4.CreateFromAxisAngle(viewDirection, -camera.CameraRoll * MathUtils.ToRad)));

            Left = Vector3.Normalize(Vector3.Cross(rolledUp, ViewDistance));
            Up = Vector3.Normalize(Vector3.Cross(ViewDistance, Left));
        }
    }

    public static void ResetCamera(ICamera cam)
    {
        cam.CameraPosition = new Vector3(0, 0, GraphicsMath.DefaultCameraDistance);
        cam.CameraTarget = Vector3.Zero;
        cam.CameraRoll = 0;
    }

    private ViewAxis _viewAxis;
    private readonly CameraSetup _smoothedSetup = new();
    private readonly CameraSetup _intendedSetup = new();

    /** A quarter gentler than a left drag, which felt too twitchy under two fingers. */
    private const float TrackpadOrbitRadiansPerPixel = 0.006f;

    /** Exponential, so the same distance zooms by the same ratio however far away the target is. */
    private const float ZoomPerPixel = 0.005f;

    private static float FrameDurationFactor => ImGui.GetIO().DeltaTime;
    private bool _manipulatedByMouseWheel;
    private bool _manipulatedByKeyboard;
    private int _lastFrameMovedByKeyboard = -10;

    private Vector3 _moveVelocity;
    private Vector2 _orbitVelocity;
    private ICamera? _lastCameraNode;
    private double _lastTimeInBars;

    /** Indexed by <see cref="ImGuiMouseButton"/>: left, right, middle. */
    private readonly bool[] _dragStartedInView = new bool[3];

    private ViewDrags _viewDrag;
    private ImGuiMouseButton _viewDragButton;
    private bool _isPanning;
    private bool _isOrthographic;
    private float _deltaTime;
    private static int _frameMouseWasClaimedByPanel = -1;
}