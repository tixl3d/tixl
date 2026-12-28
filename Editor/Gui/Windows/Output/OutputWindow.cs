#nullable enable

using System.Diagnostics.CodeAnalysis;
using ImGuiNET;
using T3.Editor.Gui.Windows.OutputSetup;
using T3.Core.DataTypes;
using T3.Core.DataTypes.Vector;
using T3.Core.Operator;
using T3.Core.Video;
using T3.Editor.Gui.Interaction;
using T3.Editor.Gui.Interaction.Camera;
using T3.Editor.Gui.Interaction.Keyboard;
using T3.Editor.Gui.OutputUi;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.Gui.Windows.Layouts;
using T3.Editor.Gui.Windows.RenderExport;
using T3.Editor.UiModel;
using T3.Editor.UiModel.ProjectHandling;
using SkillTraining = T3.Editor.Skills.Training.SkillTraining;
using Texture2D = T3.Core.DataTypes.Texture2D;
using Vector2 = System.Numerics.Vector2;

namespace T3.Editor.Gui.Windows.Output;

[HelpUiID("OutputWindow")]
internal sealed partial class OutputWindow : Window
{
    #region Window implementation
    public OutputWindow()
    {
        Config.Title = GetUnusedInstanceTitle(LayoutHandling.OutputPrefix, OutputWindowInstances);
        Config.Visible = true;

        AllowMultipleInstances = true;
        Config.Visible = true;
        WindowFlags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

        _camSelectionHandling = new CameraSelectionHandling { DrawDisplayOptions = DrawDisplayMenuItems };
        _drawOutputMenuExtras = DrawOutputMenuExtras;
        OutputWindowInstances.Add(this);
    }

    /// <summary>Debug-protocol hook: selects a setup entity by name and/or enters an edit mode, as clicks would.</summary>
    internal bool TryDriveOutputSetup(string? entityName, string? mode, out string error)
    {
        return _setupMode.TryDrive(entityName, mode, out error);
    }

    /// <summary>Resets the view camera - used by the debug protocol so agent sessions can reframe the origin.</summary>
    internal void ResetView()
    {
        _camSelectionHandling.ResetView();
    }

    /// <summary>Puts the primary output window into setup mode, showing it first if none is visible.</summary>
    public static void EnterSetupOnPrimaryWindow()
    {
        if (!TryGetPrimaryOutputWindow(out var window))
        {
            if (OutputWindowInstances.Count == 0)
                return;

            window = (OutputWindow)OutputWindowInstances[0];
            window.Config.Visible = true;
        }

        window._setupMode.EnterSetupMode();
    }

    /// <summary>
    /// The window that P, the parameter window and render export use: the visible one with the lowest number.
    /// Picking by number rather than list order keeps it stable when other output windows open, close or a
    /// layout re-creates them.
    /// </summary>
    public static bool TryGetPrimaryOutputWindow([NotNullWhen(true)] out OutputWindow? outputWindow)
    {
        outputWindow = null;
        var lowestNumber = int.MaxValue;
        foreach (var window in OutputWindowInstances)
        {
            if (!window.Config.Visible || window is not OutputWindow candidate)
                continue;

            var number = candidate.GetOutputNumber();
            if (outputWindow != null && number >= lowestNumber)
                continue;

            outputWindow = candidate;
            lowestNumber = number;
        }

        return outputWindow != null;
    }

    internal bool IsPrimary => TryGetPrimaryOutputWindow(out var primary) && primary == this;

    /// <summary>Outlines the window in selection blue, e.g. while a menu row that targets it is hovered.</summary>
    internal void DrawHighlightOutline()
    {
        var min = _lastScreenRectMin;
        var max = _lastScreenRectMax;
        if (max.X <= min.X || max.Y <= min.Y)
            return;

        SetupStrokes.SnapRect(ref min, ref max);
        SetupStrokes.DrawInlineRect(ImGui.GetForegroundDrawList(), min, max, UiColors.StatusActivated, isSelected: true);
    }

    public Texture2D? GetCurrentTexture()
    {
        return _imageCanvas.LastTexture;
    }

    /// <summary>The type of what the window drew last frame — the shown op's output, or the texture of the send an
    /// op without outputs falls back to. Null while nothing is drawn.</summary>
    public Type? ShownOutputType { get; private set; }

    protected override void Close()
    {
        SaveStateToProject();
        OutputWindowInstances.Remove(this);
    }

    protected override void AddAnotherInstance()
    {
        // ReSharper disable once ObjectCreationAsStatement
        new OutputWindow();
    }

    internal override List<Window> GetInstances()
    {
        return OutputWindowInstances;
    }
    #endregion

    protected override void DrawContent()
    {
        SyncStateWithProject();
        ConsumeRequestedShowInGraph();

        _lastScreenRectMin = ImGui.GetWindowPos();
        _lastScreenRectMax = _lastScreenRectMin + ImGui.GetWindowSize();

        if (ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows) || ImGui.IsWindowFocused(ImGuiFocusedFlags.ChildWindows))
            T3.SystemUi.OperatorKeyboardCapture.MarkOutputWindowActive();

        // In skill training the toolbar is hidden, so force the window-fitting resolution
        // instead of whatever the level project saved (typically 1920x1080).
        if (SkillTraining.IsInPlayMode && _selectedResolution != ResolutionHandling.DefaultResolution)
            _selectedResolution = ResolutionHandling.DefaultResolution;

        // Sync copy-based fields to State every frame so saves always capture current values
        SyncCopyFieldsToState();

        Pinning.TryGetPinnedOrSelectedInstance(out var drawnInstance, out var graphCanvas);
        ShownOutputType = drawnInstance is { Outputs.Count: > 0 } ? drawnInstance.Outputs[0].ValueType : null;

        // The Flow Outliner strip sits under the canvas; the canvas child takes what it leaves.
        var contentHeight = Math.Max(60 * T3Ui.UiScaleFactor, ImGui.GetContentRegionAvail().Y - _setupMode.OutlinerReservedHeight);
        ImGui.BeginChild("##content",
                         new Vector2(0, contentHeight),
                         ImGuiChildFlags.None,
                         ImGuiWindowFlags.NoScrollbar |
                         ImGuiWindowFlags.NoMove |
                         ImGuiWindowFlags.NoScrollWithMouse |
                         ImGuiWindowFlags.NoBackground
                        );
        {
            // Very ugly hack to prevent scaling the output above window size
            var keepScale = T3Ui.UiScaleFactor;

            // Draw output
            _imageCanvas.SetAsCurrent();
            _imageCanvas.OutputIndex = GetOutputNumber();

            // Move down to avoid overlapping with the toolbar — none while the outliner strip hosts it.
            ImGui.SetCursorPos(ImGui.GetCursorStartPos() + new Vector2(0, _setupMode.IsHeaderHostedByStrip ? 0 : 40));
            // ImGui 1.91 sets an internal IsSetPos flag on SetCursorPos and asserts in End()
            // if no item is submitted afterwards. The image canvas draws to the raw draw list
            // and does not emit items, so submit an empty Dummy as an extent marker.
            ImGui.Dummy(Vector2.Zero);

            if (_setupMode.TryDrawEditingView(drawnInstance, EvaluationContext, keepsPinnedOp: KeepsPinnedOp()))
            {
                // Output-editing view (focused send op or picked entity) was drawn — give it the
                // breadcrumb so the outliner and op selection stay reachable while editing. With the strip
                // shown its header row is the toolbar (setup menu carries the pin and the strip toggle).
                if (!SkillTraining.IsInPlayMode && !_setupMode.IsHeaderHostedByStrip)
                {
                    ImGui.SetCursorPos(ImGui.GetCursorStartPos());
                    CustomComponents.PushToolbarIconBackground();
                    _setupMode.DrawPinIndicator();
                    Pinning.DrawPinning(IsPrimary, _drawOutputMenuExtras);
                    ImGui.SameLine(0, 16 * T3Ui.UiScaleFactor);
                    _setupMode.DrawSetupButton();
                    CustomComponents.PopToolbarIconBackground();
                }
            }
            else if (graphCanvas != null)
            {
                ViewCube.IsViewCovered = false;
                SelectionPlane.SelectedElements = null;
                ShownOutputType = UpdateAndDrawOutput(drawnInstance, out var drawnType);
                ImageOutputCanvas.Deactivate();
                _camSelectionHandling.SelectedElements = SelectionPlane.SelectedElements;
                // An operator drawing in the output, like Sketch, uses the same drags that would steer the view camera.
                var isInputCapturedByOperator = T3.SystemUi.OperatorKeyboardCapture.CapturedBy != Guid.Empty;
                if (drawnType == typeof(Command) && !SkillTraining.IsInPlayMode && !ViewCube.IsViewCovered)
                {
                    var cubeTopRight = _lastScreenRectMin + new Vector2(_lastScreenRectMax.X - _lastScreenRectMin.X, 0)
                                       + new Vector2(-2, 42) * T3Ui.UiScaleFactor;
                    var isCubeVisible = UserSettings.Config.ShowViewCube && (State.IsGridShown || State.ShowGizmos != GizmoVisibility.Off);
                    if (_camSelectionHandling.DrawViewCube(isCubeVisible, !isInputCapturedByOperator, cubeTopRight))
                        SaveStateToProject();
                }

                _camSelectionHandling.Update(drawnInstance, drawnType, isInputCapturedByOperator);
                var editingFlags = _camSelectionHandling.PreventImageCanvasInteraction
                                   | SkillTraining.IsInPlayMode
                                   | drawnType != typeof(Texture2D)
                                       ? T3Ui.EditingFlags.PreventMouseInteractions
                                       : T3Ui.EditingFlags.None;

                if ((editingFlags & T3Ui.EditingFlags.PreventMouseInteractions) != 0)
                    T3Ui.UiScaleFactor = 1;
                
                _imageCanvas.Update(editingFlags);

                T3Ui.UiScaleFactor = keepScale;

                if (UserActions.FocusSelection.Triggered() || (drawnType == typeof(Command) && UserActions.CameraReset.Triggered()))
                {
                    if (drawnType == typeof(Command))
                    {
                        _camSelectionHandling.CenterSelectionOrResetView();
                    }
                    else
                    {
                        FitOrResetView(drawnType);
                    }
                }

                ImGui.PushStyleColor(ImGuiCol.Text, UiColors.Text.Rgba);
                ImGui.PushStyleColor(ImGuiCol.FrameBg, UiColors.BackgroundButton.Rgba);
                ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, UiColors.BackgroundHover.Rgba);
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, UiColors.BackgroundHover.Rgba);
                ImGui.PushStyleColor(ImGuiCol.ChildBg, Vector4.Zero);
                ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, new Vector4(0.3f, 0.3f, 0.3f, 0.1f));

                if (!SkillTraining.IsInPlayMode)
                {
                    DrawToolbar(drawnType);
                    DrawRenderProgressBar();
                }
                
                ImGui.PopStyleColor(6);

                if (!SkillTraining.IsInPlayMode)
                    DrawViewContextMenu(drawnType, canOpen: !isInputCapturedByOperator && !ViewCube.IsViewCovered);
            }

            CustomComponents.DrawWindowFocusFrame();
        }
        ImGui.EndChild();

        if (_setupMode.DrawOutliner())
            FlagSymbolUiAsModified();
    }


    public static readonly List<Window> OutputWindowInstances = [];
    public ViewSelectionPinning Pinning { get; } = new();

    /// <inheritdoc cref="OutputSetupModeView.TryLeaveSetupMode"/>
    internal bool TryLeaveSetupMode() => _setupMode.TryLeaveSetupMode();

    internal bool IsInSetupMode => _setupMode.IsSetupMode;

    internal void EnterSetupMode() => _setupMode.EnterSetupMode();

    internal void ToggleSetupMode()
    {
        if (!_setupMode.TryLeaveSetupMode())
            _setupMode.EnterSetupMode();
    }

    /// <summary>For a click on a send op that was already selected, which the mode's following of the graph focus can't see.</summary>
    internal static void EnterSetupModeForSendOpClick()
    {
        foreach (var window in OutputWindowInstances)
        {
            if (window is OutputWindow { Config.Visible: true } outputWindow && !outputWindow.KeepsPinnedOp())
                outputWindow._setupMode.EnterSetupMode();
        }
    }

    /** A pin keeps the op on view only while another window can take the setup; a lone window would otherwise never open it from the graph. */
    private bool KeepsPinnedOp()
    {
        if (!Pinning.IsPinned)
            return false;

        foreach (var window in OutputWindowInstances)
        {
            if (window != this && window.Config.Visible && window is OutputWindow { Pinning.IsPinned: false })
                return true;
        }

        return false;
    }

    /// <summary>
    /// Requests the automatic "Show in Graph" that follows opening a project. Deferred, because the
    /// Output View only learns which project it belongs to when it next syncs its state.
    /// </summary>
    internal static void RequestShowInGraphOnProjectOpen()
    {
        _showInGraphRequested = true;
    }

    private void ConsumeRequestedShowInGraph()
    {
        if (!_showInGraphRequested)
            return;

        if (ProjectView.Focused == null)
        {
            _showInGraphRequested = false;
            return;
        }

        // The request is global, so only the primary window acts on it.
        if (!TryGetPrimaryOutputWindow(out var primary) || primary != this)
            return;

        _showInGraphRequested = false;
        Pinning.ShowInGraph();
    }

    /** The number in the window title ("Output View##1"), which stays the same when other output windows close. */
    internal int GetOutputNumber()
    {
        var title = Config.Title;
        var separatorIndex = title.LastIndexOf("##", StringComparison.Ordinal);
        if (separatorIndex < 0 || !int.TryParse(title.AsSpan(separatorIndex + 2), out var number))
            return -1;

        return number;
    }

    private static bool _showInGraphRequested;
    private Vector2 _lastScreenRectMin;
    private Vector2 _lastScreenRectMax;
    private readonly OutputSetupModeView _setupMode = new();

    private System.Numerics.Vector4 _backgroundColor = new(0.1f, 0.1f, 0.1f, 1.0f);
    internal readonly EvaluationContext EvaluationContext = new();
    private readonly ImageOutputCanvas _imageCanvas = new();
    private readonly CameraSelectionHandling _camSelectionHandling;
    private readonly System.Action _drawOutputMenuExtras;
    private ResolutionHandling.Resolution _selectedResolution = ResolutionHandling.DefaultResolution;
    internal Int2 RequestedResolution { get; private set; }
    private readonly EditResolutionDialog _resolutionDialog = new();

}
