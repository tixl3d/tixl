#nullable enable
using System.Runtime.InteropServices;
using ImGuiNET;
using T3.Core.DataTypes;
using T3.Core.Operator;
using T3.Core.Operator.Slots;
using T3.Core.Resource;
using T3.Core.Stats;
using T3.Core.SystemUi;
using T3.Core.Utils;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.UiModel;
using T3.Editor.UiModel.InputsAndTypes;
using T3.Editor.UiModel.ProjectHandling;
using T3.Editor.UiModel.Selection;
using Color = T3.Core.DataTypes.Vector.Color;

namespace T3.Editor.Gui.Interaction;

[HelpUiID("ColorEditor")]
internal static class ColorEditPopup
{
    /// <summary>
    /// A screen rect the popup opens beside instead of below its swatch, so it doesn't cover a larger editor
    /// the swatch is part of. Set it around the drawing of that editor and reset it to null afterwards.
    /// </summary>
    public static ImRect? OpenBesideRect;

    public static InputEditStateFlags DrawPopup(ref Vector4 color, Vector4 previousColor)
    {
        var composition = ProjectView.Focused?.CompositionInstance;

        var edited = InputEditStateFlags.Nothing;
        var cColor = new Color(color);
        var popupSize = new Vector2(257, 356) * T3Ui.UiScaleFactor;
        ImGui.SetNextWindowSize(popupSize);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        var dontCloseIfColorPicking = ImGui.GetIO().KeyAlt ? ImGuiWindowFlags.Modal : ImGuiWindowFlags.None;

        var id = ImGui.GetID("colorPicker");

        // Track if popup was open in the previous frame
        _ = ImGui.IsPopupOpen(PopupId);

        if (ImGui.BeginPopup(PopupId, dontCloseIfColorPicking))
        {
            if (_openedId != id && OpenBesideRect is { } besideRect)
                ImGui.SetWindowPos(GetPositionBeside(besideRect, popupSize));

            if (_openedId != id || _needsUsedColorRefresh)
            {
                _openedId = id;
                _needsUsedColorRefresh = false;
                ColorUsage.CollectUsedColors(composition);
            }

            var drawList = ImGui.GetForegroundDrawList();
            DrawDragHandle(drawList);
            ImGui.ColorConvertRGBtoHSV(color.X, color.Y, color.Z, out var hNormalized, out var linearSaturation, out var v);

            var compareColor = _isHoveringColor ? _hoveredColor : (Color)previousColor;
            _dampedCompareColor = Vector4.Max(Vector4.Lerp(_dampedCompareColor, compareColor, MathUtils.BlendForFrame(0.2f, FrameTiming.VisualDeltaSec)),
                                              Vector4.Zero);
            edited = DrawCircleAndSliders(ref cColor, _dampedCompareColor, ref hNormalized, ref linearSaturation, v, drawList);
            edited |= PickColor(ref cColor);
            edited |= DrawColorInputs(ref cColor, hNormalized, linearSaturation, v);
            edited |= DrawUsedColors(ref cColor);

            if (edited == InputEditStateFlags.ModifiedAndFinished)
                _needsUsedColorRefresh = true;

            // Escape in a text field only cancels that edit.
            if (ImGui.IsKeyPressed(ImGuiKey.Escape, false) && !ImGui.GetIO().WantTextInput)
                ImGui.CloseCurrentPopup();

            ImGui.EndPopup();
        }
        else
        {
            if (_openedId == id)
            {
                // Check if brightness is at minimum threshold and snap to true black
                if (Math.Abs(cColor.V - float.Epsilon) < 0.0001f)
                {
                    cColor = new Color(0, 0, 0, cColor.A);
                    edited = InputEditStateFlags.ModifiedAndFinished;
                }

                _openedId = 0;
            }
        }

        color = cColor.Rgba;
        ImGui.PopStyleVar();
        return edited;
    }

    /** Right of the rect, or left of it where the display is too narrow, top-aligned and kept on the display. */
    private static Vector2 GetPositionBeside(ImRect rect, Vector2 popupSize)
    {
        var gap = 4 * T3Ui.UiScaleFactor;
        var displaySize = ImGui.GetIO().DisplaySize;
        var x = rect.Max.X + gap + popupSize.X <= displaySize.X
                    ? rect.Max.X + gap
                    : rect.Min.X - gap - popupSize.X;
        var y = MathF.Min(rect.Min.Y, displaySize.Y - popupSize.Y);
        return new Vector2(MathF.Max(x, 0), MathF.Max(y, 0)).Floor();
    }

    /** Popups open at the mouse and can end up covering what is being colored, so the grip lets users move it aside. */
    private static void DrawDragHandle(ImDrawListPtr drawList)
    {
        var scale = T3Ui.UiScaleFactor;
        var handlePos = (ImGui.GetWindowPos() + new Vector2(6, 6) * scale).Floor();
        var handleSize = new Vector2(Icons.FontSize);

        ImGui.SetCursorScreenPos(handlePos);
        ImGui.InvisibleButton("##moveColorPopup", handleSize);
        var isHovered = ImGui.IsItemHovered();
        var isActive = ImGui.IsItemActive();
        if (isHovered || isActive)
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);

        if (isActive)
            ImGui.SetWindowPos(ImGui.GetWindowPos() + ImGui.GetIO().MouseDelta);

        var gripColor = isHovered || isActive ? UiColors.Text : UiColors.TextMuted.Fade(0.5f);
        Icons.DrawIconAtScreenPosition(Icon.DragIndicator, handlePos, drawList, gripColor);
    }

    private static InputEditStateFlags PickColor(ref Color cColor)
    {
        var edited = InputEditStateFlags.Nothing;

        // Pick colors
        var altKeyPressed = ImGui.GetIO().KeyAlt;
        if (!altKeyPressed)
            return edited;
            
        var pickedColor = GetColorAtMousePosition();
        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
        {
            edited |= InputEditStateFlags.ModifiedAndFinished;
            cColor = pickedColor;
        }

        var dl = ImGui.GetForegroundDrawList();
        var pos = ImGui.GetMousePos();

        pos += Vector2.One * 25;
        dl.AddRectFilled(pos, pos + new Vector2(80, 38), UiColors.BackgroundFull);
        ImGui.PushFont(Fonts.FontSmall);
        dl.AddText(pos + new Vector2(15, 2 + 0), UiColors.ForegroundFull, $"{pickedColor.R:0.000}");
        dl.AddText(pos + new Vector2(15, 2 + 10), UiColors.ForegroundFull, $"{pickedColor.G:0.000}");
        dl.AddText(pos + new Vector2(15, 2 + 20), UiColors.ForegroundFull, $"{pickedColor.B:0.000}");
            
        dl.AddText(pos + new Vector2(55, 2 + 0), UiColors.ForegroundFull, $"{(pickedColor.R * 255):0}");
        dl.AddText(pos + new Vector2(55, 2 + 10), UiColors.ForegroundFull, $"{(pickedColor.G * 255):0}");
        dl.AddText(pos + new Vector2(55, 2 + 20), UiColors.ForegroundFull, $"{(pickedColor.B * 255):0}");
            
        var swatchSize = new Vector2(3, 32) * T3Ui.UiScaleFactor;
        var swatchPos = pos + new Vector2(3, 3) * T3Ui.UiScaleFactor;
        dl.AddRectFilled(swatchPos, swatchPos+ swatchSize, pickedColor );
        ImGui.PopFont();

        return edited;
    }

    private static Vector4 _dampedCompareColor;

    /** How far a drag has to be pulled past the top of the brightness bar before values above 1.0 become editable. */
    internal const float HdrUnlockDistance = 60;

    internal const float MaxHdrValue = 1000;

    /** Set once the current brightness drag started on an HDR value or was pulled past the unlock distance. */
    private static bool _isHdrUnlocked;

    private static InputEditStateFlags DrawCircleAndSliders(ref Color cColor, Vector4 compareColor, ref float hNormalized, ref float linearSaturation,
                                                        float v,
                                                        ImDrawListPtr drawList)
    {
        const float saturationWarp = 1.5f;

        ImGui.ColorConvertRGBtoHSV(compareColor.X, compareColor.Y, compareColor.Z, out var compareHueNormalized, out var compareSaturation,
                                   out var compareValue);

        var edited = InputEditStateFlags.Nothing;

        var wheelRadius = 215f * T3Ui.UiScaleFactor;
        var windowPos = ImGui.GetWindowPos() + new Vector2(10, 10) * T3Ui.UiScaleFactor;
        var size = new Vector2(wheelRadius, wheelRadius);
        var clampedV = v.Clamp(0, 1);

        var colorEdgeWidth = 3 * T3Ui.UiScaleFactor;
        drawList.AddImage((IntPtr)SharedResources.ColorPickerImageSrv.ImGuiTextureId, windowPos - Vector2.One * colorEdgeWidth,
                          windowPos + size + Vector2.One * colorEdgeWidth);
        drawList.AddImage((IntPtr)SharedResources.ColorPickerImageSrv.ImGuiTextureId, windowPos, windowPos + size, Vector2.Zero, Vector2.One,
                          new Color(clampedV, clampedV, clampedV));

        var hueAngle = (hNormalized + 0.25f) * 2 * MathF.PI;
        var warpedSaturation = MathF.Pow(linearSaturation, 1 / saturationWarp);
        var pickedColorPos = new Vector2(MathF.Sin(hueAngle), MathF.Cos(hueAngle)) * size / 2 * warpedSaturation + size / 2;

        // Show compare color
        {
            var pHueAngle = (compareHueNormalized + 0.25f) * 2 * MathF.PI;
            var pWarpedSaturation = MathF.Pow(compareSaturation, 1 / saturationWarp);
            var pPickedColorPos = new Vector2(MathF.Sin(pHueAngle), MathF.Cos(pHueAngle)) * size / 2 * pWarpedSaturation + size / 2;
            drawList.AddCircle(windowPos + pPickedColorPos, 3, UiColors.BackgroundFull.Fade(0.7f));
            drawList.AddCircle(windowPos + pPickedColorPos, 2, UiColors.ForegroundFull.Fade(0.7f));
        }

        {
            drawList.AddCircle(windowPos + pickedColorPos, 5, UiColors.BackgroundFull);
            drawList.AddCircle(windowPos + pickedColorPos, 4, UiColors.ForegroundFull);
        }

        ImGui.SetCursorScreenPos(windowPos);
        ImGui.InvisibleButton("colorWheel", size);
        if (ImGui.IsItemActive())
        {
            var localPosition = GetPrecisionMousePos() - windowPos - size / 2;
            edited |= InputEditStateFlags.Modified;

            hNormalized = (MathF.Atan2(localPosition.X, localPosition.Y) / (2 * MathF.PI) - 0.25f);
            if (hNormalized < 0)
            {
                hNormalized = 1 + hNormalized;
            }

            var saturation = MathUtils.Clamp(localPosition.Length() / size.X * 2f, 0, 1);
            linearSaturation = MathF.Pow(saturation, saturationWarp);

            cColor = Color.FromHSV(hNormalized, linearSaturation, v, cColor.A);
        }

        if (ImGui.IsItemActivated())
        {
            edited |= InputEditStateFlags.Started;
        }

        if (ImGui.IsItemDeactivated())
        {
            edited |= InputEditStateFlags.Finished;
        }

        var transparentColor = cColor.Rgba;
        transparentColor.W = 0;

        var opaqueColor = cColor;
        opaqueColor.A = 1;
        var borderThickness = Vector2.One* T3Ui.UiScaleFactor;
        // Draw value slider 
        {
            // Starts below the wheel's top to leave room for the HDR hint, but ends with the wheel.
            var hdrHintHeight = 20 * T3Ui.UiScaleFactor;
            var barHeight = wheelRadius - hdrHintHeight;
            var barWidth = 10 * T3Ui.UiScaleFactor;
            var pMin = windowPos + new Vector2(size.X + 12 * T3Ui.UiScaleFactor, hdrHintHeight);
            var visibleBarSize = new Vector2(barWidth, barHeight);
            var pMax = pMin + visibleBarSize;
            var hdrUnlockDistance = HdrUnlockDistance * T3Ui.UiScaleFactor;

            ImGui.SetCursorScreenPos(pMin - new Vector2(10, 0) * T3Ui.UiScaleFactor);
            ImGui.InvisibleButton("intensitySlider", new Vector2(visibleBarSize.X * 4, visibleBarSize.Y));
            if (ImGui.IsItemActivated())
            {
                _isHdrUnlocked = cColor.V > 1;
                edited |= InputEditStateFlags.Started;
            }

            var isDragging = ImGui.IsItemActive();
            var mouseY = isDragging ? GetPrecisionMousePos().Y : ImGui.GetMousePos().Y;
            var pullAboveBar = isDragging ? pMin.Y - mouseY : 0;
            if (pullAboveBar >= hdrUnlockDistance)
                _isHdrUnlocked = true;

            var hdrEditEnabled = ImGui.GetIO().KeyCtrl || (isDragging && _isHdrUnlocked);
            if (isDragging)
            {
                cColor.V = GetValueFromBarY(mouseY, pMin.Y, barHeight, hdrEditEnabled);
                edited |= InputEditStateFlags.Modified;
            }

            if (ImGui.IsItemDeactivated())
            {
                edited |= InputEditStateFlags.Finished;
            }

            var brightColor = cColor;
            brightColor.V = 1;
            brightColor.A = 1;

            if (hdrEditEnabled)
            {
                var hdrRangeTop = pMin - new Vector2(0, 300 * T3Ui.UiScaleFactor);
                drawList.AddRectFilled(hdrRangeTop - borderThickness, pMax + borderThickness, Color.Black);
                drawList.AddRectFilledMultiColor(hdrRangeTop, new Vector2(pMax.X, pMin.Y),
                                                 ImGui.ColorConvertFloat4ToU32(UiColors.ForegroundFull),
                                                 ImGui.ColorConvertFloat4ToU32(UiColors.ForegroundFull),
                                                 ImGui.ColorConvertFloat4ToU32(brightColor),
                                                 ImGui.ColorConvertFloat4ToU32(brightColor));
            }
            else
            {
                drawList.AddRectFilled(pMin - borderThickness, pMax + borderThickness, Color.Black);
                if (cColor.V > 1)
                {
                    var offset = new Vector2(4.5f,-5) * T3Ui.UiScaleFactor;
                    drawList.AddTriangleFilled(
                                               pMin + new Vector2(-6,0) * T3Ui.UiScaleFactor + offset,
                                               pMin + new Vector2(0,-10) * T3Ui.UiScaleFactor + offset,
                                               pMin + new Vector2(6,0) * T3Ui.UiScaleFactor + offset,
                                               UiColors.ForegroundFull
                                              );
                }
                else
                {
                    DrawHdrUnlockHint(drawList, pMin, barWidth, pullAboveBar / hdrUnlockDistance);
                }
            }

            if (cColor.V > 1)
            {
                var label = $"× {cColor.V:0.00}";
                var labelWidth = ImGui.CalcTextSize(label);
                drawList.AddText(pMin - new Vector2(labelWidth.X+10, +20), UiColors.Text, label);
            }

            drawList.AddRectFilledMultiColor(pMin, pMax,
                                             ImGui.ColorConvertFloat4ToU32(brightColor),
                                             ImGui.ColorConvertFloat4ToU32(brightColor),
                                             ImGui.ColorConvertFloat4ToU32(transparentColor),
                                             ImGui.ColorConvertFloat4ToU32(transparentColor));

            // Draw compare value
            if(compareValue <= 1 || hdrEditEnabled) 
            {
                var handlePos = new Vector2(pMin.X, GetBarYFromValue(compareValue, pMin.Y, barHeight));
                drawList.AddRectFilled(handlePos, handlePos + new Vector2(barWidth + 2, 2 * T3Ui.UiScaleFactor), UiColors.ForegroundFull.Fade(0.5f));
            }

            // Draw indicator
            if(cColor.V <= 1 || hdrEditEnabled) 
            {
                var handlePos = new Vector2(pMin.X, GetBarYFromValue(cColor.V, pMin.Y, barHeight));
                drawList.AddRectFilled(handlePos - borderThickness, handlePos + new Vector2(barWidth + 2, 3 * T3Ui.UiScaleFactor), UiColors.BackgroundFull);
                drawList.AddRectFilled(handlePos, handlePos + new Vector2(barWidth + 2, 2* T3Ui.UiScaleFactor) , UiColors.ForegroundFull);
            }
        }

        // Draw alpha slider 
        {
            var barHeight = 10 * T3Ui.UiScaleFactor;
            var barWidth = wheelRadius;

            var pMin = windowPos + new Vector2(0, size.X + barHeight);
            var barSize = new Vector2(barWidth, barHeight);
            var pMax = pMin + barSize;

            var area = new ImRect(pMin, pMax);
            drawList.AddRectFilled(pMin - Vector2.One * T3Ui.UiScaleFactor, pMax + Vector2.One * T3Ui.UiScaleFactor, new Color(0.1f, 0.1f, 0.1f));
            CustomComponents.FillWithStripes(drawList, area, 1);

            drawList.AddRectFilledMultiColor(pMin, pMax,
                                             ImGui.ColorConvertFloat4ToU32(transparentColor),
                                             ImGui.ColorConvertFloat4ToU32(opaqueColor),
                                             ImGui.ColorConvertFloat4ToU32(opaqueColor),
                                             ImGui.ColorConvertFloat4ToU32(transparentColor));

            // Draw compare value
            {
                var handlePos = new Vector2(barWidth * compareColor.W, 0) + pMin;
                drawList.AddRectFilled(handlePos,
                                       handlePos + new Vector2(2 * T3Ui.UiScaleFactor, barHeight + 2), UiColors.ForegroundFull.Fade(0.5f));
            }
                
            // Draw handle
            {
                var handlePos = new Vector2(barWidth * cColor.A, 0) + pMin;
                drawList.AddRectFilled(handlePos - Vector2.One,
                                       handlePos + new Vector2(3 * T3Ui.UiScaleFactor, barHeight + 2), UiColors.BackgroundFull);
                drawList.AddRectFilled(handlePos,
                                       handlePos + new Vector2(2 * T3Ui.UiScaleFactor, barHeight + 2), UiColors.ForegroundFull);
            }

            ImGui.SetCursorScreenPos(pMin - new Vector2(0, 10) * T3Ui.UiScaleFactor);

            ImGui.InvisibleButton("alphaSlider", new Vector2(barSize.X, barSize.Y * 3));
            if (ImGui.IsItemActive())
            {
                cColor.A = ((GetPrecisionMousePos() - pMin).X / barWidth).Clamp(0, 1);
                edited |= InputEditStateFlags.Modified;
            }

            if (ImGui.IsItemActivated())
            {
                edited |= InputEditStateFlags.Started;
            }

            if (ImGui.IsItemDeactivated())
            {
                edited |= InputEditStateFlags.Finished;
            }
        }
        return edited;
    }

    /// <summary>
    /// Returns a virtual pointer position for the active wheel or slider. It follows the mouse, but
    /// moves at a tenth of the speed while SHIFT is held, so toggling SHIFT mid-drag refines the value
    /// without jumping. Must be called right after the active item was submitted.
    /// </summary>
    private static Vector2 GetPrecisionMousePos()
    {
        var io = ImGui.GetIO();
        if (ImGui.IsItemActivated())
        {
            _precisionMousePos = io.MousePos;
            return _precisionMousePos;
        }

        var precisionMode = io.KeyShift;
        _precisionMousePos += io.MouseDelta * (precisionMode ? PrecisionDragFactor : 1f);

        if (precisionMode)
        {
            ImGui.PushFont(Fonts.FontSmall);
            ImGui.GetForegroundDrawList().AddText(io.MousePos + new Vector2(10, 10) * T3Ui.UiScaleFactor,
                                                  UiColors.Gray, "×0.1");
            ImGui.PopFont();
        }

        return _precisionMousePos;
    }

    private const float PrecisionDragFactor = 0.1f;
    private static Vector2 _precisionMousePos;

    private static float GetBarYFromValue(float value, float barTop, float barHeight)
    {
        if (value <= 1)
            return barTop + barHeight * (1 - value);

        return barTop - barHeight * (MathF.Pow(value.Clamp(1, MaxHdrValue), 1 / 3f) - 1);
    }

    private static float GetValueFromBarY(float y, float barTop, float barHeight, bool allowHdr)
    {
        if (y >= barTop || !allowHdr)
            return (1 - (y - barTop) / barHeight).Clamp(float.Epsilon, 1);

        return MathF.Pow(1 + (barTop - y) / barHeight, 3f).Clamp(1, MaxHdrValue);
    }

    /** Signals that pulling past the top of the brightness bar unlocks HDR. A barrier line shrinks as the pull approaches the unlock distance. */
    private static void DrawHdrUnlockHint(ImDrawListPtr drawList, Vector2 barTopLeft, float barWidth, float unlockProgress)
    {
        var scale = T3Ui.UiScaleFactor;
        var progress = unlockProgress.Clamp(0, 1);
        var centerX = MathF.Round(barTopLeft.X + barWidth / 2);
        var barTop = MathF.Round(barTopLeft.Y);

        if (progress > 0)
        {
            var halfWidth = MathF.Round((barWidth / 2 + 7 * scale) * (1 - progress));
            var thickness = MathF.Max(1, MathF.Round(2 * scale));
            var lineTop = barTop - thickness - MathF.Max(1, MathF.Round(scale));
            drawList.AddRectFilled(new Vector2(centerX - halfWidth, lineTop),
                                   new Vector2(centerX + halfWidth, lineTop + thickness),
                                   UiColors.ForegroundFull);
        }

        var hintColor = Color.Mix(UiColors.TextMuted, UiColors.ForegroundFull, progress);
        var triangleBottom = barTop - 5 * scale;
        var triangleHalfWidth = 3 * scale;
        var triangleHeight = 3 * scale;
        drawList.AddTriangleFilled(new Vector2(centerX - triangleHalfWidth, triangleBottom),
                                   new Vector2(centerX, triangleBottom - triangleHeight),
                                   new Vector2(centerX + triangleHalfWidth, triangleBottom),
                                   hintColor);

        const string label = "HDR";
        var font = Fonts.FontSmall;
        var labelSize = font.CalcTextSizeA(font.FontSize, float.MaxValue, 0, label);
        var labelPos = new Vector2(MathF.Round(centerX - labelSize.X / 2),
                                   MathF.Round(triangleBottom - triangleHeight - 1 * scale - labelSize.Y));
        drawList.AddText(font, font.FontSize, labelPos, hintColor, label);
    }

    private enum ColorInputModes
    {
        Hsb,
        Rgba,
        // ReSharper disable once InconsistentNaming
        iRgba,
        Hex,
    }

    private static ColorInputModes _inputMode;

    private static InputEditStateFlags DrawColorInputs(ref Color cColor, float hNormalized, float linearSaturation, float v)
    {
        var edited = InputEditStateFlags.Nothing;
        var width = ImGui.GetContentRegionAvail().X;
        var inputWidth = 45 * T3Ui.UiScaleFactor;
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(2, 1));
        var inputSize = new Vector2(inputWidth, ImGui.GetFrameHeight());

        ImGui.PushStyleColor(ImGuiCol.Text, UiColors.TextMuted.Rgba);
        ImGui.AlignTextToFramePadding();
        var irgbaWidth = ImGui.CalcTextSize("IRGBA").X + (ImGui.GetStyle().FramePadding.X * 2);
        {
            ImGui.PushStyleColor(ImGuiCol.Button, Color.Transparent.Rgba);
            if (ImGui.Button((_inputMode + " ").ToUpperInvariant(), new Vector2(irgbaWidth, ImGui.GetFrameHeight())))
            {
                _inputMode = (ColorInputModes)((int)(_inputMode + 1) % Enum.GetNames(typeof(ColorInputModes)).Length);
            }
            CustomComponents.TooltipForLastItem("Click to toggle between HSB, RGBA, integers and Hex input");

            ImGui.PopStyleColor();
        }

        ImGui.SameLine();

        switch (_inputMode)
        {
            case ColorInputModes.Hsb:
                {
                    var hueDegrees = hNormalized * 360f;

                    ImGui.PushID("h");
                    if (IsModified(SingleValueEdit.Draw(ref hueDegrees, inputSize, min: 0, max: 360, clampMin: false, clampMax: false, scale: 1, format: "{0:0.0}"), ref edited))
                    {
                        if (hueDegrees < 360)
                        {
                            hueDegrees += 360;
                        }
                        else if (hueDegrees > 360)
                        {
                            hueDegrees -= 360;
                        }

                        cColor.Hue = hueDegrees / 360;
                        edited |= InputEditStateFlags.Modified;
                    }

                    ImGui.PopID();

                    ImGui.SameLine();
                    ImGui.PushID("s");
                    if (IsModified(SingleValueEdit.Draw(ref linearSaturation, inputSize, min: float.Epsilon, max: 1, clampMin: true, clampMax: true,
                                             scale: 0.005f,
                                             format: "{0:0.00}"), ref edited))
                    {
                        cColor.Saturation = linearSaturation.Clamp(float.Epsilon, 1);
                        edited |= InputEditStateFlags.Modified;
                    }

                    ImGui.PopID();

                    ImGui.SameLine();
                    ImGui.PushID("v");
                if (IsModified(SingleValueEdit.Draw(ref v, inputSize, min: float.Epsilon, max: 20f, clampMin: true, clampMax: false, scale: 0.005f, format: "{0:0.00}"), ref edited))
                        {
                        cColor.V = v.Clamp(float.Epsilon, 20f);
                        edited |= InputEditStateFlags.Modified;
                    }

                    ImGui.PopID();

                ImGui.SameLine();
                ImGui.Dummy(Vector2.One * 5);

                ImGui.SameLine();
                ImGui.PushID("a");
                var a = cColor.A;
                if (IsModified(SingleValueEdit.Draw(ref a, inputSize, min: 0, max: 1, clampMin: true, clampMax: true, scale: 0.005f, format: "{0:0.00}"), ref edited))
                {
                    cColor.A = a.Clamp(0, 1);
                    edited |= InputEditStateFlags.Modified;
                }

                ImGui.PopID();
                break;
            }
            case ColorInputModes.Rgba:
            {
                var r = cColor.R;
                ImGui.PushID("r");
                if (IsModified(SingleValueEdit.Draw(ref r, inputSize, min: 0, max: 1, clampMin: true, clampMax: false, scale: 1), ref edited))
                {
                    cColor.R = r;
                    edited |= InputEditStateFlags.Modified;
                }

                ImGui.PopID();

                ImGui.SameLine();
                var g = cColor.G;
                ImGui.PushID("g");
                if (IsModified(SingleValueEdit.Draw(ref g, inputSize, min: 0, max: 1, clampMin: true, clampMax: false, scale: 1), ref edited))
                {
                    cColor.G = g;
                    edited |= InputEditStateFlags.Modified;
                }

                ImGui.PopID();

                ImGui.SameLine();
                var b = cColor.B;
                ImGui.PushID("b");
                if (IsModified(SingleValueEdit.Draw(ref b, inputSize, min: 0, max: 1, clampMin: true, clampMax: false, scale: 1), ref edited))
                {
                    cColor.B = b;
                    edited |= InputEditStateFlags.Modified;
                }

                ImGui.PopID();
                ImGui.SameLine();
                ImGui.Dummy(new Vector2(5, 5));

                ImGui.SameLine();
                var a = cColor.A;
                ImGui.PushID("a");
                if (IsModified(SingleValueEdit.Draw(ref a, inputSize, min: 0, max: 1, clampMin: true, clampMax: true, scale: 1), ref edited))
                {
                    cColor.A = a;
                    edited |= InputEditStateFlags.Modified;
                }

                ImGui.PopID();

                break;
            }
            case ColorInputModes.iRgba:
            {
                var r = MathF.Round(cColor.R * 255);
                ImGui.PushID("r");
                if (IsModified(SingleValueEdit.Draw(ref r, inputSize, min: 0, max: 255, clampMin: true, clampMax: false, scale: 1, format: "{0:0}"), ref edited))
                {
                    cColor.R = r / 255;
                    edited |= InputEditStateFlags.Modified;
                }

                ImGui.PopID();

                ImGui.SameLine();
                var g = MathF.Round(cColor.G * 255);
                ImGui.PushID("g");
                if (IsModified(SingleValueEdit.Draw(ref g, inputSize, min: 0, max: 255, clampMin: true, clampMax: false, scale: 1, format: "{0:0}"), ref edited))
                {
                    cColor.G = g / 255;
                    edited |= InputEditStateFlags.Modified;
                }

                ImGui.PopID();

                ImGui.SameLine();
                var b = MathF.Round(cColor.B * 255);
                ImGui.PushID("b");
                if (IsModified(SingleValueEdit.Draw(ref b, inputSize, min: 0, max: 255, clampMin: true, clampMax: false, scale: 1, format: "{0:0}"), ref edited))
                {
                    cColor.B = b / 255;
                    edited |= InputEditStateFlags.Modified;
                }

                ImGui.PopID();
                ImGui.SameLine();
                ImGui.Dummy(new Vector2(5, 5));

                ImGui.SameLine();
                var a = MathF.Round(cColor.A * 255);
                
                ImGui.PushID("a");
                if (IsModified(SingleValueEdit.Draw(ref a, inputSize, min: 0, max: 255, clampMin: true, clampMax: true, scale: 1, format: "{0:0}"), ref edited))
                {
                    cColor.A = a / 255;
                    edited |= InputEditStateFlags.Modified;
                }

                ImGui.PopID();

                break;
            }
            case ColorInputModes.Hex:
                var html = cColor.ToHTML();
                ImGui.SetNextItemWidth(width - irgbaWidth - 10 * T3Ui.UiScaleFactor);
                if (ImGui.InputText("##hex", ref html, 10))
                {
                    try
                    {
                        var prefix = html.StartsWith("#") ? "" : "#";
                        cColor = Color.FromString(prefix + html);
                    }
                    catch
                    {
                        // ignored
                    }
                    finally
                    {
                        edited |= InputEditStateFlags.Modified;
                    }
                }

                if (ImGui.IsItemActivated())
                    edited |= InputEditStateFlags.Started;

                if (ImGui.IsItemDeactivatedAfterEdit())
                    edited |= InputEditStateFlags.Finished;

                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        ImGui.PopStyleColor();
        ImGui.PopStyleVar();
        return edited;
    }

    /// <summary>
    /// Passes the start and end of a typed edit on to <paramref name="edited"/>, so callers can open and commit their
    /// undo step and save, and returns whether the value changed. Without them typed values were never committed.
    /// </summary>
    private static bool IsModified(InputEditStateFlags state, ref InputEditStateFlags edited)
    {
        edited |= state & (InputEditStateFlags.Started | InputEditStateFlags.Finished);
        return (state & InputEditStateFlags.Modified) != 0;
    }

    private static InputEditStateFlags DrawUsedColors(ref Color cColor)
    {
        var edited = InputEditStateFlags.Nothing;
        _isHoveringColor = false;

        ImGui.BeginChild("##swatches");
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
       // FormInputs.AddVerticalSpace(2);
        ImGui.Indent(10);
        ImGui.PushStyleColor(ImGuiCol.Text, UiColors.TextMuted.Rgba);
        ImGui.TextUnformatted("Used colors...");
        ImGui.PopStyleColor();
        FormInputs.AddVerticalSpace(2);

        var wdl = ImGui.GetWindowDrawList();
        var index = 0;

        // Active
        var activeRoundedColor = new Vector4(MathF.Round(cColor.R, 3),
                                             MathF.Round(cColor.G, 3),
                                             MathF.Round(cColor.B, 3),
                                             MathF.Round(cColor.A, 3)
                                            );

        foreach (var usedColor in ColorUsage.ColorsOrderedByFrequency)
        {
            if (!ColorUsage.ColorUses.TryGetValue(usedColor, out var uses))
                continue;

            if (index % 15 > 0)
            {
                ImGui.SameLine();
            }

            var c = new Color(usedColor);

            // Draw color swatch
            {
                ImGui.InvisibleButton($"Color {usedColor:0.00000}", Vector2.One * 16 * T3Ui.UiScaleFactor);
                if (ImGui.IsItemHovered())
                {
                    CustomComponents.TooltipForLastItem($"{c} used {uses.Count}×", "CTRL+Click to select operators");
                    _isHoveringColor = true;
                    _hoveredColor = c;

                    if (ProjectView.Focused != null)
                    {
                        var nodeSelection = ProjectView.Focused.NodeSelection;
                        foreach (var use in uses)
                        {
                            if (use.Instance == null)
                                continue;

                            FrameStats.AddHoveredId(use.Instance.SymbolChildId);
                        }
                    }

                    if (ImGui.IsItemDeactivated())
                    {
                        if (ImGui.GetIO().KeyCtrl)
                        {
                            SelectRelatedInstances(uses);
                        }
                        else
                        {
                            cColor = new Color(usedColor);
                            edited |= InputEditStateFlags.ModifiedAndFinished;
                            // if (ImGui.GetIO().KeyShift)
                            // {
                            //     ColorUsage.CollectUsedColors();
                            // }
                        }
                    }
                }

                var min = ImGui.GetItemRectMin();
                var max = ImGui.GetItemRectMax() - Vector2.One * T3Ui.UiScaleFactor;
                Icons.DrawIconAtScreenPosition(Icon.Stripe4PxPattern, min, max - min, wdl, new Color(0.1f));


                var isHDR = usedColor.X > 1 || usedColor.Y > 1 || usedColor.Z > 1;
                var normalized = Vector3.Normalize( new Vector3(usedColor.X, usedColor.Y, usedColor.Z));
                var shownColor = isHDR ?new Color( normalized.X, normalized.Y,normalized.Z,usedColor.W) 
                                     : new Color( usedColor.X, usedColor.Y,usedColor.Z,usedColor.W);


                var opaqueColor = shownColor;
                opaqueColor.A = 1;

                
                wdl.AddTriangleFilled(min,
                                      new Vector2(max.X, min.Y),
                                      new Vector2(min.X, max.Y),
                                      opaqueColor);

                wdl.AddTriangleFilled(new Vector2(max.X, min.Y),
                                      new Vector2(max.X, max.Y),
                                      new Vector2(min.X, max.Y),
                                      shownColor);


                
                // Fix aliasing glitch
                wdl.AddLine(new Vector2(max.X - 1, min.Y),
                            new Vector2(min.X, max.Y - 1),
                            opaqueColor);

                // Mark single uses
                if (uses.Count > 1)
                {
                    wdl.AddTriangleFilled(new Vector2(min.X, max.Y),
                                          new Vector2(min.X, max.Y - 4),
                                          new Vector2(min.X + 4, max.Y),
                                          UiColors.Gray);
                }

                if (isHDR)
                {
                    if (MathUtils.HasHdrRange(usedColor, out var intensity))
                    {
                        wdl.DrawTriangleUp((min+max)/2, 
                                           Color.Black, 
                                           intensity *3);
                    }
                }
                
                if (usedColor == activeRoundedColor)
                {
                    wdl.AddRect(min - Vector2.One * T3Ui.UiScaleFactor, max + Vector2.One * T3Ui.UiScaleFactor, UiColors.ForegroundFull, 1);
                    wdl.AddRect(min, max, UiColors.BackgroundFull, 1);
                }
            }
            index++;
        }

        ImGui.PopStyleVar();
        ImGui.EndChild();
        return edited;
    }

    private static void SelectRelatedInstances(List<ColorUsage.ColorUse> uses)
    {
        var selectedIds = new HashSet<Guid>();

        var nodeSelection = ProjectView.Focused?.NodeSelection;
        if (nodeSelection == null)
            return;
        
        nodeSelection.Clear();
        foreach (var use in uses)
        {
            if (use.Instance == null || selectedIds.Contains(use.Instance.SymbolChildId))
                continue;

            var instance = use.Instance;

            var childUi = instance.GetChildUi();

            if (childUi == null)
                continue;

            nodeSelection?.AddSelection(childUi, instance);
            selectedIds.Add(childUi.Id);
        }

        if (selectedIds.Count > 0)
            FitViewToSelectionHandling.FitViewToSelection();
    }

    /// <summary>
    /// The screen's colour under the pointer, for the eyedropper. Reading the screen takes a platform API, and
    /// Wayland does not let applications read it at all, so elsewhere the pick is transparent.
    /// </summary>
    private static Color GetColorAtMousePosition()
    {
        if (!OperatingSystem.IsWindows())
            return Color.Transparent;

        var pos = CoreUi.Instance.Cursor.PositionVec;
        var screenContext = GetDC(IntPtr.Zero);
        if (screenContext == IntPtr.Zero)
        {
            Log.Warning("Failed to pick color: the screen can't be read.");
            return Color.Transparent;
        }

        try
        {
            // COLORREF is 0x00BBGGRR.
            var colorRef = GetPixel(screenContext, (int)pos.X, (int)pos.Y);
            if (colorRef == InvalidColorRef)
                return Color.Transparent;

            return new Color((byte)colorRef, (byte)(colorRef >> 8), (byte)(colorRef >> 16), (byte)255);
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, screenContext);
        }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr windowHandle);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr windowHandle, IntPtr deviceContext);

    [DllImport("gdi32.dll")]
    private static extern uint GetPixel(IntPtr deviceContext, int x, int y);

    private const uint InvalidColorRef = 0xFFFFFFFF;

    private static Color _hoveredColor;
    private static bool _isHoveringColor;
    public  const string PopupId =  "##colorEdit";
    private static uint _openedId;

    /** The caller writes the edited color to its parameter only after the popup returns, so collecting right away would list the old color as used. */
    private static bool _needsUsedColorRefresh;
}

internal static class ColorUsage
{
    public static readonly Dictionary<Vector4, List<ColorUse>> ColorUses = new();
    public static List<Vector4> ColorsOrderedByFrequency = [];

    public static void CollectUsedColors(Instance? op)
    {
        ColorUses.Clear();

        // Add defaults
        foreach (var dc in _defaultColors)
        {
            SaveUse(dc, new LibraryColorUse());
        }

        if (op == null)
            return;

        var animator = op.Symbol.Animator;

        foreach (var child in op.Children.Values)
        {
            if (_ignoredSymbols.Contains(child.Symbol.Name))
                continue;

            foreach (var input in child.Inputs)
            {
                if (input.Input.IsDefault || input.HasInputConnections)
                    continue;

                if (animator.IsAnimated(child.SymbolChildId, input.Id))
                {
                    continue;
                }

                switch (input)
                {
                    case InputSlot<System.Numerics.Vector4> vec4Input:
                        SaveUse(vec4Input.TypedInputValue.Value,
                                new ParameterColorUse
                                    {
                                        Instance = child,
                                        ColorParameter = vec4Input
                                    });
                        break;
                    case InputSlot<Gradient> gradientInput:
                    {
                        var gradient = gradientInput.TypedInputValue.Value;

                        foreach (var step in gradient.Steps)
                        {
                            SaveUse(step.Color,
                                    new GradientColorUse
                                        {
                                            Instance = child,
                                            GradientParameter = gradientInput,
                                            GradientStep = step,
                                        });
                        }

                        break;
                    }
                }
            }
        }

        ColorsOrderedByFrequency = ColorUses.OrderBy(u2 => _defaultColors.IndexOf(u2.Key))
                                            .ThenBy(u => u.Value.Count)
                                            .Select(u2 => u2.Key)
                                            .Reverse()
                                            .ToList();
    }

    private static void SaveUse(Vector4 color, ColorUse use)
    {
        var roundedColor = new Vector4(MathF.Round(color.X, 3),
                                       MathF.Round(color.Y, 3),
                                       MathF.Round(color.Z, 3),
                                       MathF.Round(color.W, 3)
                                      );
        if (ColorUses.TryGetValue(roundedColor, out var uses))
        {
            uses.Add(use);
            return;
        }

        ColorUses[roundedColor] = new List<ColorUse> { use };
    }

    public abstract class ColorUse
    {
        public Instance? Instance; // null if default color
    }

    public sealed class GradientColorUse : ColorUse
    {
        // ReSharper disable once NotAccessedField.Global
        public required InputSlot<Gradient> GradientParameter;
        // ReSharper disable once NotAccessedField.Global
        public required Gradient.Step GradientStep;
    }

    private sealed class LibraryColorUse : ColorUse;

    private sealed class ParameterColorUse : ColorUse
    {
        // ReSharper disable once NotAccessedField.Local
        public required InputSlot<System.Numerics.Vector4> ColorParameter;
    }

    /// <summary>
    /// This values will be listed at the beginning of the swatch list in reversed order
    /// </summary>
    private static readonly List<Vector4> _defaultColors = new() 
                                                               {
                                                                   UiColors.StatusAttention, // TiXL's CI color
                                                                   new Vector4(0f, 0f, 0f, 1f),
                                                                   new Vector4(0.5f, 0.5f, 0.5f, 1f),
                                                                   new Vector4(1f, 1f, 1f, 1f),
                                                               };

    /// <summary>
    /// Using color swatches doesn't make sense for these operators.
    /// </summary>
    private static readonly List<string> _ignoredSymbols = new()
                                                               {
                                                                   "ColorGrade",
                                                                   "ChannelMixer",
                                                               };
}