using ImGuiNET;
using T3.Core.Animation;
using T3.Core.DataTypes;
using T3.Core.Operator;
using T3.Editor.Gui.Interaction.Snapping;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.Gui.Windows.TimeLine;
using T3.Editor.UiModel.Commands;
using T3.Editor.UiModel.Selection;

namespace T3.Editor.Gui.Interaction.WithCurves;

internal abstract class AnimationCanvas : ScalableCanvas, ITimeObjectManipulation
{
    protected AnimationCanvas()
    {
        // Start with time 0 well right of the left edge — the dope sheet's parameter headers
        // overlay that edge and would otherwise cover keyframes at the content start.
        ScrollTarget = new Vector2(-3f, 0.0f);
        ScaleTarget = new Vector2(80, -1);
    }

    public string ImGuiTitle = "timeline";

        
    protected void DrawAnimationCanvas(Action<InteractionState> drawAdditionalCanvasContent, SelectionFence? selectionFence, float height = 0, T3Ui.EditingFlags flags = T3Ui.EditingFlags.None, bool drawVSnapIndicator = true)
    {

        ImGui.BeginChild(ImGuiTitle, new Vector2(0, height), ImGuiChildFlags.Borders,
                         ImGuiWindowFlags.NoScrollbar |
                         ImGuiWindowFlags.NoMove |
                         ImGuiWindowFlags.NoScrollWithMouse |
                         ImGuiWindowFlags.NoBackground);
        {
            Drawlist = ImGui.GetWindowDrawList();
            UpdateCanvas(out var interactionState, flags);

            // Outer fence is optional — subclasses that handle fence selection per-pane
            // (e.g. timeline in inline-curve-edit mode) pass null to suppress it here.
            if (selectionFence != null && !T3Ui.IsAnyPopupOpen)
            {
                HandleFenceUpdate(selectionFence, out _);
            }
            drawAdditionalCanvasContent(interactionState);

            SnapHandlerForU.DrawSnapIndicator(this);
            // V snap is opt-out: in layouts where V is owned by a sub-canvas with different
            // Y state (e.g. timeline's inline curve pane) the sub-canvas renders it itself,
            // and drawing here would use the outer canvas's Y → wrong screen position.
            if (drawVSnapIndicator)
                SnapHandlerForV.DrawSnapIndicator(this);
        }
        ImGui.EndChild();
    }

    /** Whether dragging a fence to the edge of the view scrolls the canvas. Off for small embedded canvases,
     * whose edge zones would cover most of the view. */
    protected virtual bool FenceScrollsAtEdges => false;

    protected virtual bool FenceScrollsVertically => true;

    private void HandleFenceUpdate(SelectionFence selectionFence, out SelectionFence.SelectModes selectMode)
    {
        var scrollCanvas = FenceScrollsAtEdges ? this : null;
        switch (selectionFence.UpdateAndDraw(out selectMode, canvas: scrollCanvas, scrollVertically: FenceScrollsVertically))
        {
            case SelectionFence.States.Updated:
            case SelectionFence.States.CompletedAsClick:
                UpdateSelectionForArea(selectionFence.BoundsInScreen, selectMode);
                break;
        }
    }


    protected void HandleCreateNewKeyframes(Curve curve)
    {
        var hoverNewKeyframe = !ImGui.IsAnyItemActive()
                               && ImGui.IsWindowHovered()
                               && ImGui.GetIO().KeyAlt
                               && ImGui.IsWindowHovered();
        if (!hoverNewKeyframe)
            return;
            
        var hoverTime = InverseTransformX(ImGui.GetIO().MousePos.X);
        if (SnapHandlerForU.TryCheckForSnapping(hoverTime, out var snappedValue, Scale.X))
        {
            hoverTime = (float)snappedValue;
        }

        double newU = hoverTime;
        var newValue = curve.GetSampledValue(newU);
        if (!TryLimitNewKeyframe(curve, ref newU, ref newValue))
            return;

        if (ImGui.IsMouseReleased(0))
        {
            var dragDistance = ImGui.GetIO().MouseDragMaxDistanceAbs[0].Length();
            if (dragDistance < 2)
            {
                ClearSelection();

                InsertNewKeyframe(curve, newU, newValue);
            }
        }
        else
        {
            var posOnCanvas = new Vector2((float)newU, (float)newValue);
            var iconSize = Icons.FontSize;
            var posOnScreen = TransformPosition(posOnCanvas)
                              - new Vector2(iconSize/2  );
            
            Icons.DrawIconAtScreenPosition(Icon.CurveKeyframe, posOnScreen);
            var drawlist = ImGui.GetWindowDrawList();
            drawlist.AddText(posOnScreen + Vector2.One*20, UiColors.Gray, $"Insert at\n{newU:0.00}  {newValue:0.00}");
        }

        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
    }
    
    /// <summary>
    /// Lets canvases with a limited range adjust a new keyframe, or reject it by returning false.
    /// </summary>
    protected virtual bool TryLimitNewKeyframe(Curve curve, ref double u, ref double value) => true;

    private static void InsertNewKeyframe(Curve curve, double u, double value)
    {
        var newKey = curve.TryGetPreviousKey(u, out var previousKey) 
                         ? previousKey.Clone() 
                         : new VDefinition();

        newKey.Value = value;
        newKey.U = u;
        curve.AddOrUpdateV(u, newKey);
    }

    #region implement ITimeObjectManipulation to forward interaction to children
    public void ClearSelection()
    {
        foreach (var sh in TimeObjectManipulators)
        {
            sh.ClearSelection();
        }
    }

    public void UpdateSelectionForArea(ImRect screenArea, SelectionFence.SelectModes selectMode)
    {
        // When several manipulators share the same keyframe selection set (e.g. DopeSheetArea
        // and TimelineCurveEditor in the inline-pane layout), each one's own
        // "clear on Replace" wipes out the previous manipulator's additions, so only the last
        // dispatched editor's hits survive. Clear once up front, then dispatch as Add.
        // Only manipulators the fence actually concerns are cleared/updated — the clip lanes
        // opt out when the fence is entirely over the keyframe rows (see ParticipatesInFence).
        if (selectMode == SelectionFence.SelectModes.Replace)
        {
            foreach (var sh in TimeObjectManipulators)
            {
                if (sh.ParticipatesInFence(screenArea))
                    sh.ClearSelection();
            }

            selectMode = SelectionFence.SelectModes.Add;
        }

        foreach (var sh in TimeObjectManipulators)
        {
            if (sh.ParticipatesInFence(screenArea))
                sh.UpdateSelectionForArea(screenArea, selectMode);
        }
    }

    private MacroCommand _macro;
    private readonly List<ICommand> _commands = new();
        
    /// <summary>
    /// Set while a drag that started on a keyframe is running: manipulators that opt out of
    /// <see cref="ITimeObjectManipulation.ParticipatesInKeyframeDrag"/> (the clip lanes) are left alone.
    /// </summary>
    private bool _isKeyframeDrag;

    private bool IsPartOfDrag(ITimeObjectManipulation manipulator)
    {
        return !_isKeyframeDrag || manipulator.ParticipatesInKeyframeDrag;
    }

    public ICommand StartDragCommand(in Guid compositionSymbolId)
    {
        return StartDragCommand(compositionSymbolId, isKeyframeDrag: false);
    }

    public void StartKeyframeDragCommand(in Guid compositionSymbolId)
    {
        StartDragCommand(compositionSymbolId, isKeyframeDrag: true);
    }

    private ICommand StartDragCommand(in Guid compositionSymbolId, bool isKeyframeDrag)
    {
        _isKeyframeDrag = isKeyframeDrag;
        _commands.Clear();
        foreach (var manipulators in TimeObjectManipulators)
        {
            if (!IsPartOfDrag(manipulators))
                continue;

            _commands.Add(manipulators.StartDragCommand(compositionSymbolId));
        }
        _macro = new MacroCommand("Move Timeline Items", _commands);
        return null;
    }

    public void UpdateDragCommand(double dt, double dv)
    {
        foreach (var manipulators in TimeObjectManipulators)
        {
            if (!IsPartOfDrag(manipulators))
                continue;

            manipulators.UpdateDragCommand(dt, dv);
        }
    }

    public void UpdateDragAtStartPointCommand(double dt, double dv)
    {
        foreach (var manipulators in TimeObjectManipulators)
        {
            if (!IsPartOfDrag(manipulators))
                continue;

            manipulators.UpdateDragAtStartPointCommand(dt, dv);
        }
    }

    public void UpdateDragAtEndPointCommand(double dt, double dv)
    {
        foreach (var manipulators in TimeObjectManipulators)
        {
            if (!IsPartOfDrag(manipulators))
                continue;

            manipulators.UpdateDragAtEndPointCommand(dt, dv);
        }
    }

    public void UpdateDragStretchCommand(double scaleU, double scaleV, double originU, double originV)
    {
        foreach (var manipulators in TimeObjectManipulators)
        {
            if (!IsPartOfDrag(manipulators))
                continue;

            manipulators.UpdateDragStretchCommand(scaleU, scaleV, originU, originV);
        }
    }

    public TimeRange GetSelectionTimeRange()
    {
        var timeRange = new TimeRange(float.PositiveInfinity, float.NegativeInfinity);

        foreach (var sh in TimeObjectManipulators)
        {
            timeRange.Unite(sh.GetSelectionTimeRange());
        }

        return timeRange;
    }

    public void CompleteDragCommand()
    {
        foreach (var manipulators in TimeObjectManipulators)
        {
            if (!IsPartOfDrag(manipulators))
                continue;

            manipulators.CompleteDragCommand();
        }

        _isKeyframeDrag = false;

        if (_macro == null)
        {
            Log.Warning("Can't complete no valid valid drag command?");
            return;
        }
        UndoRedoStack.AddAndExecute(_macro);
        _macro = null;
    }

    public void DeleteSelectedElements(Instance composition)
    {
        foreach (var s in TimeObjectManipulators)
        {
            s.DeleteSelectedElements(composition);
        }
    }

    protected readonly List<ITimeObjectManipulation> TimeObjectManipulators = new();
    #endregion
        
    public readonly ValueSnapHandler SnapHandlerForU = new(SnapResult.Orientations.Horizontal);
    public readonly ValueSnapHandler SnapHandlerForV = new(SnapResult.Orientations.Vertical);
    protected ImDrawListPtr Drawlist;
    protected override ScalableCanvas Parent => null;
}