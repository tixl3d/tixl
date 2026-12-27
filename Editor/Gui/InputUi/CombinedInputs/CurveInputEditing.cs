#nullable enable
using ImGuiNET;
using T3.Core.Animation;
using T3.Core.DataTypes;
using T3.Core.Operator;
using T3.Core.Operator.Slots;
using T3.Core.Utils;
using T3.Editor.Gui.Interaction;
using T3.Editor.Gui.Interaction.Keyboard;
using T3.Editor.Gui.Interaction.WithCurves;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.Gui.Windows.TimeLine;
using T3.Editor.Gui.Windows.TimeLine.Raster;
using T3.Editor.UiModel.Commands;
using T3.Editor.UiModel.Commands.Animation;
using T3.Editor.UiModel.InputsAndTypes;
using T3.Editor.UiModel.ProjectHandling;
using T3.Editor.UiModel.Selection;

namespace T3.Editor.Gui.InputUi.CombinedInputs;

/// <summary>
/// Handles editing of Curve-Inputs in parameter windows and Graph CustomUi.
/// </summary>
/// <remarks>
/// The view settings (selection, zoom, scale, etc.) for each canvas are stored in a dictionary of <see cref="T3.Editor.Gui.InputUi.CombinedInputs.CurveInputEditing.CurveInteraction"/> instances.  
/// </remarks>
internal static class CurveInputEditing
{
    internal static InputEditStateFlags DrawCanvasForCurve(ref Curve curveRef, Symbol.Child.Input input, bool cloneIfModified, Instance compositionOp,
                                                           CurveRanges range = CurveRanges.Free,
                                                           T3Ui.EditingFlags flags = T3Ui.EditingFlags.None)
    {
        var keepScale = T3Ui.UiScaleFactor;
        T3Ui.UiScaleFactor = 1;

        var imGuiId = ImGui.GetID("");
        var curveForEditing = curveRef;
        if (cloneIfModified)
        {
            if (!_clonedDefaultCurves.TryGetValue(input.DefaultValue, out var clonedCurve))
            {
                clonedCurve = curveRef.TypedClone();
                _clonedDefaultCurves[input.DefaultValue] = clonedCurve;
            }

            curveForEditing = clonedCurve;
        }

        _interactionFlags = flags;
        if (!_interactionForCurve.TryGetValue(imGuiId, out var curveInteraction))
        {
            curveInteraction = new CurveInteraction()
                                   {
                                       Curves = new List<Curve>() { curveForEditing }
                                   };

            _interactionForCurve.Add(imGuiId, curveInteraction);
        }
        else if (curveInteraction.Curves.Count != 1 || curveInteraction.Curves[0] != curveForEditing)
        {
            curveInteraction.Curves.Clear();
            curveInteraction.Curves.Add(curveForEditing);

            if (range != CurveRanges.Free)
                curveInteraction.RequestFit();
        }

        curveInteraction.SetRange(range);
        curveInteraction.EditState = InputEditStateFlags.Nothing;
        curveInteraction.Draw(compositionOp, _selectionFence);

        var modified = curveInteraction.EditState != InputEditStateFlags.Nothing;

        if (modified && cloneIfModified)
        {
            curveRef = curveForEditing;
            _clonedDefaultCurves.Remove(input.DefaultValue);
        }

        T3Ui.UiScaleFactor = keepScale;
        return curveInteraction.EditState;
    }

    /// <summary>
    /// Implement interaction of manipulating the individual keyframes
    /// </summary>
    internal sealed class CurveInteraction : CurveEditing
    {
        internal List<Curve> Curves = new();
        private readonly SingleAnimationCanvas _singleCurveCanvas = new() { ImGuiTitle = "canvas" + _interactionForCurve.Count };

        //public ScalableCanvas Canvas => _canvas;

        internal InputEditStateFlags EditState { get; set; } = InputEditStateFlags.Nothing;

        internal void RequestFit() => _singleCurveCanvas.NeedToAdjustScopeAfterFirstRendering = true;

        internal void SetRange(CurveRanges range)
        {
            if (_range == range)
                return;

            _range = range;
            RequestFit();
        }

        internal void Draw(Instance compositionOp, SelectionFence selectionFence)
        {
            _singleCurveCanvas.Draw(Curves[0], _range, this, compositionOp, selectionFence);
        }

        #region implement editing ---------------------------------------------------------------
        protected override IEnumerable<Curve> GetAllCurves()
        {
            return Curves;
        }

        protected override IEnumerable<KeyframeCopyAndPasting.CurveWithDetails> GetAllCurvesWithDetails()
        {
            for (var index = 0; index < Curves.Count; index++)
            {
                var curve = Curves[index];
                yield return new KeyframeCopyAndPasting.CurveWithDetails(Curve: curve,
                                                                         ChildId: Guid.Empty,  InputId: Guid.Empty, CurveIndex: index);
            }
        }

        protected override void ViewAllOrSelectedKeys(bool alsoChangeTimeRange = false)
        {
            RequestFit();
        }

        protected override void DeleteSelectedKeyframes(Instance compositionOp)
        {
            foreach (var curve in GetAllCurves())
            {
                foreach (var keyframe in curve.GetVDefinitions().ToList())
                {
                    if (!SelectedKeyframes.Contains(keyframe))
                        continue;

                    curve.RemoveKeyframeAt(keyframe.U);
                    SelectedKeyframes.Remove(keyframe);
                }
            }
        }

        /// <summary>
        /// Reports edits that don't set <see cref="EditState"/> themselves: dragged tangents, inserted or deleted keys
        /// and the context menu. Without this the operator keeps using the unmodified curve.
        /// </summary>
        private void ReportOtherEdits(bool curveChanged)
        {
            if (EditState != InputEditStateFlags.Nothing)
                return;

            if (curveChanged)
            {
                EditState = InputEditStateFlags.Modified;

                // Starts a new undo step, so that undoing a later edit doesn't revert this one too.
                if (!_isReportingTangentDrag)
                    EditState |= InputEditStateFlags.Started;

                _isReportingTangentDrag |= CurvePoint.IsDraggingTangent;
            }

            if (_isReportingTangentDrag && !CurvePoint.IsDraggingTangent)
            {
                EditState |= InputEditStateFlags.Finished;
                _isReportingTangentDrag = false;
            }
        }

        protected override void PasteKeyframes()
        {
            Log.Debug("Pasting to curve inputs is not implemented yet.");
        }

        protected internal override void HandleCurvePointDragging(in Guid compositionSymbolId, VDefinition vDef, bool isSelected)
        {
            if ((_interactionFlags & T3Ui.EditingFlags.PreventMouseInteractions) != 0)
                return;

            // if (ImGui.IsItemHovered())
            // {
            //     ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
            // }

            if (!ImGui.IsItemActive())
            {
                if (ImGui.IsItemDeactivated())
                {
                    if (_changeKeyframesCommand != null)
                    {
                        CompleteDragCommand();
                    }
                    else
                    {
                        // This happens when clicking on keyframes for selection...
                        //Log.Error("Deactivated keyframe dragging without valid command?");
                    }
                }

                return;
            }

            // Sadly, this hotkey interferes with the "Allow manipulation in graph custom ui hot key"
            // if (ImGui.GetIO().KeyCtrl)
            // {
            //     if (isSelected)
            //         SelectedKeyframes.Remove(vDef);
            //
            //     return;
            // }

            if (!isSelected)
            {
                if (!ImGui.GetIO().KeyShift)
                {
                    SelectedKeyframes.Clear();
                }

                SelectedKeyframes.Add(vDef);
            }

            if (!ImGui.IsMouseDragging(0, 2f))
                return;

            if (_changeKeyframesCommand == null)
            {
                StartDragCommand(compositionSymbolId);
            }

            var newDragPosition = _singleCurveCanvas.InverseTransformPositionFloat(ImGui.GetIO().MousePos);
            double u = newDragPosition.X;
            var enableSnapping = ImGui.GetIO().KeyShift;
            if (enableSnapping && _singleCurveCanvas.SnapHandlerForU.TryCheckForSnapping(u, out var snappedUValue, _singleCurveCanvas.Scale.X * 1.5f))
            {
                u = snappedUValue;
            }

            double v = newDragPosition.Y;

            if (enableSnapping && _singleCurveCanvas.SnapHandlerForV.TryCheckForSnapping(v, out var snappedVValue, _singleCurveCanvas.Scale.Y * 1.5f))
            {
                v = snappedVValue;
            }

            if (_range != CurveRanges.Free)
            {
                var edgeSnapDistance = new Vector2(UserSettings.Config.SnapStrength) / _singleCurveCanvas.Scale;
                u = CurveRangeLimits.SnapToEdges(u, Math.Abs(edgeSnapDistance.X));
                v = CurveRangeLimits.SnapToEdges(v, Math.Abs(edgeSnapDistance.Y));
            }

            UpdateDragCommand(u - vDef.U, v - vDef.Value);

            EditState = InputEditStateFlags.Modified;
        }

        private ICommand StartDragCommand(Guid symbolId)
        {
            _changeKeyframesCommand = new ChangeKeyframesCommand(SelectedKeyframes, GetAllCurves());
            return _changeKeyframesCommand;
        }

        private void UpdateDragCommand(double dt, double dv)
        {
            CurveRangeLimits.LimitMovement(_range, Curves[0], SelectedKeyframes, ref dt, ref dv);

            foreach (var vDefinition in SelectedKeyframes)
            {
                vDefinition.U += dt;
                vDefinition.Value += dv;
            }

            RebuildCurveTables();
            EditState = InputEditStateFlags.Modified;
        }

        // FIXME: This needs to be called
        private void CompleteDragCommand()
        {
            if (_changeKeyframesCommand == null)
                return;

            _changeKeyframesCommand.StoreCurrentValues();
            UndoRedoStack.Add(_changeKeyframesCommand);
            _changeKeyframesCommand = null;
            EditState = InputEditStateFlags.Finished;
        }

        private static ChangeKeyframesCommand? _changeKeyframesCommand;
        private CurveRanges _range;
        private bool _isReportingTangentDrag;
        #endregion

        #region handle selection ----------------------------------------------------------------
        private void HandleFenceSelection(SelectionFence selectionFence)
        {
            switch (selectionFence.UpdateAndDraw(out _))
            {
                case SelectionFence.States.Updated:
                    var boundsInCanvas = _singleCurveCanvas.InverseTransformRect(selectionFence.BoundsInScreen).MakePositive();
                    SelectedKeyframes.Clear();
                    foreach (var point in GetAllKeyframes())
                    {
                        if (boundsInCanvas.Contains(new Vector2((float)point.U, (float)point.Value)))
                            SelectedKeyframes.Add(point);
                    }

                    break;

                case SelectionFence.States.CompletedAsClick:
                    SelectedKeyframes.Clear();
                    break;
            }
        }
        #endregion

        /// <summary>
        /// Implement canvas for showing and manipulating curve
        /// </summary>
        internal sealed class SingleAnimationCanvas : AnimationCanvas
        {
            public SingleAnimationCanvas()
            {
                SnapHandlerForU.AddSnapAttractor(_standardRaster);
                SnapHandlerForV.AddSnapAttractor(_horizontalRaster);
            }

            public void Draw(Curve curve, CurveRanges range, CurveInteraction interaction, Instance compositionOp, SelectionFence selectionFence)
            {
                _range = range;
                _hasPopupButton = _interactionFlags.HasFlag(T3Ui.EditingFlags.PreventZoomWithMouseWheel);
                var height = _interactionFlags.HasFlag(T3Ui.EditingFlags.ExpandVertically)
                                 ? ImGui.GetContentRegionAvail().Y
                                 : DefaultCurveParameterHeight;

                var interactionFlags = T3Ui.EditingFlags.PreventZoomWithMouseWheel
                                       | T3Ui.EditingFlags.PreventMouseInteractions
                                       | T3Ui.EditingFlags.PreventPanningWithMouse;

                var interactionDisabled = (_interactionFlags & interactionFlags) != T3Ui.EditingFlags.None;
                if (interactionDisabled)
                {
                    var reenableThroughHotkey = ImGui.GetIO().KeyCtrl;
                    if (reenableThroughHotkey)
                    {
                        _interactionFlags &= ~interactionFlags;
                    }
                }

                var graphCanvas = ProjectView.Focused?.GraphView;
                DrawAnimationCanvas(DrawCanvasContent, selectionFence, height, _interactionFlags);
                return;

                void DrawCanvasContent(InteractionState interactionState)
                {
                    var compositionSymbolId = compositionOp.Symbol.Id;
                    _standardRaster.Draw(this);
                    _horizontalRaster.Draw(this);
                    DrawRangeIndicator();
                    curve.UpdateTangents();
                    var changeCountBeforeEditing = curve.ChangeCount;
                    TimelineCurveEditor.DrawCurveLine(curve, this, UiColors.Gray);

                    foreach (var keyframe in interaction.GetAllKeyframes().ToArray())
                    {
                        CurvePoint.Draw(compositionSymbolId, keyframe, this, interaction.SelectedKeyframes.Contains(keyframe), interaction);
                    }

                    //var min = ImGui.GetWindowPos() ;
                    //ImGui.GetWindowDrawList().AddText(min, Color.Green, " Curve #" + _objectIdGenerator.GetId(curve, out _));

                    interaction.HandleFenceSelection(selectionFence);

                    // Handle keyboard interaction 
                    if (ImGui.IsWindowHovered() && KeyActionHandling.Triggered(UserActions.FocusSelection))
                    {
                        interaction.ViewAllOrSelectedKeys();
                    }

                    if (ImGui.IsWindowHovered() && KeyActionHandling.Triggered(UserActions.DeleteSelection))
                    {
                        interaction.DeleteSelectedKeyframes(compositionOp);
                    }

                    interaction.DrawContextMenu(compositionOp);
                    HandleCreateNewKeyframes(curve);
                    interaction.ReportOtherEdits(curve.ChangeCount != changeCountBeforeEditing);
                    UpdateFit(interaction, interactionState);
                }
            }

            private void UpdateFit(CurveInteraction interaction, InteractionState interactionState)
            {
                if (interactionState.UserPannedCanvas || interactionState.UserZoomedCanvas)
                    _keepsFit = false;

                var windowSize = ImGui.GetWindowSize();
                var wasResized = _range != CurveRanges.Free && _keepsFit && windowSize != _fittedWindowSize;
                if (!NeedToAdjustScopeAfterFirstRendering && !wasResized)
                    return;

                var hasKeys = TryGetBoundsOnCanvas(interaction.GetAllKeyframes(), out var bounds);
                if (_range == CurveRanges.Free)
                {
                    SetScopeToCanvasArea(bounds, flipY: true, 30, 15);
                }
                else
                {
                    var unitRange = new ImRect(Vector2.Zero, Vector2.One);
                    if (hasKeys)
                        unitRange.Add(bounds);

                    // Leaves room to drag points past the edge.
                    var minPadding = new Vector2(30 * T3Ui.UiScaleFactor);
                    var padding = _hasPopupButton ? minPadding : Vector2.Max(minPadding, windowSize * PopupPaddingFactor);
                    var popupButtonWidth = _hasPopupButton ? ImGui.GetFrameHeight() : 0;
                    SetScopeToCanvasArea(unitRange, flipY: true, padding.X, padding.Y, extraPaddingLeft: popupButtonWidth);
                }

                NeedToAdjustScopeAfterFirstRendering = false;
                _keepsFit = true;
                _fittedWindowSize = windowSize;
            }

            private void DrawRangeIndicator()
            {
                if (_range == CurveRanges.Free)
                    return;

                var min = WindowPos;
                var max = WindowPos + WindowSize;
                var topLeft = TransformPosition(new Vector2(0, 1));
                var bottomRight = TransformPosition(new Vector2(1, 0));
                var left = topLeft.X.Clamp(min.X, max.X);
                var right = bottomRight.X.Clamp(min.X, max.X);
                var top = topLeft.Y.Clamp(min.Y, max.Y);
                var bottom = bottomRight.Y.Clamp(min.Y, max.Y);

                var outsideColor = UiColors.BackgroundFull.Fade(0.3f);
                Drawlist.AddRectFilled(min, new Vector2(left, max.Y), outsideColor);
                Drawlist.AddRectFilled(new Vector2(right, min.Y), max, outsideColor);

                var limitsValues = _range == CurveRanges.NormalizedXY;
                if (limitsValues)
                {
                    Drawlist.AddRectFilled(new Vector2(left, min.Y), new Vector2(right, top), outsideColor);
                    Drawlist.AddRectFilled(new Vector2(left, bottom), new Vector2(right, max.Y), outsideColor);
                }

                var edgeColor = UiColors.ForegroundFull.Fade(0.2f);
                var guideColor = limitsValues ? edgeColor : UiColors.ForegroundFull.Fade(0.08f);
                var lineWidth = MathF.Max(1, MathF.Round(T3Ui.UiScaleFactor));
                Drawlist.AddRectFilled(new Vector2(topLeft.X, min.Y), new Vector2(topLeft.X + lineWidth, max.Y), edgeColor);
                Drawlist.AddRectFilled(new Vector2(bottomRight.X, min.Y), new Vector2(bottomRight.X + lineWidth, max.Y), edgeColor);
                Drawlist.AddRectFilled(new Vector2(left, topLeft.Y), new Vector2(right, topLeft.Y + lineWidth), guideColor);
                Drawlist.AddRectFilled(new Vector2(left, bottomRight.Y), new Vector2(right, bottomRight.Y + lineWidth), guideColor);
            }

            protected override bool TryLimitNewKeyframe(Curve curve, ref double u, ref double value)
            {
                if (_range == CurveRanges.Free)
                    return true;

                if (_range == CurveRanges.NormalizedXY)
                    value = value.Clamp(0, 1);

                var limitedU = u.Clamp(0, 1);
                var isOutside = limitedU != u;
                u = limitedU;

                // Inserting at an occupied time would replace the key at the edge.
                return !isOutside || !curve.HasVAt(u);
            }

            private const float DefaultCurveParameterHeight = 130;

            /** Fraction of the popup size, shared by both sides. */
            private const float PopupPaddingFactor = 0.14f;

            private CurveRanges _range;

            /** Embedded views have a button at the top left, which would cover a point at (0,1). */
            private bool _hasPopupButton;

            /** Until the user pans or zooms, a resized view keeps showing the complete range. */
            private bool _keepsFit;

            private Vector2 _fittedWindowSize;
            private readonly StandardValueRaster _standardRaster = new() { EnableSnapping = true };
            private readonly HorizontalRaster _horizontalRaster = new();
            public bool NeedToAdjustScopeAfterFirstRendering = true;
        }
    }

    private static readonly Dictionary<uint, CurveInteraction> _interactionForCurve = new();
    private static readonly Dictionary<InputValue, Curve> _clonedDefaultCurves = new();
    private static readonly SelectionFence _selectionFence = new();

    private static T3Ui.EditingFlags _interactionFlags;

    internal enum MoveDirections
    {
        Undecided = 0,
        Vertical,
        Horizontal,
        Both
    }

    internal static MoveDirections MoveDirection = MoveDirections.Undecided;
    internal const float MoveDirectionThreshold = 2;
}