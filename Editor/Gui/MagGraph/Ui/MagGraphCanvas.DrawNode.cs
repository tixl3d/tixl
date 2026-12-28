using ImGuiNET;
using System.Diagnostics;
using System.Text;
using T3.Graphics.Compat;
using T3.Core.DataTypes.Vector;
using T3.Core.Model;
using T3.Core.Operator;
using T3.Core.Operator.Interfaces;
using T3.Core.Operator.Slots;
using T3.Core.Resource;
using T3.Core.Stats;
using T3.Core.Utils;
using T3.Editor.Gui.Help;
using T3.Editor.Gui.MagGraph.Interaction;
using T3.Editor.Gui.MagGraph.Model;
using T3.Editor.Gui.MagGraph.States;
using T3.Editor.Gui.OpUis;
using T3.Editor.Gui.OutputUi;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.Gui.Windows.Layouts;
using T3.Editor.Gui.UiHelpers.Thumbnails;
using T3.Editor.Skills.Training;
using T3.Editor.UiModel.Helpers;
using T3.Editor.UiModel.InputsAndTypes;
using Texture2D = T3.Core.DataTypes.Texture2D;

namespace T3.Editor.Gui.MagGraph.Ui;

internal sealed partial class MagGraphView
{
    private void DrawNode(MagGraphItem item, ImDrawListPtr drawList, GraphUiContext context)
    {
        if (item.Variant == MagGraphItem.Variants.Placeholder || item.Instance == null)
            return;

        if (!IsRectVisible(item.Area))
            return;

        if (item.ChildUi != null && item.ChildUi.IsHiddenInCollapsedSection)
            return;

        var idleFadeFactor = 1f;
        var idleFactor = 0f;
        if (item.Variant == MagGraphItem.Variants.Operator && item.Instance != null)
        {
            var framesSinceLastUpdate = 100;
            for (var index = 0; index < item.Instance.Outputs.Count; index++)
            {
                var output = item.Instance.Outputs[index];
                framesSinceLastUpdate = Math.Min(framesSinceLastUpdate, output.DirtyFlag.FramesSinceLastUpdate);
            }

            idleFadeFactor = MathUtils.RemapAndClamp(framesSinceLastUpdate, 0f, 60f, 1f, 0.6f);
            idleFactor = MathUtils.RemapAndClamp(framesSinceLastUpdate, 0f, 60f, 0f, 1f);
        }

        var canvasTextScaleFactor = CanvasScale.Clamp(0.5f, 3);
        
        var typeUiProperties = TypeUiRegistry.GetPropertiesForType(item.PrimaryType);

        var typeColor = typeUiProperties.Color.Fade(_context.GraphOpacity);
        var labelColor = ColorVariations.OperatorLabel.Apply(typeColor);

        var pMin = TransformPosition(item.DampedPosOnCanvas);
        var pMax = TransformPosition(item.DampedPosOnCanvas + item.Size);
        var pMinVisible = pMin;
        var pMaxVisible = pMax;

        // Adjust size when snapped
        var snappedBorders = Borders.None;
        {
            for (var index = 0; index < 1 && index < item.InputLines.Length; index++)
            {
                ref var il = ref item.InputLines[index];
                var c = il.ConnectionIn;
                if (c != null)
                {
                    if (c.IsSnapped)
                    {
                        switch (c.Style)
                        {
                            case MagGraphConnection.ConnectionStyles.MainOutToMainInSnappedVertical:
                                snappedBorders |= Borders.Up;
                                break;
                            case MagGraphConnection.ConnectionStyles.MainOutToMainInSnappedHorizontal:
                            case MagGraphConnection.ConnectionStyles.MainOutToInputSnappedHorizontal:
                                snappedBorders |= Borders.Left;
                                break;
                        }
                    }
                }
            }

            for (var index = 0; index < 1 && index < item.OutputLines.Length; index++)
            {
                ref var ol = ref item.OutputLines[index];
                foreach (var c in ol.ConnectionsOut)
                {
                    if (c.IsSnapped && c.SourceItem == item)
                    {
                        switch (c.Style)
                        {
                            case MagGraphConnection.ConnectionStyles.MainOutToMainInSnappedVertical:
                                snappedBorders |= Borders.Down;
                                break;
                            case MagGraphConnection.ConnectionStyles.MainOutToMainInSnappedHorizontal:
                            case MagGraphConnection.ConnectionStyles.MainOutToInputSnappedHorizontal:
                                snappedBorders |= Borders.Right;
                                break;
                        }
                    }
                }
            }

            // There is probably a better method than this...
            const int snapPadding = 2;
            if ((snappedBorders & Borders.Down) == 0) pMaxVisible.Y -= (int)(snapPadding * 2 * CanvasScale);
            if ((snappedBorders & Borders.Right) == 0) pMaxVisible.X -= (int)(snapPadding * CanvasScale);
        }

        // Background and Outline
        var borders = (int)snappedBorders % 16;
        var imDrawFlags = _borderRoundings[borders];

        drawList.AddRectFilled(pMinVisible,
                               pMaxVisible,
                               Color.Mix(
                                         ColorVariations.OperatorBackground.Apply(typeColor),
                                         ColorVariations.OperatorBackgroundIdle.Apply(typeColor),
                                         idleFactor), CanvasScale < 0.5f ? 0 : 5 * CanvasScale,
                               imDrawFlags);

        // Snapped borders
        if ((snappedBorders & Borders.Down) != 0)
        {
            drawList.AddRectFilled(new Vector2(pMinVisible.X, pMaxVisible.Y),
                                   pMaxVisible - new Vector2(0, 2),
                                   ColorVariations.OperatorOutline.Apply(typeColor));
        }

        if ((snappedBorders & Borders.Right) != 0)
        {
            drawList.AddRectFilled(new Vector2(pMaxVisible.X - 2, pMinVisible.Y),
                                   pMaxVisible,
                                   ColorVariations.OperatorOutline.Apply(typeColor));
        }

        var isSelected = _context.Selector.IsSelected(item);
        if (isSelected)
        {
            drawList.AddRect(pMinVisible, pMaxVisible, UiColors.ForegroundFull.Fade(_context.GraphOpacity),
                             CanvasScale < 0.5 ? 0 : 5 * CanvasScale,
                             imDrawFlags);
        }
        
        var isHighlighted = item.Variant == MagGraphItem.Variants.Operator && 
                            FrameStats.IsIdHovered(item.Instance.SymbolChildId) && !IsHovered;
        if (isHighlighted)
        {
            drawList.AddRect(pMinVisible, pMaxVisible, UiColors.ForegroundFull.Fade(Blink),
                             CanvasScale < 0.5 ? 0 : 5 * CanvasScale,
                             imDrawFlags);
        }


        OpUi.CustomUiResult customUiResult = OpUi.CustomUiResult.None;
        if (Scale.X > 0.3f)
        {
            // Custom Ui
            if (item.Variant == MagGraphItem.Variants.Operator)
            {
                var additionalRightPadding = item.Instance.Outputs.Count> 1 ? 6 * CanvasScale:0;
                customUiResult = item.Instance.DrawCustomUi(drawList, 
                                                            new ImRect(pMinVisible + Vector2.One, 
                                                                       pMaxVisible - Vector2.One - new Vector2(additionalRightPadding,0)), this, ref item.OpUiBinding);
                if ((customUiResult & OpUi.CustomUiResult.IsActive) != 0)
                {
                    context.ItemWithActiveCustomUi = item;
                }
            }
        }

        // ImGUI element for selection
        ImGui.SetCursorScreenPos(pMin);
        ImGui.PushID(item.Id.GetHashCode());
        // ImGui 1.91 asserts on zero-sized InvisibleButton. Guard against
        // nodes that haven't been laid out yet or are fully collapsed.
        var buttonSize = pMax - pMin;
        if (buttonSize.X < 1f) buttonSize.X = 1f;
        if (buttonSize.Y < 1f) buttonSize.Y = 1f;
        ImGui.InvisibleButton("##op", buttonSize);
        var isItemHovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByPopup
                                                | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);

        if (_context.StateMachine.CurrentState == GraphStates.Default
            && isItemHovered
            && (customUiResult & OpUi.CustomUiResult.IsActive) == 0)
        {
            _context.ActiveItem = item;

            // Feed the Help window so it follows the hovered operator without any dwell delay.
            if (item.Variant == MagGraphItem.Variants.Operator && item.SymbolChild != null)
                HoveredHelpTarget.SetOperator(item.SymbolChild.Symbol.Id);
        }

        // if ((customUiResult & OpUi.CustomUiResult.IsActive) != 0)
        // {
        //     //context.StateMachine.SetState(GraphStates.Default, context);
        // }
        
        {
            ParameterPopUp.HandleOpenParameterPopUp(item.ChildUi, item.Instance, customUiResult, new ImRect(pMinVisible, pMaxVisible), openOnLeftClick: false);
        }

        ImGui.PopID();

        var wasDraggingRight = ImGui.GetMouseDragDelta(ImGuiMouseButton.Right).Length() > UserSettings.Config.ClickThreshold;
        if (ImGui.IsMouseReleased(ImGuiMouseButton.Right)
            && !wasDraggingRight
            && isItemHovered
            && !_context.Selector.IsSelected(item))
        {
            item.Select(_context.Selector);
        }

        if ((customUiResult == OpUi.CustomUiResult.None 
             || (customUiResult&OpUi.CustomUiResult.AllowThumbnail) != 0
             ) && CanvasScale > 0.2f)
        {
            // Draw Texture thumbnail
            var hasPreview = TryDrawTexturePreview(item, pMinVisible, pMaxVisible, drawList, typeColor);

            if ((customUiResult & OpUi.CustomUiResult.AllowThumbnail) == 0)
            {

                // Label...
                var name = item.ReadableName;
                if (item.Variant == MagGraphItem.Variants.Output)
                {
                    var height = pMaxVisible.Y - pMinVisible.Y;
                    var width = pMaxVisible.X - pMinVisible.X;

                    _inputIndicatorPoints[0] = pMinVisible;
                    _inputIndicatorPoints[1] = pMinVisible + new Vector2(0.9f * width, 0);
                    _inputIndicatorPoints[2] = pMinVisible + new Vector2(0.9f * width + height / 4, height / 2);
                    _inputIndicatorPoints[3] = pMinVisible + new Vector2(0.9f * width, height);
                    _inputIndicatorPoints[4] = pMinVisible + new Vector2(0, height);

                    drawList.AddConvexPolyFilled(ref _inputIndicatorPoints[0], 5, ColorVariations.Highlight.Apply(typeColor).Fade(0.5f));
                }
                else if (item.Variant == MagGraphItem.Variants.Input)
                {
                    var t = pMaxVisible.Y - pMinVisible.Y;

                    var framesSinceLastUpdate = (item.OutputLines.Length > 0)
                                                    ? (float)(item.OutputLines[0].Output.DirtyFlag.FramesSinceLastUpdate)
                                                    : 1000;
                    var fade = framesSinceLastUpdate.RemapAndClamp(0, 120, 1f, 0.4f);
                    if (framesSinceLastUpdate == 0)
                        fade -= Blink * 0.2f;

                    _inputIndicatorPoints[0] = pMinVisible;
                    _inputIndicatorPoints[1] = pMinVisible + new Vector2(0.2f, 0) * t;
                    _inputIndicatorPoints[2] = pMinVisible + new Vector2(0.5f, 0.5f) * t;
                    _inputIndicatorPoints[3] = pMinVisible + new Vector2(0.2f, 1f) * t;
                    _inputIndicatorPoints[4] = pMinVisible + new Vector2(0.0f, 1f) * t;
                    drawList.AddConvexPolyFilled(ref _inputIndicatorPoints[0], 5, ColorVariations.Highlight.Apply(typeColor).Fade(fade));
                    name = "   " + name;
                }
                // Log.Debug($"{CanvasScale}");
                // Large font when zoomed in, normal otherwise
                var font = CanvasScale > LargeLabelFontMinZoom ? Fonts.FontLarge : Fonts.FontNormal;
                var labelText = name.AddSpacesForImGuiOutput();

                var labelReferenceSize = GetGraphFontSize(font);
                var requiredLabelSize = item.MeasuredLabel.GetWidth(font, labelReferenceSize * font.Scale, name, labelText);

                var paddingForPreview = hasPreview ? MagGraphItem.LineHeight + 15 : 0;
                var availableLabelWidth = (MagGraphItem.Width - paddingForPreview) * 0.9f;
                var downScaleFactor = MathF.Min(1, availableLabelWidth / requiredLabelSize);
                var fontSize = labelReferenceSize * (downScaleFactor * CanvasScale).Clamp(0.1f, 1);

                var visibleLineHeight = Math.Min(pMaxVisible.Y - pMinVisible.Y, MagGraphItem.LineHeight * CanvasScale);
                var labelY = pMin.Y + visibleLineHeight / 2 - fontSize / 2;

                // Smart title: a smaller second line below the operator name. It is a detail that appears only when
                // zooming in, after the name, while the name eases up to make room for it.
                var smartTitle = item.SmartTitleText;
                if (smartTitle != null)
                {
                    var subtitleFont = CanvasScale > LargeLabelFontMinZoom ? Fonts.FontNormal : Fonts.FontSmall;
                    var subtitleSize = MathF.Min(GetGraphFontSize(subtitleFont), visibleLineHeight * SmartTitleHeightRatio);
                    var subtitleFade = CanvasScale.RemapAndClamp(SmartTitleFadeInStartZoom, SmartTitleFadeInEndZoom, 0, 1);
                    if (subtitleFade > 0)
                    {
                        fontSize = MathUtils.Lerp(fontSize,
                                                  MathF.Min(fontSize, visibleLineHeight * (1 - SmartTitleHeightRatio)),
                                                  subtitleFade);
                        var centeredLabelY = pMin.Y + (visibleLineHeight - fontSize) / 2;
                        var raisedLabelY = pMin.Y + (visibleLineHeight - fontSize - subtitleSize) / 2;
                        labelY = MathUtils.Lerp(centeredLabelY, raisedLabelY, subtitleFade);
                        var subtitlePos = new Vector2(MathF.Round(pMin.X + 8 * CanvasScale), MathF.Round(labelY + fontSize));
                        var subtitleColor = labelColor.Fade(0.75f * subtitleFade * CanvasScale.RemapAndClamp(0.3f, 0.7f, 0, 1));
                        DrawSmartTitle(drawList, item, smartTitle, subtitleFont, subtitleSize, subtitlePos,
                                       availableLabelWidth * CanvasScale, subtitleColor);
                    }
                }

                var labelPos = new Vector2(MathF.Round(pMin.X + 8 * CanvasScale), MathF.Round(labelY));

                drawList.AddText(font,
                                 fontSize,
                                 labelPos,
                                 labelColor.Fade(CanvasScale.RemapAndClamp(0.3f, 0.7f, 0, 1)),
                                 labelText);
            }
        }

        var hasHiddenMatchingTypes = false;

        // Indicate hidden matching inputs...
        if (_context.DraggedPrimaryOutputType != null
            && item.Variant == MagGraphItem.Variants.Operator
            && _context.StateMachine.CurrentState == GraphStates.DragConnectionEnd
            && !context.ItemMovement.IsItemDragged(item)
            && _context.ActiveSourceItem != null)
        {
            Debug.Assert(item.Instance != null); // should be true to operator variant

            //hasHiddenMatchingTypes = true;
            for (var inputIndex = 0; inputIndex < item.Instance.Inputs.Count; inputIndex++)
            {
                var inputSlot = item.Instance.Inputs[inputIndex];

                if (inputSlot.ValueType == _context.DraggedPrimaryOutputType
                    && !inputSlot.HasInputConnections)
                {
                    hasHiddenMatchingTypes = true;
                    break;
                }
            }

            if (hasHiddenMatchingTypes && item != _context.ActiveItem)
            {
                var indicatorPos = new Vector2(pMinVisible.X + 5 * CanvasScale, pMaxVisible.Y - 5 * CanvasScale);

                var isSnappedToAnInput = InputSnapper.BestInputMatch.Item != null; 

                var segments = CanvasScale > 1.8f ? 12 : 8;

                if (!isItemHovered || isSnappedToAnInput)
                {
                    drawList.AddCircle(indicatorPos, 3f * CanvasScale, UiColors.ForegroundFull.Fade(Blink), segments, 2f * CanvasScale);
                }
                else
                {
                    if (_hoveredForInputPickingId != item.Id)
                    {
                        _hoverPickingProgress = 0;
                        _hoveredForInputPickingId = item.Id;
                    }

                    // Small animation from indicator to cursor pos
                    {
                        var animDuration = 0.2f;
                        _hoverPickingProgress = (_hoverPickingProgress + 1 / (ImGui.GetIO().Framerate * animDuration)).Clamp(0, 1);
                        var smoothedProgress = MathF.Pow(_hoverPickingProgress, 4);
                        var centerLerp = MathUtils.SmootherStep(0, 1, _hoverPickingProgress);
                        var center = Vector2.Lerp(indicatorPos, ImGui.GetMousePos(), centerLerp);
                        var radius = 3 + smoothedProgress * 3;
                        var circleColor = UiColors.ForegroundFull.Fade(1 - _hoverPickingProgress * 0.5f);
                        CircleInBoxHelper.DrawClippedCircle(pMinVisible, pMaxVisible, center, radius, circleColor, drawList);
                    }

                    // Draw selection outline...
                    drawList.AddRect(pMinVisible, pMaxVisible, UiColors.ForegroundFull.Fade(_hoverPickingProgress * 0.4f), CanvasScale < 0.5 ? 0 : 5 * CanvasScale, imDrawFlags);

                    ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(8, 8));
                    ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 3);
                    ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(3, 4));
                    ImGui.BeginTooltip();
                    var childUi = item.SymbolUi;
                    if (childUi != null)
                    {
                        if (!TypeNameRegistry.Entries.TryGetValue(_context.DraggedPrimaryOutputType, out var typeName))
                            typeName = _context.DraggedPrimaryOutputType.Name;

                        ImGui.PushFont(Fonts.FontNormal);
                        ImGui.TextColored(UiColors.TextMuted, typeName + " inputs");
                        ImGui.PopFont();

                        var inputIndex = 0;
                        foreach (var inputUi in childUi.InputUis.Values)
                        {
                            if (inputIndex <= item.Instance!.Inputs.Count)
                            {
                                var input = item.Instance!.Inputs[inputIndex];
                                if (inputUi.Type == context.DraggedPrimaryOutputType)
                                {
                                    var isConnected = input.HasInputConnections;
                                    var prefix = isConnected ? "× " : "   ";
                                    ImGui.Selectable(prefix + inputUi.InputDefinition.Name);
                                }
                            }

                            inputIndex++;
                        }
                    }

                    ImGui.EndTooltip();
                    ImGui.PopStyleVar(3);
                }
            }
        }

        // 8.5 -> 7.9ms
        //return;

        // Missing primary input indicator
        if (item.InputLines.Length > 0)
        {
            var inputLine = item.InputLines[0];

            // ReSharper disable once ConstantConditionalAccessQualifier
            var isMissing = inputLine.InputUi?.Relevancy == Relevancy.Required && inputLine.ConnectionIn == null;
            if (isMissing)
            {
                DrawMissingInputIndicator(drawList, item, pMin, inputLine);
            }
        }

        var borderColor = ColorVariations.OperatorOutline.Apply(typeColor);
        IReadOnlyList<ISlot> multiInputSlots = null;
        if (CanvasScale > 0.5f)
        {
            // Input labels...
            if ((customUiResult & OpUi.CustomUiResult.PreventInputLabels) == 0)
            {
                int inputIndex;
                var itemWidth = pMax.X - pMin.X;

                var inputLabelReferenceSize = GetGraphFontSize(Fonts.FontNormal);
                var labelFontSize = MathF.Min(inputLabelReferenceSize * Fonts.FontNormal.Scale * canvasTextScaleFactor,
                                              inputLabelReferenceSize);
                var reservedValueWidth = Fonts.FontNormal.CalcTextSizeA(labelFontSize, float.MaxValue, 0, "-000.000").X;
                for (inputIndex = 0; inputIndex < item.InputLines.Length; inputIndex++)
                {
                    var inputLine = item.InputLines[inputIndex];

                    // Draw multi-input region
                    if (item.Variant == MagGraphItem.Variants.Operator)
                    {
                        var inputSlot = item.Instance.GetInput(inputLine.Input.Id);
                        var isMultiInput = inputLine.InputUi.InputDefinition.IsMultiInput;


                        // Start new multiInputGroup
                        if (isMultiInput && inputLine.MultiInputIndex == 0)
                        {
                            multiInputSlots = inputSlot.TryGetAsMultiInput(out var multiInput) 
                                                  ? multiInput.GetCollectedInputs() 
                                                  : null;

                            var slotCount =  multiInputSlots?.Count ?? 0;
                            if (slotCount == 0)
                                slotCount = 1;
                            
                            var y2 = pMin.Y + GridSizeOnScreen.Y * (inputIndex);
                            var rMin = new Vector2(pMin.X + (isSelected ? 1 : 0), y2 + 0.2f * GridSizeOnScreen.Y);
                            var size = new Vector2(pMin.X + itemWidth * 0.04f, y2 + (slotCount - 0.2f) * GridSizeOnScreen.Y) - rMin;
                            drawList.AddQuadFilled(rMin,
                                                   rMin + new Vector2(size.X, size.X),
                                                   rMin + new Vector2(size.X, size.Y - size.X),
                                                   rMin + new Vector2(0, size.Y),
                                                   borderColor.Fade(0.7f)
                                                  );
                        }

                        if (!isMultiInput)
                        {
                            multiInputSlots = null;
                        }
                    }

                    // Skip label for first primary input
                    if (inputIndex == 0)
                        continue;

                    var isMissing = inputLine.InputUi.Relevancy == Relevancy.Required && inputLine.ConnectionIn == null;
                    if (isMissing)
                    {
                        DrawMissingInputIndicator(drawList, item, pMin + new Vector2(0, GridSizeOnScreen.Y * inputIndex), inputLine);
                    }

                    
                    var label = inputLine.InputUi.InputDefinition.Name ?? "?";
                    
                    if (inputLine.MultiInputIndex > 0)
                    {
                        label = " +" + inputLine.MultiInputIndex;

                        // Draw 16 byte padding borders
                        if (inputLine.MultiInputIndex % 4 == 0)
                        {
                            var y2 = pMin.Y + GridSizeOnScreen.Y * (inputIndex);

                            drawList.AddRectFilled(new Vector2(pMin.X + itemWidth * 0.04f, y2),
                                                   new Vector2(pMin.X + itemWidth * 0.20f, y2 + 1),
                                                   borderColor.Fade(0.8f)
                                                  );
                        }
                    }

                    var valueAsString = string.Empty;
                    if (CanvasScale > 0.4f)
                    {
                        if (multiInputSlots != null && inputLine.MultiInputIndex < multiInputSlots.Count)
                        {
                            var multiInputSlot = multiInputSlots[inputLine.MultiInputIndex];
                            valueAsString = ValueUtils.GetValueString(multiInputSlot);
                        }
                        else
                        {
                            valueAsString = ValueUtils.GetValueString(item.Instance.GetInput(inputLine.Input.Id));
                        }
                    }

                    // Spaced for reading ("RotationAxis" -> "Rotation Axis"). 
                    var labelText = label.AddSpacesForImGuiOutput();

                    var labelX = pMin.X + 8 * CanvasScale;
                    var valueRightEdge = pMin.X + (item.Size.X - 5) * CanvasScale;
                    var hasValue = !string.IsNullOrWhiteSpace(valueAsString);
                    var valueWidth = 0f;
                    var isValueOnSecondLine = false;
                    var labelWidth = item.InputLines[inputIndex].MeasuredLabel.GetWidth(Fonts.FontNormal, labelFontSize, label, labelText);

                    if (hasValue)
                    {
                        // Values are measured at the size they are drawn with; ImGui.CalcTextSize() would return the
                        // width at the atlas size (UiScaleFactor larger) and push the value off the right edge.
                        valueWidth = Fonts.FontNormal.CalcTextSizeA(labelFontSize, float.MaxValue, 0, valueAsString).X;

                        // A row is tall enough for two lines, so a value without room beside its input name moves
                        // onto the line below it rather than overlapping the name. The decision uses at least the
                        // width of a typical value, so an animated value gaining a digit or a sign doesn't flip the
                        // row between one and two lines every few frames.
                        var layoutWidth = MathF.Max(valueWidth, reservedValueWidth);
                        isValueOnSecondLine = valueRightEdge - layoutWidth < labelX + labelWidth + MinLabelValueGap * CanvasScale;
                    }

                    // A value on its own line makes the text two lines tall; centering that block in the row lifts
                    // the pair by half a line instead of pushing the value into the row below.
                    var textBlockHeight = isValueOnSecondLine ? labelFontSize * 2 : labelFontSize;
                    var labelPos = new Vector2(MathF.Round(labelX),
                                               MathF.Round(pMin.Y + GridSizeOnScreen.Y * (inputIndex + 0.5f) - textBlockHeight / 2 - 2));

                    // A name wider than the node is first drawn smaller, and only cut short where that isn't enough.
                    var availableLabelWidth = valueRightEdge - labelX;
                    var labelDrawSize = labelFontSize;
                    var isLabelCut = false;
                    var fittedLength = 0;
                    var fittedWidth = 0f;
                    if (labelWidth > availableLabelWidth)
                    {
                        var shrinkFactor = MathF.Max(availableLabelWidth / labelWidth, MinInputLabelShrinkFactor);
                        labelDrawSize = labelFontSize * shrinkFactor;
                        isLabelCut = labelWidth * shrinkFactor > availableLabelWidth;
                        if (isLabelCut)
                        {
                            fittedWidth = item.InputLines[inputIndex].MeasuredLabel.GetFittingLength(Fonts.FontNormal, labelDrawSize,
                                                                                                    availableLabelWidth, labelText,
                                                                                                    LabelCutSuffix, out fittedLength);
                        }
                    }

                    var labelDrawPos = new Vector2(labelPos.X, MathF.Round(labelPos.Y + (labelFontSize - labelDrawSize) / 2));
                    var labelDrawColor = labelColor.Fade(0.7f * CanvasScale.RemapAndClamp(0.3f, 0.7f, 0, 1));
                    if (isLabelCut)
                    {
                        drawList.AddText(Fonts.FontNormal, labelDrawSize, labelDrawPos, labelDrawColor, labelText[..fittedLength]);
                        drawList.AddText(Fonts.FontNormal, labelDrawSize, labelDrawPos + new Vector2(fittedWidth, 0), labelDrawColor,
                                         LabelCutSuffix);
                    }
                    else
                    {
                        drawList.AddText(Fonts.FontNormal, labelDrawSize, labelDrawPos, labelDrawColor, labelText);
                    }

                    if (hasValue)
                    {
                        var valuePos = new Vector2(MathF.Round(MathF.Max(valueRightEdge - valueWidth, labelPos.X)),
                                                   MathF.Round(labelPos.Y + (isValueOnSecondLine ? labelFontSize : 0)));

                        drawList.AddText(Fonts.FontNormal,
                                         labelFontSize,
                                         valuePos,
                                         labelColor.Fade(0.5f),
                                         valueAsString
                                        );
                    }
                }

                // Draw output labels...
               
                for (var outputIndex = 1; outputIndex < item.OutputLines.Length; outputIndex++)
                {
                    var outputLine = item.OutputLines[outputIndex];
                    if (outputLine.OutputUi == null)
                        continue;

                    var outputName = outputLine.OutputUi.OutputDefinition.Name;
                    var outputDefinitionName = outputName.AddSpacesForImGuiOutput();
                    var scaledLabelWidth = item.OutputLines[outputIndex].MeasuredLabel.GetWidth(Fonts.FontNormal,
                                                                                                labelFontSize * Fonts.FontNormal.Scale,
                                                                                                outputName,
                                                                                                outputDefinitionName);

                    var visibleLineHeight = GridSizeOnScreen.Y;
                    var yCenter = pMin.Y + visibleLineHeight * outputLine.VisibleIndex + visibleLineHeight / 2 - labelFontSize / 2;
                    var outputLabelPos = new Vector2(MathF.Round(pMin.X + MagGraphItem.Width * CanvasScale - scaledLabelWidth - 8 * CanvasScale),
                                                     MathF.Round(yCenter));

                    drawList.AddText(Fonts.FontNormal,
                                     labelFontSize,
                                     outputLabelPos,
                                     labelColor.Fade(0.7f * CanvasScale.RemapAndClamp(0.3f, 0.7f, 0, 1)),
                                     outputDefinitionName);
                }
            }
        }

        if (item.Variant == MagGraphItem.Variants.Operator)
        {
            // Animation indicator
            var indicatorCount = 0;
            // The parent symbol, not Instance.Parent: that resolves the parent instance by path under a lock.
            if (item.SymbolChild?.Parent?.Animator.IsInstanceAnimated(item.Instance) == true)
            {
                DrawIndicator(drawList, UiColors.StatusAnimated, idleFadeFactor, pMin, pMax, CanvasScale, ref indicatorCount, "is animated");
            }

            // Pinned indicator. Focus mode has no output window, so the background takes its place.
            var isPinned = LayoutHandling.FocusMode
                               ? context.ProjectView.GraphImageBackground.OutputSymbolChildId == item.Instance.SymbolChildId
                               : context.Selector.IsPinned(item.Instance.SymbolChildId);
            if (isPinned)
            {
                DrawIndicator(drawList, UiColors.Selection, idleFadeFactor, pMin, pMax, CanvasScale, ref indicatorCount, "is pinned");
            }

            // Snapshot indicator — suppressed during SkillQuest play mode because every
            // solution-bearing op is snapshot-enabled by design; the indicator would just
            // be visual noise and reveal which ops the user is "supposed" to touch.
            {
                if (item.ChildUi.EnabledForSnapshots && !SkillTraining.IsInPlayMode)
                {
                    DrawIndicator(drawList, UiColors.StatusControlled, idleFadeFactor, pMin, pMax, CanvasScale, ref indicatorCount, "enabled for snapshot");
                }
            }

            // Disabled indicator
            if (item.SymbolChild.IsDisabled)
            {
                DrawUtils.DrawOverlayLine(drawList, idleFadeFactor, Vector2.Zero, Vector2.One, pMinVisible, pMaxVisible);
                DrawUtils.DrawOverlayLine(drawList, idleFadeFactor, new Vector2(1, 0), new Vector2(0, 1), pMinVisible, pMaxVisible);
            }

            // Bypass indicator
            if (item.SymbolChild.IsBypassed)
            {
                DrawUtils.DrawOverlayLine(drawList, idleFadeFactor, new Vector2(0.05f, 0.5f), new Vector2(0.4f, 0.5f), pMinVisible, pMaxVisible);
                DrawUtils.DrawOverlayLine(drawList, idleFadeFactor, new Vector2(0.6f, 0.5f), new Vector2(0.95f, 0.5f), pMinVisible, pMaxVisible);

                DrawUtils.DrawOverlayLine(drawList, idleFadeFactor, new Vector2(0.35f, 0.1f), new Vector2(0.65f, 0.9f), pMinVisible, pMaxVisible);
                DrawUtils.DrawOverlayLine(drawList, idleFadeFactor, new Vector2(0.65f, 0.1f), new Vector2(0.35f, 0.9f), pMinVisible, pMaxVisible);
            }

            if (!string.IsNullOrEmpty(item.ChildUi.Comment))
            {
                ImGui.PushID(item.Id.GetHashCode());

                var commentIconSize = new Vector2(Icons.FontSize);
                ImGui.SetCursorScreenPos(new Vector2(pMax.X, pMin.Y) + Vector2.Round(new Vector2(-5, -1) * (T3Ui.UiScaleFactor + CanvasScale)
                                                                                       + (new Vector2(15) - commentIconSize) * 0.5f));
                if (ImGui.InvisibleButton("#comment", commentIconSize))
                {
                    context.Selector.SetSelection(item.ChildUi, item.Instance);
                    context.EditCommentDialog.ShowNextFrame();
                }

                Icons.DrawIconOnLastItem(Icon.Comment, UiColors.ForegroundFull);
                if (!_context.HideHoverTooltips)
                    CustomComponents.TooltipForLastItem(UiColors.Text, item.ChildUi.Comment, null, false);

                ImGui.PopID();
            }

            // Non-Lib indicator 
            var isNonLib = !SymbolAnalysis.TryGetOperatorType(item.Instance.Symbol, out var operatorType);

            if (isNonLib)
            {
                  DrawIndicator(drawList, UiColors.StatusActivated, idleFadeFactor, pMin, pMax, CanvasScale, ref indicatorCount, "is a custom symbol");
            }

        }

        // Hide additional UI elements when custom ui-op is hovered with control
        if (isItemHovered && ImGui.GetIO().KeyCtrl && customUiResult != OpUi.CustomUiResult.None || context.ItemWithActiveCustomUi != null)
        {
            return;
        }

        if (CanvasScale < 0.5f)
            return;

        var isTabInsertionItem = GraphStates.TryGetItemForTabInsertion(context, out var tabInsertionItem) && tabInsertionItem == item;
        var tabInsertionDirection = isTabInsertionItem ? GraphStates.GetTabInsertionDirection(item) : MagGraphItem.Directions.Vertical;
        var isTabInsertingUpstream = isTabInsertionItem && GraphStates.IsTabInsertingUpstream;

        // Draw free input sockets...
        MagGraphItem.InputAnchorPoint inputAnchor = default;

        var anchorWidth = 1.5f * 2;
        var anchorHeight = 2f * 2;

        var inputAnchorCount = item.GetInputAnchorCount();
        for (var inputIndex = 0; inputIndex < inputAnchorCount; inputIndex++)
        {
            item.GetInputAnchorAtIndex(inputIndex, ref inputAnchor);

            var isMultiInput = inputAnchor.InputLine.InputUi != null && inputAnchor.InputLine.InputUi.InputDefinition.IsMultiInput;
            //var isAlreadyUsed = inputAnchor.SnappedConnectionHash != MagGraphItem.FreeAnchor;

            var type2UiProperties = TypeUiRegistry.GetPropertiesForType(inputAnchor.ConnectionType);
            var center = TransformPosition(inputAnchor.PositionOnCanvas);

            var isInputHovered =
                // Only when the canvas is the window under the cursor — otherwise the anchor
                // "hovers" through a window covering the graph and shows its tooltip on top.
                IsHovered &&
                Vector2.Distance(ImGui.GetMousePos(), center) < 7 * CanvasScale &&
                context.StateMachine.CurrentState == GraphStates.Default;

            // Previews where Ctrl+Tab would insert: the first two anchors are the first input line, above and on the left.
            var isTabInsertionAnchor = isTabInsertingUpstream
                                       && inputIndex <= 1
                                       && inputAnchor.Direction == tabInsertionDirection;

            var fillColor = isInputHovered || isTabInsertionAnchor
                                ? ColorVariations.Highlight.Apply(type2UiProperties.Color)
                                : ColorVariations.OperatorOutline.Apply(type2UiProperties.Color);
            var anchorOutlineColor = ColorVariations.OperatorOutline.Apply(type2UiProperties.Color);

            if (inputAnchor.Direction == MagGraphItem.Directions.Vertical)
            {
                
                var pp = new Vector2(center.X, pMinVisible.Y);
                if (isInputHovered || isTabInsertionAnchor)
                {
                    const float hoverOutputFactor = 1.3f;

                    drawList.AddCircleFilled(center, (3 + 2 * hoverOutputFactor) * CanvasScale - 1, fillColor, 12);
                    drawList.AddCircle(center, (3 + 2 * hoverOutputFactor) * CanvasScale, anchorOutlineColor, 12);
                    //showTriangleAnchor = false;

                    var e = MathF.Round(2 * CanvasScale);
                    drawList.AddRectFilled(center + new Vector2(-e, 0),
                                           center + new Vector2(e + 1, 1),
                                           anchorOutlineColor);

                    drawList.AddRectFilled(center + new Vector2(0, -e),
                                           center + new Vector2(1, e + 1),
                                           anchorOutlineColor);

                    // This will later be used for by DefaultState to create a connection
                    
                    var hasSnappedConnection = inputAnchor.InputLine.ConnectionIn is { IsSnapped: true };
                    if (hasSnappedConnection || !isInputHovered)
                    {
                        // Snapped connections are handled by outputs
                    }
                    else
                    {
                        _context.ActiveItem = item;
                        _context.ActiveInputDirection = inputAnchor.Direction;
                        _context.ActiveTargetInputId = inputAnchor.SlotId;
                        _context.ActiveTargetItem = item;

                        // Show tooltip with output name and type
                        if (item.Variant == MagGraphItem.Variants.Operator && !_context.HideHoverTooltips)
                        {
                            var inputLine = inputAnchor.InputLine;
                            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(5, 5));
                            ImGui.BeginTooltip();
                            ImGui.TextUnformatted(inputLine.InputUi.InputDefinition.Name);
                            var type = inputLine.InputUi.InputDefinition.ValueType;
                            var typeName = type.Name;
                            if (typeName == "Single")
                                typeName = "Float";

                            var uiProperties = TypeUiRegistry.GetPropertiesForType(type);
                            ImGui.PushStyleColor(ImGuiCol.Text, uiProperties.Color.Rgba);
                            ImGui.TextUnformatted(typeName);
                            ImGui.PopStyleColor();
                            CustomComponents.HelpText("Click or drag to add");
                            ImGui.EndTooltip();
                            ImGui.PopStyleVar();
                        }
                    }
                    
                }
                else
                {
                    drawList.AddTriangleFilled(pp + new Vector2(-anchorWidth, 0) * CanvasScale,
                                               pp + new Vector2(anchorWidth, 0) * CanvasScale,
                                               pp + new Vector2(0, anchorHeight) * CanvasScale,
                                               fillColor);
                }
            }
            else
            {
                var showTriangleAnchor = true;

                var hasSnappedConnection = inputAnchor.InputLine.ConnectionIn is { IsSnapped: true };
                var isFreeInputHovered = !hasSnappedConnection && isInputHovered;
                if (isFreeInputHovered || isTabInsertionAnchor)
                {
                    const float hoverOutputFactor = 1.3f;

                    drawList.AddCircleFilled(center, (1 + 2 * hoverOutputFactor) * CanvasScale - 1, fillColor, 12);
                    drawList.AddCircle(center, (1 + 2 * hoverOutputFactor) * CanvasScale, anchorOutlineColor, 12);
                    showTriangleAnchor = false;

                    var e = MathF.Round(2 * CanvasScale);
                    drawList.AddRectFilled(center + new Vector2(-e, 0),
                                           center + new Vector2(e + 1, 1),
                                           anchorOutlineColor);

                    drawList.AddRectFilled(center + new Vector2(0, -e),
                                           center + new Vector2(1, e + 1),
                                           anchorOutlineColor);
                }

                if (isFreeInputHovered)
                {
                    // This will later be used for by DefaultState to create a connection
                    //var contextActiveSourceOutputId = inputAnchor.SlotId;
                    // TODO: Only do this if not snapped. Otherwise output is preferred.
                    _context.ActiveTargetInputId = inputAnchor.SlotId;
                    _context.ActiveInputDirection = MagGraphItem.Directions.Horizontal;
                    _context.ActiveTargetItem = item;
                    _context.ActiveItem = item;

                    // Show tooltip with output name and type
                    if (item.Variant == MagGraphItem.Variants.Operator && !_context.HideHoverTooltips)
                    {
                        var inputLine = inputAnchor.InputLine;
                        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(5, 5));
                        ImGui.BeginTooltip();
                        ImGui.TextUnformatted(inputLine.InputUi.InputDefinition.Name);
                        var type = inputLine.InputUi.InputDefinition.ValueType;
                        var typeName = type.Name;
                        if (typeName == "Single")
                            typeName = "Float";

                        var uiProperties = TypeUiRegistry.GetPropertiesForType(type);
                        ImGui.PushStyleColor(ImGuiCol.Text, uiProperties.Color.Rgba);
                        ImGui.TextUnformatted(typeName);
                        ImGui.PopStyleColor();
                        CustomComponents.HelpText("Click or drag to add");
                        ImGui.EndTooltip();
                        ImGui.PopStyleVar();
                    }
                }

                var isPotentialConnectionEndDropTarget = _context.StateMachine.CurrentState == GraphStates.DragConnectionEnd
                                                         && _context.DraggedPrimaryOutputType == inputAnchor.ConnectionType;

                if (isMultiInput)
                {
                    var isConnected = inputAnchor.InputLine.ConnectionIn != null;
                    if (isPotentialConnectionEndDropTarget)
                    {
                        fillColor = ColorVariations.Highlight.Apply(type2UiProperties.Color);
                        DrawMultiInputIndicator(item, inputAnchor.SlotId, inputAnchor.InputLine.MultiInputIndex, drawList, inputAnchor.PositionOnCanvas,
                                                fillColor,
                                                InputSnapper.InputSnapTypes.ReplaceMultiInput);

                        if (isConnected)
                        {
                            if (inputAnchor.InputLine.MultiInputIndex == 0)
                                DrawMultiInputIndicator(item, inputAnchor.SlotId, inputAnchor.InputLine.MultiInputIndex, drawList, inputAnchor.PositionOnCanvas,
                                                        fillColor, InputSnapper.InputSnapTypes.InsertBeforeMultiInput);

                            DrawMultiInputIndicator(item, inputAnchor.SlotId, inputAnchor.InputLine.MultiInputIndex, drawList, inputAnchor.PositionOnCanvas,
                                                    fillColor, InputSnapper.InputSnapTypes.InsertAfterMultiInput);
                        }

                        showTriangleAnchor = false;
                    }
                }
                else
                {
                    // Register for input snapping...
                    if (isPotentialConnectionEndDropTarget && item != _context.ActiveItem)
                    {
                        fillColor = ColorVariations.Highlight.Apply(type2UiProperties.Color).Fade(Blink);
                        var mousePos = ImGui.GetMousePos();
                        var isHovered = new ImRect(pMin + new Vector2(4 * CanvasScale,0), pMax).Contains(mousePos);
                        var preventInsideSnapping = isHovered && hasHiddenMatchingTypes;
                        
                        if (!preventInsideSnapping)
                        {
                            InputSnapper.RegisterAsPotentialTargetInput(item, center, inputAnchor.SlotId);
                        } 
                        
                    }
                    else if (inputAnchor.InputLine.ConnectionIn != null)
                    {
                        fillColor = fillColor = ColorVariations.OperatorLabel.Apply(type2UiProperties.Color).Fade(0.1f);
                    }
                }

                if (showTriangleAnchor)
                {
                    var pp = new Vector2(pMinVisible.X - 1, center.Y);
                    drawList.AddTriangleFilled(pp + new Vector2(1, 0) + new Vector2(-0, -anchorWidth) * CanvasScale,
                                               pp + new Vector2(1, 0) + new Vector2(anchorHeight, 0) * CanvasScale,
                                               pp + new Vector2(1, 0) + new Vector2(0, anchorWidth) * CanvasScale,
                                               fillColor);
                }
            }
        }

        // Draw output sockets...

        var count = item.GetOutputAnchorCount();
        var isAnyOutputAnchorHovered = false;
        MagGraphItem.OutputAnchorPoint outputAnchor = default;
        for (var index = 0; index < count; index++)
        {
            item.GetOutputAnchorAtIndex(index, ref outputAnchor);

            var type2UiProperties = TypeUiRegistry.GetPropertiesForType(outputAnchor.ConnectionType);

            var posOnCanvas = TransformPosition(outputAnchor.PositionOnCanvas);

            Vector2 center;
            var isPotentialConnectionStartDropTarget = false;
            // ...below
            if (outputAnchor.Direction == MagGraphItem.Directions.Vertical)
            {
                center = new Vector2(posOnCanvas.X, pMaxVisible.Y);
                center += new Vector2(0, -1);
            }
            // ... on the right
            else
            {
                var hasOutputSnappedConnection = false;
                foreach (var c in item.OutputLines[outputAnchor.OutputLineIndex].ConnectionsOut)
                {
                    if (c.IsSnapped && c.Style is MagGraphConnection.ConnectionStyles.MainOutToMainInSnappedHorizontal
                            or MagGraphConnection.ConnectionStyles.MainOutToInputSnappedHorizontal)
                    {
                        hasOutputSnappedConnection = true;
                        break;
                    }
                }

                // Register for output snapping...
                isPotentialConnectionStartDropTarget = _context.StateMachine.CurrentState == GraphStates.DragConnectionBeginning
                                                       && _context.DraggedPrimaryOutputType == outputAnchor.ConnectionType
                                                       && !hasOutputSnappedConnection;
                //&& outputAnchor.SnappedConnectionHash == MagGraphItem.FreeAnchor;

                if (isPotentialConnectionStartDropTarget)
                {
                    OutputSnapper.RegisterAsPotentialTargetOutput(context, item, outputAnchor);
                }

                center = new Vector2(pMaxVisible.X, posOnCanvas.Y);
                center += new Vector2(-2, 0);
            }

            var hasSnappedConnection = false;
            
            foreach (var c in item.OutputLines[outputAnchor.OutputLineIndex].ConnectionsOut)
            {
                if (!c.IsSnapped)
                    continue;

                if (outputAnchor.Direction == MagGraphItem.Directions.Vertical &&
                    c.Style == MagGraphConnection.ConnectionStyles.MainOutToMainInSnappedVertical
                    || outputAnchor.Direction == MagGraphItem.Directions.Horizontal &&
                    c.Style == MagGraphConnection.ConnectionStyles.MainOutToMainInSnappedHorizontal)
                {
                    hasSnappedConnection = true;
                    break;
                }
            }

            var isOutputHovered =
                                  // Suppress the hover when another window covers the graph at the cursor.
                                  IsHovered
                                  && Vector2.Distance(ImGui.GetMousePos(), center) < 7 * CanvasScale
                                  && context.StateMachine.CurrentState == GraphStates.Default;
            
            // Previews where Tab would insert, which is always at the first output line.
            var isTabInsertionAnchor = isTabInsertionItem
                                       && !isTabInsertingUpstream
                                       && outputAnchor.OutputLineIndex == 0
                                       && outputAnchor.Direction == tabInsertionDirection;
            var showPlus = isOutputHovered || isTabInsertionAnchor;
            isAnyOutputAnchorHovered |= isOutputHovered;

            var anchorOutlineColor = ColorVariations.OperatorOutline.Apply(type2UiProperties.Color);

            // Additional outputs are colored like their type, so they read as belonging to it.
            var fillColor = ColorVariations.OperatorBackground.Apply(type2UiProperties.Color);
            if (showPlus)
            {
                fillColor = ColorVariations.Highlight.Apply(type2UiProperties.Color);
            }
            else if (isPotentialConnectionStartDropTarget)
            {
                fillColor = ColorVariations.ConnectionLines.Apply(type2UiProperties.Color).Fade(Blink);
            }

            var hoverOutputFactor = showPlus ? 1.3f : 1;
 
            if (!hasSnappedConnection
                || isItemHovered
                || showPlus)
            {
                var radius =  4 * hoverOutputFactor * CanvasScale;
                drawList.AddCircleFilled(center, radius - 1, fillColor, 12);
                drawList.AddCircle(center, radius, anchorOutlineColor, 12);
            }

            if (showPlus)
            {
                var e = MathF.Round(2 * CanvasScale);
                drawList.AddRectFilled(center + new Vector2(-e, 0),
                                       center + new Vector2(e + 1, 1),
                                       anchorOutlineColor);

                drawList.AddRectFilled(center + new Vector2(0, -e),
                                       center + new Vector2(1, e + 1),
                                       anchorOutlineColor);
            }

            if (isOutputHovered)
            {
                // This will later be used for by DefaultState to create a connection
                var contextActiveSourceOutputId = outputAnchor.SlotId;
                _context.ActiveSourceItem = item;
                _context.ActiveSourceOutputId = contextActiveSourceOutputId;
                _context.ActiveOutputDirection = outputAnchor.Direction;

                // Show tooltip with output name and type
                if (item.Variant == MagGraphItem.Variants.Operator
                    && !_context.HideHoverTooltips
                    && item.TryGetOutputLine(contextActiveSourceOutputId, out var outputLine))
                {
                    DrawOutputTooltip(item, outputLine.Output);
                }
            }
        }

        // Additional outputs without a row are small circles in the node's bottom-right corner. They
        // use their type's color and can be clicked and dragged like the primary output.
        if (item.Variant == MagGraphItem.Variants.Operator && item.HiddenOutputIndices.Length > 0)
        {
            var instance = item.Instance;
            var hiddenIndices = item.HiddenOutputIndices;
            var hiddenCount = hiddenIndices.Length;

            var hoveredHiddenIndex = -1;
            if (instance != null
                && !isAnyOutputAnchorHovered
                && IsHovered
                && context.StateMachine.CurrentState == GraphStates.Default)
            {
                var mousePos = ImGui.GetMousePos();
                var hoveredDistance = float.MaxValue;
                for (var hiddenIndex = 0; hiddenIndex < hiddenCount; hiddenIndex++)
                {
                    var outputIndex = hiddenIndices[hiddenIndex];
                    if (outputIndex >= instance.Outputs.Count)
                        continue;

                    var markerCenter = GetAdditionalOutputMarkerPosition(pMin, pMax, CanvasScale, hiddenIndex);
                    var distance = Vector2.Distance(mousePos, markerCenter);
                    if (distance > 6 * CanvasScale || distance >= hoveredDistance)
                        continue;

                    hoveredDistance = distance;
                    hoveredHiddenIndex = hiddenIndex;
                }
            }

            for (var hiddenIndex = 0; hiddenIndex < hiddenCount; hiddenIndex++)
            {
                var outputIndex = hiddenIndices[hiddenIndex];
                if (instance == null || outputIndex >= instance.Outputs.Count)
                    continue;

                var output = instance.Outputs[outputIndex];
                var typeProperties = TypeUiRegistry.GetPropertiesForType(output.ValueType);
                var markerCenter = GetAdditionalOutputMarkerPosition(pMin, pMax, CanvasScale, hiddenIndex);

                var fillColor = hiddenIndex == hoveredHiddenIndex
                                    ? ColorVariations.Highlight.Apply(typeProperties.Color)
                                    : ColorVariations.OperatorBackgroundHover.Apply(typeProperties.Color);
                var outlineColor = ColorVariations.OperatorOutline.Apply(typeProperties.Color);

                var markerRadius = AdditionalOutputMarkerRadius * CanvasScale * (hiddenIndex == hoveredHiddenIndex ? 1.4f : 1);

                drawList.AddCircleFilled(markerCenter, markerRadius, fillColor, 12);
                drawList.AddCircle(markerCenter, markerRadius, outlineColor, 12);
            }

            if (hoveredHiddenIndex >= 0 && instance != null)
            {
                var output = instance.Outputs[hiddenIndices[hoveredHiddenIndex]];
                var markerCenter = GetAdditionalOutputMarkerPosition(pMin, pMax, CanvasScale, hoveredHiddenIndex);

                _context.ActiveSourceItem = item;
                _context.ActiveSourceOutputId = output.Id;

                // Clicking inserts the new operator to the right, so it snaps to the source once added.
                _context.ActiveOutputDirection = MagGraphItem.Directions.Horizontal;

                var plusColor = ColorVariations.OperatorOutline.Apply(TypeUiRegistry.GetPropertiesForType(output.ValueType).Color);
                var e = MathF.Round(1.5f * CanvasScale);
                drawList.AddRectFilled(markerCenter + new Vector2(-e, 0),
                                       markerCenter + new Vector2(e + 1, 1),
                                       plusColor);

                drawList.AddRectFilled(markerCenter + new Vector2(0, -e),
                                       markerCenter + new Vector2(1, e + 1),
                                       plusColor);

                if (!_context.HideHoverTooltips)
                    DrawOutputTooltip(item, output);
            }
        }

        if (item.Variant == MagGraphItem.Variants.Operator)
        {
            var instance = item.Instance;

            if (TryGetNodeStatus(instance, out var statusLevel, out var statusMessage, out var badgeAlpha, out var isProblemInside))
            {
                ImGui.PushID(item.Id.GetHashCode());
                ImGui.SetCursorScreenPos(pMinVisible + new Vector2(8, -5) * T3Ui.UiScaleFactor);
                ImGui.InvisibleButton("#warning", new Vector2(Icons.FontSize));
                var color = GetStatusColor(statusLevel);
                var icon = statusLevel == IStatusProvider.StatusLevel.Tip ? Icon.Tip : Icon.Warning;
                Icons.DrawIconOnLastItem(icon, color.Fade(badgeAlpha));
                if (ImGui.IsItemHovered() && !_context.HideHoverTooltips)
                {
                    // Status colors are too dark to read on the default tooltip background
                    ImGui.PushStyleColor(ImGuiCol.PopupBg, UiColors.BackgroundFull.Rgba);
                    if (isProblemInside)
                    {
                        CustomComponents.TooltipForLastItem(color, $"{statusLevel} inside", DescribeProblemInside(instance), false);
                    }
                    else
                    {
                        CustomComponents.TooltipForLastItem(color, statusLevel.ToString(), statusMessage, false);
                    }
                    ImGui.PopStyleColor();
                }
                ImGui.PopID();
                
            }

            // Progress bar for long-running background computations (e.g. async geometry ops)
            if (instance is IProgressProvider progressProvider && progressProvider.TryGetProgress(out var progress))
            {
                var barHeight = MathF.Max(2 * T3Ui.UiScaleFactor, 3 * CanvasScale);
                var barMin = new Vector2(pMinVisible.X, pMaxVisible.Y - barHeight);
                drawList.AddRectFilled(barMin, pMaxVisible, UiColors.BackgroundFull.Fade(0.6f));
                drawList.AddRectFilled(barMin,
                                       new Vector2(pMinVisible.X + (pMaxVisible.X - pMinVisible.X) * progress.Clamp(0f, 1f),
                                                   pMaxVisible.Y),
                                       UiColors.StatusAnimated);
            }

            if (UserSettings.Config.ShowOperatorStats)
            {
                ImGui.PushID(item.Id.GetHashCode());

                var s = item.Size.Y * 0.15f * CanvasScale;
                ImGui.SetCursorScreenPos(pMinVisible + new Vector2(s, pMaxVisible.Y - pMinVisible.Y - s));
                ImGui.InvisibleButton("#status", new Vector2(s, s));
                Icons.DrawIconOnLastItem(Icon.HelpOutline, Color.White with {A = 0.1f});

                if (!_context.HideHoverTooltips && ImGui.BeginItemTooltip())
                {
                    DrawInstanceStatus(instance);
                    ImGui.EndTooltip();
                }

                ImGui.PopID();
            }
        }

        return;
        static void DrawInstanceStatus(Instance instance)
        {
            var status = instance.Status;
            var id = Symbol.Child.HashCodeOf(instance.InstancePath);
            ImGui.BeginDisabled();
            DrawFlags(status, id);
           /* instance.Children.GetExistingCounts(out var cound, out var existingCount, out var childFlags, out var nestedCount, out var nestedExistingCount, out var nestedFlags);
            ImGui.TextUnformatted($"My Children: {existingCount}/{cound}, Nested Children: {nestedExistingCount}/{nestedCount}");
            DrawFlags(nestedFlags, id + 1);
            */
            ImGui.EndDisabled();
            return;
            
            static void DrawFlags(Instance.InstanceStatus status, int id)
            {
                var isInitialized = (status & Instance.InstanceStatus.Initialized) == Instance.InstanceStatus.Initialized;
                ImGui.Checkbox($"Initialized ##initflag{id}" , ref isInitialized);
            
                var isActive = (status & Instance.InstanceStatus.Active) == Instance.InstanceStatus.Active;
                ImGui.Checkbox($"Active ##activeflag{id}", ref isActive);
            
                var isBypassed = (status & Instance.InstanceStatus.Bypassed) == Instance.InstanceStatus.Bypassed;
                ImGui.Checkbox($"Bypassed ##bypassflag{id}", ref isBypassed);
            
                var isConnectedInternally = (status & Instance.InstanceStatus.ConnectedInternally) == Instance.InstanceStatus.ConnectedInternally;
                ImGui.Checkbox($"ConnectedInternally ##connectedflag{id}", ref isConnectedInternally);
            
                var isDisposed = (status & Instance.InstanceStatus.Disposed) == Instance.InstanceStatus.Disposed;
                ImGui.Checkbox($"Disposed ##disposedflag{id}", ref isDisposed);
            
                var isResourceFoldersDirty = (status & Instance.InstanceStatus.ResourceFoldersDirty) == Instance.InstanceStatus.ResourceFoldersDirty;
                ImGui.Checkbox($"ResourceFoldersDirty ##resourcedirtyflag{id}", ref isResourceFoldersDirty);
            }
        }
    }



    /// <summary>
    /// Positions a small circle for an output without a row. The circles are laid out in a row in the
    /// node's bottom-right corner, with a constant gap, and stay inside its outline.
    /// </summary>
    private static Vector2 GetAdditionalOutputMarkerPosition(Vector2 nodeMin, Vector2 nodeMax, float canvasScale, int index)
    {
        var radius = AdditionalOutputMarkerRadius * canvasScale;
        var spacing = AdditionalOutputMarkerSpacing * canvasScale;

        // The drawn node background is inset from the logical node rect; these margins keep the
        // circles inside it while matching positions between drawing and drag previews.
        var marginX = radius + 3 * canvasScale;
        var marginY = radius + 5 * canvasScale;

        var x = nodeMax.X - marginX - index * spacing;
        x = MathF.Max(x, nodeMin.X + marginX);
        var y = nodeMax.Y - marginY;
        return new Vector2(x, y);
    }

    /// <summary>
    /// Screen position of the circle for an output without a row, so drag previews can start there.
    /// </summary>
    private bool TryGetAdditionalOutputMarkerPosition(MagGraphItem item, ISlot output, out Vector2 positionOnScreen)
    {
        positionOnScreen = default;
        var hiddenIndices = item.HiddenOutputIndices;
        if (hiddenIndices.Length == 0)
            return false;

        var instance = item.Instance;
        if (instance == null)
            return false;

        var hiddenIndex = -1;
        for (var i = 0; i < hiddenIndices.Length; i++)
        {
            var outputIndex = hiddenIndices[i];
            if (outputIndex >= instance.Outputs.Count)
                continue;

            if (instance.Outputs[outputIndex].Id != output.Id)
                continue;

            hiddenIndex = i;
            break;
        }

        if (hiddenIndex < 0)
            return false;

        var nodeMin = TransformPosition(item.DampedPosOnCanvas);
        var nodeMax = TransformPosition(item.DampedPosOnCanvas + item.Size);
        positionOnScreen = GetAdditionalOutputMarkerPosition(nodeMin, nodeMax, CanvasScale, hiddenIndex);
        return true;
    }

    /// <summary>
    /// Screen position of the circle of an additional output, whether it currently has a row or not.
    /// </summary>
    private bool TryGetAdditionalOutputAnchorPosition(MagGraphItem item, MagGraphItem.OutputLine outputLine, out Vector2 positionOnScreen)
    {
        if (TryGetAdditionalOutputMarkerPosition(item, outputLine.Output, out positionOnScreen))
            return true;

        var posOnCanvas = item.DampedPosOnCanvas + new Vector2(MagGraphItem.Width, (0.5f + outputLine.VisibleIndex) * MagGraphItem.LineHeight);
        positionOnScreen = TransformPosition(posOnCanvas) + new Vector2(-2 * CanvasScale, 0);
        return true;
    }

    private static void DrawOutputTooltip(MagGraphItem item, ISlot output)
    {
        IOutputUi? outputUi = null;
        item.SymbolUi?.OutputUis.TryGetValue(output.Id, out outputUi);
        if (outputUi == null)
            return;

        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(5, 5));
        ImGui.BeginTooltip();
        ImGui.TextUnformatted(outputUi.OutputDefinition.Name);
        var type = outputUi.OutputDefinition.ValueType;
        var typeName = type.Name;
        if (typeName == "Single")
            typeName = "Float";

        var uiProperties = TypeUiRegistry.GetPropertiesForType(type);
        ImGui.PushStyleColor(ImGuiCol.Text, uiProperties.Color.Rgba);
        ImGui.TextUnformatted(typeName);
        ImGui.PopStyleColor();
        if (output.DirtyFlag.Trigger != DirtyFlagTrigger.None)
        {
            if (output.DirtyFlag.Trigger != DirtyFlagTrigger.Animated)
            {
                ImGui.TextUnformatted("(Cache invalidating)");
            }
            else if (output.DirtyFlag.Trigger != DirtyFlagTrigger.Always)
            {
                ImGui.TextUnformatted("(always evaluated)");
            }
        }

        ToolTipContentDrawer.DrawForOutput(output, out _);
        ImGui.EndTooltip();
        ImGui.PopStyleVar();
    }

    private void DrawMissingInputIndicator(ImDrawListPtr drawList, MagGraphItem item, Vector2 pMin, MagGraphItem.InputLine inputLine)
    {
        var s = GridSizeOnScreen.Y;
        var c = pMin + new Vector2(-s * 0.2f, s * 0.5f);
        var s2 = s * 0.4f;
        var typeColor = TypeUiRegistry.GetPropertiesForType(inputLine.Type).Color;
        drawList.AddTriangleFilled(c + new Vector2(0.2f, 0) * s2,
                                   c + new Vector2(-0.2f, -0.2f) * s2,
                                   c + new Vector2(-0.2f, 0.2f) * s2,
                                   ColorVariations.Highlight.Apply(typeColor));

        ImGui.SetCursorScreenPos(c - Vector2.One * s2 / 2);
        ImGui.PushID(item.Id.GetHashCode());
        // Multi-input rows share the same input definition, so the index is needed for a unique ID
        ImGui.PushID(inputLine.InputUi.InputDefinition.Id.GetHashCode() + inputLine.MultiInputIndex);
        ImGui.InvisibleButton("##missingInput", new Vector2(s2, s2));
        if (ImGui.IsItemHovered() && !_context.HideHoverTooltips)
        {
            CustomComponents.TooltipForLastItem("Requires " + inputLine.InputUi.InputDefinition.Name);
        }
        ImGui.PopID();
        ImGui.PopID();
    }

    private void DrawMultiInputIndicator(MagGraphItem item, Guid slotId, int multiInputIndex, ImDrawListPtr drawList, Vector2 inputPosOnCanvas, Color color,
                                         InputSnapper.InputSnapTypes snapType)
    {
        var verticalOffset = snapType switch
                                 {
                                     InputSnapper.InputSnapTypes.Normal                 => 0,
                                     InputSnapper.InputSnapTypes.InsertBeforeMultiInput => -1f,
                                     InputSnapper.InputSnapTypes.ReplaceMultiInput      => 0,
                                     InputSnapper.InputSnapTypes.InsertAfterMultiInput  => +1f,
                                     _                                                  => 0f
                                 };

        var padding = MagGraphItem.GridSize.Y * 0.15f;
        var snapPosOnCanvas = inputPosOnCanvas
                              + new Vector2(padding, MagGraphItem.LineHeight * 0.5f * verticalOffset);

        snapPosOnCanvas.Y = snapPosOnCanvas.Y.Clamp(item.PosOnCanvas.Y + padding, item.PosOnCanvas.Y + item.Size.Y - padding);

        if (snapType != InputSnapper.InputSnapTypes.ReplaceMultiInput)
            drawList.AddCircleFilled(TransformPosition(snapPosOnCanvas), 2 * CanvasScale, color.Fade(0.5f + 0.5f * Blink), 8);

        var pOnScreen = TransformPosition(snapPosOnCanvas);
        InputSnapper.RegisterAsPotentialTargetInput(item, pOnScreen, slotId, snapType, multiInputIndex);
    }

    private void DrawIndicator(ImDrawListPtr drawList, Color color, float opacity, Vector2 areaMin, Vector2 areaMax, float canvasScale,
                               ref int indicatorCount, string tooltip=null)
    {
        const int s = 4;
        var dx = (s + 1) * indicatorCount;

        var pMin = new Vector2(s + dx,
                               s) * canvasScale + areaMin;

        var pMax = pMin + new Vector2(4, 3) * canvasScale;

        drawList.AddRectFilled(pMin, pMax, color.Fade(opacity));
        
        drawList.AddRect(pMin - Vector2.One,
                         pMax + Vector2.One,
                         UiColors.WindowBackground.Fade(0.4f * opacity));
        if (!string.IsNullOrEmpty(tooltip)&&canvasScale>2.0f)
        {
            var mousePos = ImGui.GetMousePos();
            var area= new ImRect(pMin, pMax);
            if (IsHovered && !_context.HideHoverTooltips && area.Contains(mousePos))
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(tooltip);
                ImGui.EndTooltip();
            }
        }
        
        indicatorCount++;
    }
    

    private bool TryDrawTexturePreview(MagGraphItem item, Vector2 itemMin, Vector2 itemMax, ImDrawListPtr drawList, Color typeColor)
    {
        if (item.Variant != MagGraphItem.Variants.Operator)
            return false;

        var instance = item.Instance;
        if (instance == null || instance.Outputs.Count == 0)
            return false;

        var firstOutput = instance.Outputs[0];
        if (firstOutput is not Slot<Texture2D> textureSlot)
            return false;

        ShaderResourceView previewTextureView;
        float aspect = 1;
        
        var texture = textureSlot.Value;
        var uvMin = Vector2.Zero;
        var uvMax = Vector2.One;
        
        if (texture != null && !texture.IsDisposed)
        {
            previewTextureView = SrvManager.GetSrvForTexture(texture);
            aspect = (float)texture.Description.Width / texture.Description.Height;
        }
        else
        {
            var thumbnail = ThumbnailManager.GetThumbnail(instance.Symbol.Id, instance.Symbol.SymbolPackage, ThumbnailManager.Categories.PackageMeta);
            if(!thumbnail.IsReady)
                return false;

            previewTextureView = ThumbnailManager.AtlasSrv;
            uvMin = thumbnail.UvMin;
            uvMax = thumbnail.UvMax;
            aspect = 4 / 3.0f;
        }
        
        var unitScreenHeight = (MagGraphItem.GridSize.Y - 5) * CanvasScale;
        var previewSize = new Vector2(unitScreenHeight * aspect, unitScreenHeight);

        var maxAspect = 1.6f;
        if (previewSize.X > unitScreenHeight * maxAspect)
        {
            previewSize *= unitScreenHeight / (previewSize.X) * maxAspect;
        }

        var min = new Vector2(itemMax.X - previewSize.X - 2 * CanvasScale,
                              itemMin.Y
                              + (unitScreenHeight - previewSize.Y) / 2
                              + 1 * CanvasScale);

        if (previewTextureView == null)
            return false;

        drawList.AddImage((IntPtr)previewTextureView.ImGuiTextureId, min,
                          min + previewSize,
                          uvMin,
                          uvMax,
                          Color.White);
        if (CanvasScale > 0.5f)
        {
            drawList.AddRect(min - Vector2.One * 0.5f * CanvasScale,
                             min + previewSize + Vector2.One * 0.5f * CanvasScale,
                             ColorVariations.ConnectionLines.Apply(typeColor),
                             2 * CanvasScale,
                             ImDrawFlags.RoundCornersAll,
                             1 * CanvasScale);
        }

        return true;
    }

    /// <summary>
    /// What the node's status badge shows: Skill Quest feedback first, then the op's own <see cref="IStatusProvider"/>,
    /// then problems pushed through <see cref="OperatorDiagnostics"/> by the op itself or by any op nested inside it.
    /// </summary>
    private static bool TryGetNodeStatus(Instance instance, out IStatusProvider.StatusLevel statusLevel, out string? statusMessage,
                                         out float badgeAlpha, out bool isProblemInside)
    {
        statusLevel = IStatusProvider.StatusLevel.Undefined;
        statusMessage = null;
        badgeAlpha = 1f;
        isProblemInside = false;

        var feedback = SkillTraining.ActiveLevelFeedback;
        if (feedback != null && feedback.TryGetOpStatus(instance.SymbolChildId, out var feedbackLevel, out var feedbackMessage))
        {
            statusLevel = feedbackLevel;
            statusMessage = feedbackMessage;
            badgeAlpha = feedback.GetOpHintAlpha(instance.SymbolChildId, feedbackLevel);
        }
        else
        {
            if (instance is IStatusProvider statusProvider)
            {
                statusLevel = statusProvider.GetStatusLevel();
                statusMessage = statusProvider.GetStatusMessage();
            }

            if (statusLevel is IStatusProvider.StatusLevel.Undefined or IStatusProvider.StatusLevel.Success)
            {
                if (OperatorDiagnostics.TryGetOwnProblem(instance, out var ownProblem))
                {
                    statusLevel = ToStatusLevel(ownProblem!.Statuses);
                    statusMessage = ownProblem.Message;
                }
                else if (OperatorDiagnostics.GetStatusInside(instance) is var statusInside
                         && statusInside >= OperatorDiagnostics.Statuses.HasWarning)
                {
                    statusLevel = ToStatusLevel(statusInside);
                    isProblemInside = true;
                }
            }
        }

        return statusLevel is not (IStatusProvider.StatusLevel.Undefined or IStatusProvider.StatusLevel.Success)
               && badgeAlpha > 0f;
    }

    private static Color GetStatusColor(IStatusProvider.StatusLevel statusLevel)
    {
        return statusLevel switch
                   {
                       IStatusProvider.StatusLevel.Tip     => UiColors.StatusActivated,
                       IStatusProvider.StatusLevel.Notice  => UiColors.StatusAttention,
                       IStatusProvider.StatusLevel.Warning => UiColors.StatusWarning,
                       _                                   => UiColors.StatusError
                   };
    }

    private static IStatusProvider.StatusLevel ToStatusLevel(OperatorDiagnostics.Statuses status)
    {
        return status == OperatorDiagnostics.Statuses.HasError
                   ? IStatusProvider.StatusLevel.Error
                   : IStatusProvider.StatusLevel.Warning;
    }

    /** The nested op names leading to the most severe problem inside, followed by its message. */
    private static string? DescribeProblemInside(Instance instance)
    {
        if (!OperatorDiagnostics.TryGetProblemInside(instance, out var problem))
            return null;

        var description = new StringBuilder();
        var current = instance;
        for (var depth = instance.InstancePath.Count; depth < problem!.IdPath.Count; depth++)
        {
            if (!current.Children.TryGetChildInstance(problem.IdPath[depth], out var child, allowCreate: false))
                break;

            if (description.Length > 0)
                description.Append(" / ");

            description.Append(child.Symbol.Name);
            current = child;
        }

        description.Append(":\n").Append(problem.Message);
        return description.ToString();
    }

    /** An op's own problem gets the full marker; one inside only hints that the cause is further down. */
    private const float ProblemInsideMarkerAlpha = 0.5f;

    /** Gap an input value needs beside its parameter name; below it the value moves to a second line. */
    private const float MinLabelValueGap = 4;

    /** Input names smaller than this fraction of the label size get hard to read, so they are cut instead. */
    private const float MinInputLabelShrinkFactor = 0.8f;

    /// <summary>Share of the first row's height given to the smart title line.</summary>
    private const float SmartTitleHeightRatio = 0.4f;

    /** Canvas zoom above which operator names and smart titles switch to the next larger font. */
    private const float LargeLabelFontMinZoom = 2.5f;

    /** Canvas zoom range over which the smart title fades in, after the operator name is fully readable. */
    private const float SmartTitleFadeInStartZoom = 0.8f;
    private const float SmartTitleFadeInEndZoom = 1f;

    /// <summary>
    /// The font's size without the user's UI scale setting, but still with the display scale. Node and section geometry
    /// ignores that setting, so text drawn inside them must ignore it too, or labels, smart titles and inputs lose their
    /// proportions.
    /// </summary>
    private static float GetGraphFontSize(ImFontPtr font)
    {
        return font.FontSize / UserSettings.Config.UiScaleFactor;
    }

    /** <see cref="T3Ui.UiScaleFactor"/> without the user's UI scale setting: the display and platform scale only. */
    private static float GraphTextLayoutScale => T3Ui.UiScaleFactor / UserSettings.Config.UiScaleFactor;

    /// <summary>Draws the smart title, cut with an ellipsis where it doesn't fit the node.</summary>
    private static void DrawSmartTitle(ImDrawListPtr drawList, MagGraphItem item, string text, ImFontPtr font, float fontSize,
                                       Vector2 pos, float maxWidth, Color color)
    {
        var width = item.MeasuredSmartTitle.GetWidth(font, fontSize, text, text);
        if (width <= maxWidth)
        {
            drawList.AddText(font, fontSize, pos, color, text);
            return;
        }

        var fittedWidth = item.MeasuredSmartTitle.GetFittingLength(font, fontSize, maxWidth, text, LabelCutSuffix, out var fittedLength);
        drawList.AddText(font, fontSize, pos, color, text.AsSpan(0, fittedLength));
        drawList.AddText(font, fontSize, pos + new Vector2(fittedWidth, 0), color, LabelCutSuffix);
    }

    private const string LabelCutSuffix = "…";

    /** Radius of the circles for outputs without a row, in canvas units. */
    private const float AdditionalOutputMarkerRadius = 2.5f;

    /** Center-to-center distance of those circles, in canvas units. */
    private const float AdditionalOutputMarkerSpacing = 9;

    private static Guid _hoveredForInputPickingId;
    private static float _hoverPickingProgress;

    private static readonly Vector2[] _inputIndicatorPoints = new Vector2[5];
}

internal static class CircleInBoxHelper
{
    public static void DrawClippedCircle(Vector2 pMin, Vector2 pMax, Vector2 center, float radius, Color color, ImDrawListPtr drawList)
    {
        if (!new ImRect(pMin, pMax).Contains(center))
            return;

        // Bottom right quadrant (0 to π/2)
        {
            var dx = pMax.X - center.X;
            var start = dx < 0 ? MathF.PI / 2
                        : dx < radius ? MathF.Acos(dx / radius) : 0;

            var dy = pMax.Y - center.Y;
            var end = dy < 0 ? 0
                      : dy < radius ? MathF.PI / 2 - MathF.Acos(dy / radius) : MathF.PI / 2;

            if (start < end)
            {
                drawList.PathArcTo(center, radius, start, end);
            }
            else
            {
                drawList.PathLineTo(new Vector2(pMax.X, center.Y));
                drawList.PathLineTo(pMax);
            }
        }

        // Bottom left quadrant (π/2 to π)
        {
            var dy = pMax.Y - center.Y;
            var start = dy < 0
                            ? MathF.PI / 2
                            : dy < radius
                                ? MathF.PI / 2 + MathF.Acos(dy / radius)
                                : MathF.PI / 1.95f;

            var dx = center.X - pMin.X;
            var end = dx < 0
                          ? MathF.PI
                          : dx < radius
                              ? MathF.PI - MathF.Acos(dx / radius)
                              : MathF.PI * 0.95f;

            if (start < end)
            {
                drawList.PathArcTo(center, radius, start, end);
            }
            else
            {
                drawList.PathLineTo(new Vector2(pMin.X, pMax.Y));
            }
        }

        // Top left quadrant (π to 3π/2)
        {
            var dx = center.X - pMin.X;
            var start = dx < 0 ? MathF.PI
                        : dx < radius ? MathF.PI + MathF.Acos(dx / radius) : MathF.PI;

            var dy = center.Y - pMin.Y;
            var end = dy < 0
                          ? MathF.PI * 1.1f
                          : dy < radius
                              ? 3 * MathF.PI / 2 - MathF.Acos(dy / radius)
                              : 2.95f * MathF.PI / 2;

            if (start < end)
            {
                drawList.PathArcTo(center, radius, start, end);
            }
            else
            {
                drawList.PathLineTo(pMin);
            }
        }

        // Top right quadrant (3π/2 to 2π)
        {
            var dy = center.Y - pMin.Y;
            var start = dy < 0
                            ? 3 * MathF.PI / 2
                            : dy < radius
                                ? 3 * MathF.PI / 2 + MathF.Acos(dy / radius)
                                : 3 * MathF.PI / 2;

            var dx = pMax.X - center.X;
            var end = dx < 0
                          ? 2 * MathF.PI
                          : dx < radius
                              ? 2 * MathF.PI - MathF.Acos(dx / radius)
                              : 2 * MathF.PI;

            if (start < end)
            {
                drawList.PathArcTo(center, radius, start, end);
            }
            else
            {
                drawList.PathLineTo(new Vector2(pMax.X, pMin.Y));
                drawList.PathLineTo(new Vector2(pMax.X, center.Y));
            }
        }

        //drawList.PathStroke(color, ImDrawFlags.Closed , 2);
        drawList.PathFillConvex(color);
    }
}