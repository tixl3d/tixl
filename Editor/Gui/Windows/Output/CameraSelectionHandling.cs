#nullable enable
using ImGuiNET;
using T3.Core.Animation;
using T3.Core.DataTypes;
using T3.Core.Operator;
using T3.Core.Operator.Interfaces;
using T3.Core.Operator.Slots;
using T3.Editor.Gui.Interaction;
using T3.Editor.Gui.Interaction.Camera;
using T3.Editor.Gui.Interaction.Keyboard;
using T3.Editor.Gui.Interaction.TransformGizmos;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.UiModel.Commands;
using T3.Editor.UiModel.Commands.Graph;
using T3.Editor.UiModel.ProjectHandling;
using T3.Editor.UiModel.Selection;

namespace T3.Editor.Gui.Windows.Output;

/// <summary>
/// Handles switching and pinning of interactive <see cref="ICamera"/>s for views.
/// It uses four different modes and draws the dropdown to switch between them
/// </summary>
internal sealed class CameraSelectionHandling
{
    public ICamera? CameraForRendering { get; private set; }
    public bool BypassCamera { get; private set; }

    public bool PreventCameraInteraction { get; private set; }

    public bool PreventImageCanvasInteraction { get; private set; }

    private enum ControlModes
    {
        /// <summary>
        /// If selected op is Camera, manipulate this.
        /// else
        ///   if playback is running
        ///      move ViewerCamera to first camera in graph  
        ///   else
        ///      manipulate ViewerCamera
        /// </summary>
        SceneViewerFollowing,

        /// <summary>
        /// Always use 3rd person view of ViewerCamera, regardless of selected Operator.
        /// </summary>
        UseViewer,

        /// <summary>
        /// If rendered, op is Command-Type and manipulate first found camera in graph
        /// or if rendered Op is ImageType and selected Op is Camera manipulate camera 
        /// </summary>
        AutoUseFirstCam,

        /// <summary>
        /// Uses the camera picked from dropdown for manipulation.
        /// If camera wasn't recently updated, fall back to last other mode. 
        /// </summary>
        PickedACamera,
    }

    public CameraSelectionHandling()
    {
        _getPlayback = () => Playback.Current;
        _cameraInteraction.IsResetHandledByOwner = true;
    }

    public CameraSelectionHandling(NodeSelection nodeSelection, Func<Playback> getPlayback)
    {
        _nodeSelection = nodeSelection;
        _getPlayback = getPlayback;
    }

    private readonly NodeSelection? _nodeSelection;

    // preparation for each window to have its own playback
    private readonly Func<Playback> _getPlayback;

    private NodeSelection? NodeSelection => _nodeSelection ?? ProjectView.Focused?.NodeSelection;

    public void Update(Instance? drawnInstance, Type? drawnType, bool preventInteractions = false)
    {
        var currentPlayback = _getPlayback();
        var timeInBars = currentPlayback.TimeInBars;
        _hasAnimationTimeChanged = Math.Abs(_lastUpdateTime - timeInBars) > 0.001f;
        _lastUpdateTime = timeInBars;
        PreventImageCanvasInteraction = false;

        _drawnInstance = drawnInstance;
        if (drawnInstance == null)
        {
            PreventCameraInteraction = true;
            CameraForRendering = _outputWindowViewCamera;
            _recentlyUsedCameras.Clear();
            return;
        }

        // Update recently used cameras (this is expensive!)
        UpdateRecentCameras(drawnInstance);
        TryRestorePickedCamera();

        ICamera? cameraForManipulation = null;
        CameraForRendering = null;

        PreventCameraInteraction = preventInteractions;

        if (_controlMode == ControlModes.PickedACamera)
        {
            var isPickStillValid = false;
            foreach (var recentCam in _recentlyUsedCameras)
            {
                if (recentCam is not Instance camInstance)
                    continue;

                if (camInstance.SymbolChildId == _pickedCameraId)
                {
                    cameraForManipulation = recentCam;
                    CameraForRendering = _outputWindowViewCamera;
                    isPickStillValid = true;
                    break;
                }
            }

            if (!isPickStillValid)
            {
                _controlMode = _lastControlMode;
                _pickedCameraId = Guid.Empty;
            }
        }

        _drawnTypeIsCommand = drawnType == typeof(Command);
        
        
        switch (_controlMode)
        {
            case ControlModes.SceneViewerFollowing:
            {
                if (!_drawnTypeIsCommand)
                {
                    PreventCameraInteraction = true;
                }

                cameraForManipulation = _outputWindowViewCamera;

                if (_firstCamInGraph != null)
                {
                    PreventImageCanvasInteraction = true;
                    var isCamOpSelected = IsCamOpSelected();
                    if (isCamOpSelected)
                    {
                        cameraForManipulation = _firstCamInGraph;
                    }

                    if (_hasAnimationTimeChanged)
                    {
                        _outputWindowViewCamera.CameraPosition = _firstCamInGraph.CameraPosition;
                        _outputWindowViewCamera.CameraTarget = _firstCamInGraph.CameraTarget;
                        _outputWindowViewCamera.CameraRoll = _firstCamInGraph.CameraRoll;
                        _outputWindowViewCamera.FieldOfView = _firstCamInGraph.CameraDefinition.FieldOfView;
                    }
                }

                BypassCamera = true;
                break;
            }

            case ControlModes.UseViewer:
                cameraForManipulation = _outputWindowViewCamera;
                BypassCamera = true;
                break;

            case ControlModes.AutoUseFirstCam:
            {
                if (_firstCamInGraph != null)
                {
                    var isCamOpSelected = IsCamOpSelected();
                    if (!isCamOpSelected)
                    {

                        if (_drawnTypeIsCommand)
                        {
                            cameraForManipulation = _outputWindowViewCamera;
                        }
                        else
                        {
                            cameraForManipulation = null;
                        }
                    }
                    else
                    {
                        PreventImageCanvasInteraction = true;
                        cameraForManipulation = _firstCamInGraph;
                    }

                    CameraForRendering = _outputWindowViewCamera;
                    //CameraInteraction.ResetCamera(_outputWindowViewCamera);
                }
                else
                {
                    cameraForManipulation = _outputWindowViewCamera;
                }

                BypassCamera = false;
                break;
            }
            case ControlModes.PickedACamera:
                PreventImageCanvasInteraction = true;
                break;
        }

        if (_controlMode != ControlModes.PickedACamera)
        {
            //CameraForRendering = cameraForManipulation;
        }
        else
        {
            //PreventImageCanvasInteraction = true;
        }

        CameraForRendering ??= _outputWindowViewCamera;
        _isSteeringViewer = cameraForManipulation == _outputWindowViewCamera;
        _steeredSceneCamera = _isSteeringViewer ? null : cameraForManipulation;

        if (TransformGizmoHandling.IsDragging)
            PreventCameraInteraction = true;

        // A 2D output stays pannable unless a camera actually takes the mouse instead.
        if (cameraForManipulation == null || PreventCameraInteraction)
            PreventImageCanvasInteraction = false;

        if (cameraForManipulation != null)
        {
            _cameraInteraction.Update(cameraForManipulation, !PreventCameraInteraction);
        }

        bool IsCamOpSelected()
        {
            var firstSelectedInstance = NodeSelection?.GetSelectedInstanceWithoutComposition();
            return firstSelectedInstance is ICamera camera && camera == _firstCamInGraph;
        }
    }

    /// <summary>
    /// Searches for all recently updated (evaluated) camera ops in the current operator 
    /// </summary>
    private void UpdateRecentCameras(Instance drawnInstance)
    {
        _recentlyUsedCameras.Clear();
        _shownSceneCamera = null;

        var parentInstance = drawnInstance.Parent;
        if (parentInstance != null)
        {
            var children = parentInstance.Children.Values;
            foreach (var child in children)
            {
                if (child is not ICamera cam2)
                    continue;

                if (child.Outputs[0].DirtyFlag.FramesSinceLastUpdate > 1)
                    continue;

                _recentlyUsedCameras.Add(cam2);
                if (!child.SymbolChild.IsBypassed && (_shownSceneCamera == null || child == drawnInstance))
                    _shownSceneCamera = cam2;
            }
        }

        var selectedInstance = NodeSelection?.GetSelectedInstanceWithoutComposition();
        if (selectedInstance is ICamera selectedCamera
            && !_recentlyUsedCameras.Contains(selectedCamera))
        {
            _recentlyUsedCameras.Add(selectedCamera);
        }

        _firstCamInGraph = _recentlyUsedCameras.Count > 0 ? _recentlyUsedCameras[0] : null;
    }

    /// <returns>True if the user changed the selection, so that callers can persist it.</returns>
    public bool DrawCameraControlSelection()
    {
        if (_drawnInstance == null)
            return false;

        var wasChanged = false;

        ImGui.SetNextItemWidth(145*T3Ui.UiScaleFactor);

        var label = String.Empty;

        switch (_controlMode)
        {
            case ControlModes.AutoUseFirstCam:
                label = "Auto";
                break;

            case ControlModes.SceneViewerFollowing:
                label = "Follow";
                break;

            case ControlModes.UseViewer:
                label = "Viewer";
                break;

            case ControlModes.PickedACamera:
                label = "Locked to Op";
                break;
        }

        var isAuto = _controlMode == ControlModes.AutoUseFirstCam;

        var width = ImGui.GetFrameHeight() * 5;

        ImGui.PushStyleVar(ImGuiStyleVar.ButtonTextAlign, new Vector2(0, 0.5f));
        var labelColor = isAuto ? UiColors.TextMuted : UiColors.ForegroundFull;
        ImGui.PushStyleColor(ImGuiCol.Text, labelColor.Rgba);
        
        var isClicked = ImGui.Button($"     {label}##CameraMode", new Vector2(width, ImGui.GetFrameHeight()));
        ImGui.PopStyleColor();
        ImGui.PopStyleVar();
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        if (isClicked)
        {
            ImGui.OpenPopup("cameraPopup");
            ImGui.SetNextWindowPos(new Vector2(min.X, max.Y));
        }

        var verticalOffset = (ImGui.GetFrameHeight() -  Icons.FontSize) /2 + 1;
        Icons.DrawIconAtScreenPosition(Icon.Camera, min + new Vector2(5 * T3Ui.UiScaleFactor, verticalOffset), ImGui.GetWindowDrawList(), labelColor);

        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(6, 6));
        var isOpen = ImGui.BeginPopup("cameraPopup", ImGuiWindowFlags.None);
        ImGui.PopStyleVar();
        if (isOpen)
        {
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(6, 6) * T3Ui.UiScaleFactor);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(6, 6)); // For the submenus
            wasChanged |= DrawCameraMenuItems();
            ImGui.PopStyleVar(2);
            ImGui.EndPopup();
        }
        else
        {
            CustomComponents.TooltipForLastItem("Camera and view",
                                                "Which camera is shown and moved, the view cube, and how the mouse controls the camera.");
        }

        ImGui.SameLine();
        return wasChanged;
    }

    /// <summary>The camera menu, shared by the toolbar and the context menu of the view.</summary>
    /// <returns>True if something changed that is saved with the project.</returns>
    internal bool DrawCameraMenuItems()
    {
        var wasChanged = false;
        CustomComponents.MenuGroupHeader("Camera Mode");
        if(CustomComponents.DrawMenuItem(42+0, "Auto",
                                         isChecked:_controlMode == ControlModes.AutoUseFirstCam,
                                         isEnabled:true, reserveIconColumn: false))
        {
            SelectMode(ControlModes.AutoUseFirstCam);
            wasChanged = true;
        }

        CustomComponents.TooltipBesideLastItem("Shows the first scene camera. For manipulation select the camera operator in graph or in the list below.");
        if (ImGui.IsItemHovered() && _firstCamInGraph is Instance camInstance && NodeSelection != null)
            FrameStats.AddHoveredId(camInstance.SymbolChildId);

        if(CustomComponents.DrawMenuItem(42+1, "Viewer",
                                         isChecked:_controlMode == ControlModes.UseViewer,
                                         isEnabled:_drawnTypeIsCommand, reserveIconColumn: false))
        {
            SelectMode(ControlModes.UseViewer);
            wasChanged = true;
        }

        CustomComponents.TooltipBesideLastItem("Ignores scene cameras. This can be useful in combination with [ShowCamGizmos].");

        if(CustomComponents.DrawMenuItem(42+2, "Viewer Following",
                                         isChecked:_controlMode == ControlModes.SceneViewerFollowing,
                                         isEnabled:_drawnTypeIsCommand, reserveIconColumn: false))

        {
            SelectMode(ControlModes.SceneViewerFollowing);
            wasChanged = true;
        }

        if (ImGui.IsItemHovered() && _firstCamInGraph is Instance camInstance2 && NodeSelection != null)
            FrameStats.AddHoveredId(camInstance2.SymbolChildId);

        CustomComponents.TooltipBesideLastItem("During playback the scene viewer is following the scene camera. Otherwise it can be independently manipulated without affecting the scene camera.");

        if (_recentlyUsedCameras.Count > 0)
        {
            ImGui.Separator();
            CustomComponents.MenuGroupHeader("Active Cameras");
        }

        if (_drawnInstance?.Parent != null)
        {
            for (var index = 0; index < _recentlyUsedCameras.Count; index++)
            {
                var cam = _recentlyUsedCameras[index];
                if (cam is not Instance cameraInstance ||
                    !_drawnInstance.Parent.Symbol.Children.TryGetValue(cameraInstance.SymbolChildId, out var symbolChild))
                    continue;

                ImGui.PushID(cameraInstance.SymbolChildId.GetHashCode());
                {
                    if (symbolChild != null
                          && CustomComponents.DrawMenuItem(9999+index, symbolChild.ReadableName, isChecked:cameraInstance.SymbolChildId == _pickedCameraId, reserveIconColumn: false)
                        )
                    {
                        if (_controlMode != ControlModes.PickedACamera)
                            _lastControlMode = _controlMode;

                        _controlMode = ControlModes.PickedACamera;
                        _pickedCameraId = cameraInstance.SymbolChildId;
                        _cameraIdToRestore = Guid.Empty;
                        wasChanged = true;
                        GraphCanvasUtils.SelectAndCenterChildIdInView(symbolChild.Id);
                    }

                    if (ImGui.IsItemHovered() && NodeSelection != null)
                    {
                        FrameStats.AddHoveredId(cameraInstance.SymbolChildId);
                    }
                }
                ImGui.PopID();
            }
        }

        ImGui.Separator();
        if (CustomComponents.DrawSubMenu(42 + 3, "View"))
        {
            wasChanged |= DrawViewMenu();
            ImGui.EndMenu();
        }

        return wasChanged;
    }

    private bool DrawViewMenu()
    {
        var wasChanged = false;
        GetShownSceneCamera(out var isOrthographic);
        if (CustomComponents.DrawMenuItem(42 + 4, "Orthographic Mode", UserActions.CameraToggleOrthographic.ListShortcuts(),
                                          isChecked: isOrthographic, isEnabled: _drawnTypeIsCommand, reserveIconColumn: false))
            wasChanged |= ExecuteViewCommand(new ViewCube.Command { Action = ViewCube.Actions.ToggleOrthographic });

        DrawDisplayOptions?.Invoke();
        if (CustomComponents.DrawMenuItem(42 + 5, "View Cube", isChecked: UserSettings.Config.ShowViewCube, reserveIconColumn: false))
        {
            UserSettings.Config.ShowViewCube = !UserSettings.Config.ShowViewCube;
            UserSettings.Save();
        }

        CustomComponents.TooltipBesideLastItem("Hidden while both gizmos and grid are off.");

        ImGui.Separator();
        CustomComponents.MenuGroupHeader("Bookmarks");
        for (var slot = 1; slot <= ViewBookmark.SlotCount; slot++)
        {
            var index = slot % ViewBookmark.SlotCount;
            var label = ViewBookmark.Get(index)?.Label;
            if (label == null && !ViewBookmark.TryGetDefault(index, out _, out label))
                continue;

            if (CustomComponents.DrawMenuItem(70 + index, label, ViewBookmark.GetDigit(index), isEnabled: _drawnTypeIsCommand, reserveIconColumn: false))
                wasChanged |= ApplyBookmark(index);

            CustomComponents.TooltipBesideLastItem("Shift and a digit stores the current view. Pressing it again for the same view removes it.");
        }

        ImGui.Separator();
        if (CustomComponents.DrawMenuItem(42 + 10, "Look at Selection", UserActions.CameraLookAtSelection.ListShortcuts(),
                                          isEnabled: _drawnTypeIsCommand && SelectedElements != null, reserveIconColumn: false))
            wasChanged |= LookAtSelection();

        CustomComponents.TooltipBesideLastItem("Looks straight at the selected elements of a geometry and moves the grid there. Bookmarks and Reset View move the grid back.");

        ImGui.Separator();
        if (!CustomComponents.DrawSubMenu(42 + 9, "Camera Control"))
            return wasChanged;

        foreach (var scheme in _mouseSchemes)
        {
            if (CustomComponents.DrawMenuItem(142 + (int)scheme, CameraMouseSchemeTexts.GetLabel(scheme),
                                              isChecked: UserSettings.Config.CameraMouseScheme == scheme, reserveIconColumn: false))
            {
                UserSettings.Config.CameraMouseScheme = scheme;
                UserSettings.Save();
            }

            CustomComponents.TooltipBesideLastItem(CameraMouseSchemeTexts.GetDescription(scheme));
        }

        ImGui.EndMenu();
        return wasChanged;
    }

    /// <summary>Selected in the table of the shown geometry, or null.</summary>
    internal Geometry? SelectedElements;

    /// <summary>Draws more items at the top of the View menu.</summary>
    internal Action? DrawDisplayOptions;

    internal bool HasSelectionToCenter => TryGetSelectionArea(out _, out _);

    /// <summary>
    /// Where to draw the grid: at the selection the view was aligned to, or behind everything while looking along an
    /// axis without perspective, where the floor would be seen from its edge. Null for the floor.
    /// </summary>
    internal Matrix4x4? GetGridToWorld()
    {
        if (_selectionGridToWorld != null)
            return _selectionGridToWorld;

        if (GetShownSceneCamera(out var isOrthographic) != null || !isOrthographic)
            return null;

        var position = _outputWindowViewCamera.CameraPosition;
        var fromTarget = position - _outputWindowViewCamera.CameraTarget;
        if (!ViewBookmark.TryGetSide(fromTarget, out var side, out _))
            return null;

        // Moving it along the view direction doesn't move it in the image, so its axes stay at the origin
        var viewDirection = -Vector3.Normalize(fromTarget);
        var originDepth = Vector3.Dot(-position, viewDirection);
        return SelectionPlane.GetGridToWorld(viewDirection * (BackgroundGridDepth - originDepth), side);
    }

    /// <summary>Whether keys like WASD moved the camera in this or the last frame.</summary>
    internal bool IsMovedByKeyboard => _cameraInteraction.IsMovedByKeyboard;

    /// <summary>
    /// Handles the shortcuts for views along an axis and draws the view cube. Call before <see cref="Update"/>, so
    /// that a click on the cube doesn't steer the camera as well.
    /// </summary>
    /// <returns>True if the camera mode or projection changed, so that callers can persist it.</returns>
    internal bool DrawViewCube(bool isCubeVisible, bool isInteractive, Vector2 topRight)
    {
        if (_drawnInstance == null)
            return false;

        var sceneCamera = GetShownSceneCamera(out var isOrthographic);
        ViewCube.Command command = default;
        if (isCubeVisible)
        {
            var worldToCamera = sceneCamera?.WorldToCamera ?? default;
            if (worldToCamera.GetDeterminant() == 0)
                worldToCamera = EvaluationContext.ComputeWorldToCamera(sceneCamera ?? _outputWindowViewCamera);

            var cubeCommand = _viewCube.Draw(worldToCamera, isOrthographic, isInteractive, topRight);
            if (cubeCommand.Action != ViewCube.Actions.None)
                command = cubeCommand;
        }

        var wasChanged = ExecuteViewCommand(command);
        if (isInteractive)
            wasChanged |= HandleViewKeys();

        return wasChanged;
    }

    /// <summary>Looks straight at the plane of the selected elements and moves the grid there.</summary>
    /// <returns>True if the camera mode or roll changed, so that callers can persist it.</returns>
    private bool LookAtSelection()
    {
        var sceneCamera = GetShownSceneCamera(out var isOrthographic);
        ICamera shownCamera = sceneCamera ?? _outputWindowViewCamera;
        if (SelectedElements == null
            || !SelectionPlane.TryCompute(SelectedElements, shownCamera.CameraPosition, out var center, out var normal))
        {
            Log.Info("To look at a selection, select faces, or edges or points that aren't on one line, in the table of a geometry.");
            return false;
        }

        var wasChanged = SwitchToViewer(sceneCamera, isOrthographic);
        if (_outputWindowViewCamera.CameraRoll != 0)
        {
            _outputWindowViewCamera.CameraRoll = 0;
            wasChanged = true;
        }

        _cameraInteraction.LookAt(center, normal);

        // Exactly on the surface, the grid would flicker against it
        var viewDistance = Vector3.Distance(_outputWindowViewCamera.CameraPosition, _outputWindowViewCamera.CameraTarget);
        _selectionGridToWorld = SelectionPlane.GetGridToWorld(center + normal * (viewDistance * GridLift), normal);
        return wasChanged;
    }

    /** Null while the view of this window itself is shown. */
    private ICamera? GetShownSceneCamera(out bool isOrthographic)
    {
        var sceneCamera = BypassCamera ? null : _shownSceneCamera;
        isOrthographic = sceneCamera == null
                             ? _outputWindowViewCamera.IsOrthographic
                             : sceneCamera.CameraToClipSpace is { M34: 0, M44: not 0 };
        return sceneCamera;
    }

    private bool ExecuteViewCommand(ViewCube.Command command)
    {
        if (command.Action == ViewCube.Actions.None)
            return false;

        var sceneCamera = GetShownSceneCamera(out var isOrthographic);
        var wasChanged = SwitchToViewer(sceneCamera, isOrthographic);
        switch (command.Action)
        {
            case ViewCube.Actions.LookFrom:
                if (_outputWindowViewCamera.CameraRoll != 0)
                {
                    _outputWindowViewCamera.CameraRoll = 0;
                    wasChanged = true;
                }

                _cameraInteraction.LookFrom(command.Side);
                _selectionGridToWorld = null;
                break;

            case ViewCube.Actions.Orbit:
                _cameraInteraction.OrbitByPixels(command.DragDelta);
                break;

            case ViewCube.Actions.ToggleOrthographic:
                _outputWindowViewCamera.IsOrthographic = !isOrthographic;
                wasChanged = true;
                break;
        }

        return wasChanged;
    }

    /// <summary>
    /// Continues with the camera of this window, from where the scene camera is, so that the scene camera is neither
    /// moved nor gets keyframes.
    /// </summary>
    private bool SwitchToViewer(ICamera? sceneCamera, bool isOrthographic)
    {
        if (sceneCamera == null && _isSteeringViewer)
            return false;

        if (sceneCamera != null)
        {
            _outputWindowViewCamera.CameraPosition = sceneCamera.CameraPosition;
            _outputWindowViewCamera.CameraTarget = sceneCamera.CameraTarget;
            _outputWindowViewCamera.CameraRoll = sceneCamera.CameraRoll;
            _outputWindowViewCamera.IsOrthographic = isOrthographic;
            _outputWindowViewCamera.FieldOfView = sceneCamera.CameraDefinition.FieldOfView;
        }

        SelectMode(ControlModes.UseViewer);
        BypassCamera = true;
        _isSteeringViewer = true;
        _cameraInteraction.SetView(_outputWindowViewCamera);
        return true;
    }

    private bool HandleViewKeys()
    {
        if (UserActions.CameraToggleOrthographic.Triggered())
            return ExecuteViewCommand(new ViewCube.Command { Action = ViewCube.Actions.ToggleOrthographic });

        if (UserActions.CameraLookAtSelection.Triggered())
            return LookAtSelection();

        for (var index = 0; index < ViewBookmark.SlotCount; index++)
        {
            if ((UserActions.SetViewBookmark0 + index).Triggered())
            {
                ToggleBookmark(index);
                return false;
            }

            if ((UserActions.ApplyViewBookmark0 + index).Triggered())
                return ApplyBookmark(index);
        }

        return false;
    }

    /** Stores the shown view on a digit, or clears the digit if it already holds this view. */
    private void ToggleBookmark(int index)
    {
        var sceneCamera = _steeredSceneCamera ?? GetShownSceneCamera(out _);
        var isOrthographic = sceneCamera == null
                                 ? _outputWindowViewCamera.IsOrthographic
                                 : sceneCamera.CameraToClipSpace is { M34: 0, M44: not 0 };
        var bookmark = ViewBookmark.From(sceneCamera ?? _outputWindowViewCamera, isOrthographic);
        var digit = ViewBookmark.GetDigit(index);
        if (ViewBookmark.Get(index)?.IsSameView(bookmark) == true)
        {
            ViewBookmark.Set(index, null);
            ActionToast.Show(ViewBookmark.TryGetDefault(index, out _, out var defaultLabel)
                                 ? "{Reset view " + digit + " to " + defaultLabel + "}"
                                 : "{Removed view " + digit + "}");
            return;
        }

        ViewBookmark.Set(index, bookmark);
        ActionToast.Show("{Stored view on " + digit + "}   [" + digit + "] returns to it");
    }

    /// <summary>
    /// Moves the selected camera operator and the view of this window. An operator keeps its own lens, so only position,
    /// target and roll are applied to it. If this window looks through that operator, moving it is enough.
    /// </summary>
    /// <returns>True if something changed that is saved with the project.</returns>
    private bool ApplyBookmark(int index)
    {
        var bookmark = ViewBookmark.Get(index);
        if (bookmark == null)
        {
            if (ViewBookmark.TryGetDefault(index, out var side, out _))
            {
                var shownCamera = _steeredSceneCamera ?? _outputWindowViewCamera;
                var setup = new CameraSetup { Position = shownCamera.CameraPosition, Target = shownCamera.CameraTarget };
                setup.LookFrom(side);
                ApplyToSelectedCamera(setup.Position, setup.Target, roll: 0);

                if (_steeredSceneCamera == null)
                    return ExecuteViewCommand(ViewCube.Command.LookFrom(side));

                _selectionGridToWorld = null;
                return false;
            }

            var digit = ViewBookmark.GetDigit(index);
            ActionToast.Show("{No view stored on " + digit + "}   [⇧" + digit + "] stores the current one");
            return false;
        }

        _selectionGridToWorld = null;
        ApplyToSelectedCamera(bookmark.Position, bookmark.Target, bookmark.Roll);
        if (_steeredSceneCamera != null)
            return false;

        SwitchToViewer(GetShownSceneCamera(out var isOrthographic), isOrthographic);
        _outputWindowViewCamera.CameraRoll = bookmark.Roll;
        _outputWindowViewCamera.IsOrthographic = bookmark.IsOrthographic;
        if (bookmark.FieldOfView > 0)
            _outputWindowViewCamera.FieldOfView = bookmark.FieldOfView;

        _cameraInteraction.MoveTo(bookmark.Position, bookmark.Target);
        return true;
    }

    /** Can be undone. Cameras without these parameters, like those that blend or orbit others, stay as they are. */
    private void ApplyToSelectedCamera(Vector3 position, Vector3 target, float roll)
    {
        if (NodeSelection?.GetSelectedInstanceWithoutComposition() is not { Parent: { } composition } instance || instance is not ICamera)
            return;

        IInputSlot? positionInput = null;
        IInputSlot? targetInput = null;
        IInputSlot? rollInput = null;
        foreach (var input in instance.Inputs)
        {
            switch (input.Input.Name)
            {
                case "Position" when input is InputSlot<Vector3>:
                    positionInput = input;
                    break;
                case "Target" when input is InputSlot<Vector3>:
                    targetInput = input;
                    break;
                case "Roll" when input is InputSlot<float>:
                    rollInput = input;
                    break;
            }
        }

        if (positionInput == null || targetInput == null)
            return;

        var macro = new MacroCommand("Apply view to camera");
        AddChange(positionInput, new InputValue<Vector3>(position));
        AddChange(targetInput, new InputValue<Vector3>(target));
        if (rollInput != null)
            AddChange(rollInput, new InputValue<float>(roll));

        UndoRedoStack.Add(macro);
        return;

        void AddChange(IInputSlot input, InputValue value)
        {
            macro.AddAndExecCommand(new ChangeInputValueCommand(composition.Symbol, instance.SymbolChildId, input.Input, value, instance));
        }
    }

    /// <summary>Centers what is selected. If it already is, or nothing is selected, resets the view.</summary>
    internal void CenterSelectionOrResetView()
    {
        if (!TryGetSelectionArea(out var center, out var radius))
        {
            ResetView();
            return;
        }

        if (_steeredSceneCamera == null)
            SwitchToViewer(GetShownSceneCamera(out var isOrthographic), isOrthographic);

        var fieldOfView = _steeredSceneCamera?.CameraDefinition.FieldOfView ?? _outputWindowViewCamera.FieldOfView;
        var distance = radius > 0 && fieldOfView > 0 ? CenterMargin * radius / MathF.Sin(fieldOfView * 0.5f) : 0;
        if (_cameraInteraction.IsCenteredOn(center, distance))
        {
            ResetView();
            return;
        }

        _cameraInteraction.CenterOn(center, distance);
    }

    /** Selected elements of a geometry, or else the selected operator, whose size isn't known. */
    private bool TryGetSelectionArea(out Vector3 center, out float radius)
    {
        radius = 0;
        if (SelectedElements is not { PointCount: > 0 })
            return TransformGizmoHandling.TryGetShownSelectionCenter(out center);

        var min = SelectedElements.Positions[0];
        var max = min;
        foreach (var position in SelectedElements.Positions)
        {
            min = Vector3.Min(min, position);
            max = Vector3.Max(max, position);
        }

        center = (min + max) * 0.5f;
        radius = Vector3.Distance(min, max) * 0.5f;
        return true;
    }

    public void ResetView()
    {
        _cameraInteraction.ResetView();
        _selectionGridToWorld = null;
    }

    internal void SaveStateTo(OutputWindowState state)
    {
        var isRestorePending = _cameraIdToRestore != Guid.Empty;
        state.CameraControlMode = isRestorePending
                                      ? OutputWindowState.CameraControlModes.PickedACamera
                                      : (OutputWindowState.CameraControlModes)(int)_controlMode;
        state.PickedCameraId = isRestorePending ? _cameraIdToRestore : _pickedCameraId;
        var position = _outputWindowViewCamera.CameraPosition;
        var target = _outputWindowViewCamera.CameraTarget;
        OutputWindowState.CopyInto(ref state.CameraPosition, position.X, position.Y, position.Z);
        OutputWindowState.CopyInto(ref state.CameraTarget, target.X, target.Y, target.Z);
        state.CameraRoll = _outputWindowViewCamera.CameraRoll;
        state.CameraIsOrthographic = _outputWindowViewCamera.IsOrthographic;
    }

    internal void LoadStateFrom(OutputWindowState state)
    {
        _pickedCameraId = Guid.Empty;
        _cameraIdToRestore = Guid.Empty;
        _lastControlMode = ControlModes.AutoUseFirstCam;
        _controlMode = (ControlModes)(int)state.CameraControlMode;

        if (_controlMode == ControlModes.PickedACamera)
        {
            _controlMode = ControlModes.AutoUseFirstCam;
            _cameraIdToRestore = state.PickedCameraId;
        }

        if (state.CameraPosition.Length == 3)
        {
            _outputWindowViewCamera.CameraPosition = new Vector3(state.CameraPosition[0], state.CameraPosition[1], state.CameraPosition[2]);
        }
        if (state.CameraTarget.Length == 3)
        {
            _outputWindowViewCamera.CameraTarget = new Vector3(state.CameraTarget[0], state.CameraTarget[1], state.CameraTarget[2]);
        }
        _outputWindowViewCamera.CameraRoll = state.CameraRoll;
        _outputWindowViewCamera.IsOrthographic = state.CameraIsOrthographic;
        _cameraInteraction.SetView(_outputWindowViewCamera);
    }

    private void SelectMode(ControlModes mode)
    {
        _controlMode = mode;
        _pickedCameraId = Guid.Empty;
        _cameraIdToRestore = Guid.Empty;
    }

    private void TryRestorePickedCamera()
    {
        if (_cameraIdToRestore == Guid.Empty)
            return;

        foreach (var recentCam in _recentlyUsedCameras)
        {
            if (recentCam is not Instance camInstance || camInstance.SymbolChildId != _cameraIdToRestore)
                continue;

            _lastControlMode = _controlMode;
            _controlMode = ControlModes.PickedACamera;
            _pickedCameraId = _cameraIdToRestore;
            _cameraIdToRestore = Guid.Empty;
            return;
        }
    }

    private bool _drawnTypeIsCommand;
    private ControlModes _controlMode = ControlModes.AutoUseFirstCam;

    /** Relative to the view distance, so that it is invisible but enough for the depth buffer. */
    private const float GridLift = 0.002f;

    /** From the camera, just inside of what an orthographic view shows. */
    private const float BackgroundGridDepth = 950;

    /** Leaves some space around centered elements. */
    private const float CenterMargin = 1.3f;

    private readonly ViewCamera _outputWindowViewCamera = new();
    private readonly CameraInteraction _cameraInteraction = new();
    private readonly ViewCube _viewCube = new();
    private static readonly UserSettings.CameraMouseSchemes[] _mouseSchemes = Enum.GetValues<UserSettings.CameraMouseSchemes>();

    private double _lastUpdateTime;
    private bool _hasAnimationTimeChanged;

    private Guid _pickedCameraId = Guid.Empty;

    /** A loaded pick waits here because cameras only count as active once they have been evaluated. */
    private Guid _cameraIdToRestore = Guid.Empty;

    private Instance? _drawnInstance;
    private readonly List<ICamera> _recentlyUsedCameras = [];

    private ControlModes _lastControlMode;

    private ICamera? _firstCamInGraph;

    /** The camera operator the image is rendered with unless it is bypassed; unlike the first camera never one that is only selected. */
    private ICamera? _shownSceneCamera;

    private bool _isSteeringViewer = true;

    /** The camera operator moved by the mouse, or null if that is the camera of this window. */
    private ICamera? _steeredSceneCamera;

    private Matrix4x4? _selectionGridToWorld;
}