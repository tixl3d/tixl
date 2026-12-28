#nullable enable
using ImGuiNET;
using T3.Core.DataTypes.Vector;
using T3.Editor.Gui.Interaction.Keyboard;
using T3.Editor.Gui.Interaction.TransformGizmos;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;

namespace T3.Editor.Gui.Interaction.Camera;

/// <summary>
/// A small cube in the corner of 3D views that shows how the view is turned. Clicking a face, edge or corner looks
/// from there, and dragging orbits. Clicking the face the view already looks at straight on switches between
/// perspective and orthographic. Without perspective the labels are underlined.
/// </summary>
internal sealed class ViewCube
{
    internal enum Actions
    {
        None,
        LookFrom,
        Orbit,
        ToggleOrthographic,
    }

    internal struct Command
    {
        public Actions Action;

        /** From the target towards the camera; not normalized. */
        public Vector3 Side;

        public Vector2 DragDelta;

        public static Command LookFrom(Vector3 side) => new() { Action = Actions.LookFrom, Side = side };
    }

    /// <summary>Set while drawing an output whose table takes the whole view, so no cube is drawn over it.</summary>
    internal static bool IsViewCovered;

    internal Command Draw(in Matrix4x4 worldToCamera, bool isOrthographic, bool isInteractive, Vector2 topRight)
    {
        _halfEdge = HalfEdge * T3Ui.UiScaleFactor;
        var radius = _halfEdge * MathF.Sqrt(3);
        _center = topRight + new Vector2(-radius, radius);

        var mouse = ImGui.GetMousePos();
        var canHover = isInteractive && !TransformGizmoHandling.IsDragging && ImGui.IsWindowHovered();
        var isHovered = TryGetSideAt(mouse, worldToCamera, out var hoveredSide) && canHover;

        var command = UpdatePress(isHovered, hoveredSide, isInteractive);
        if (command.Action == Actions.LookFrom && IsAlignedTo(command.Side, worldToCamera))
            command = new Command { Action = Actions.ToggleOrthographic };

        if (isHovered || _isPressed)
            CameraInteraction.ClaimMouseForPanel();

        var highlightedSide = _isPressed ? _pressedSide : hoveredSide;
        var isHighlighted = _isPressed ? !_isDragging : isHovered && !ImGui.IsMouseDown(ImGuiMouseButton.Left);
        DrawFaces(worldToCamera, isHighlighted ? highlightedSide : Vector3.Zero, isOrthographic);

        if (isHovered && !_isPressed && IsAlignedTo(hoveredSide, worldToCamera))
            DrawProjectionTooltip(isOrthographic);

        return command;
    }

    private Command UpdatePress(bool isHovered, Vector3 hoveredSide, bool isInteractive)
    {
        if (isHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
        {
            _isPressed = true;
            _isDragging = false;
            _pressedSide = hoveredSide;
            return default;
        }

        if (!_isPressed)
            return default;

        if (!isInteractive)
        {
            _isPressed = false;
            return default;
        }

        if (!ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            _isPressed = false;
            return _isDragging ? default : Command.LookFrom(_pressedSide);
        }

        _isDragging |= ImGui.GetMouseDragDelta(ImGuiMouseButton.Left, 0).Length() > UserSettings.Config.ClickThreshold;
        var mouseDelta = ImGui.GetIO().MouseDelta;
        if (!_isDragging || mouseDelta == Vector2.Zero)
            return default;

        return new Command { Action = Actions.Orbit, DragDelta = mouseDelta };
    }

    /// <summary>
    /// Finds the face, edge or corner under the mouse. Its components are -1, 0 or 1, so a face has one that isn't
    /// zero, an edge two and a corner three.
    /// </summary>
    private bool TryGetSideAt(Vector2 mouse, in Matrix4x4 worldToCamera, out Vector3 side)
    {
        side = Vector3.Zero;
        var position = (mouse - _center) / _halfEdge * new Vector2(1, -1);
        for (var index = 0; index < _faces.Length; index++)
        {
            ref readonly var face = ref _faces[index];
            var normal = Vector3.TransformNormal(face.Normal, worldToCamera);
            if (normal.Z < MinFacing)
                continue;

            // The mouse in the face's own coordinates, by inverting its projection to the screen
            var u = Vector3.TransformNormal(face.U, worldToCamera);
            var v = Vector3.TransformNormal(face.V, worldToCamera);
            var offset = position - new Vector2(normal.X, normal.Y);
            var determinant = u.X * v.Y - u.Y * v.X;
            var onU = (offset.X * v.Y - offset.Y * v.X) / determinant;
            var onV = (u.X * offset.Y - u.Y * offset.X) / determinant;
            if (MathF.Abs(onU) > 1 || MathF.Abs(onV) > 1)
                continue;

            side = face.Normal + face.U * GetCell(onU) + face.V * GetCell(onV);
            return true;
        }

        return false;
    }

    private static int GetCell(float position)
    {
        return MathF.Abs(position) < BorderStart ? 0 : MathF.Sign(position);
    }

    private void DrawFaces(in Matrix4x4 worldToCamera, Vector3 highlightedSide, bool isOrthographic)
    {
        var drawList = ImGui.GetWindowDrawList();
        ImGui.PushFont(Fonts.FontSmall);
        for (var index = 0; index < _faces.Length; index++)
        {
            ref readonly var face = ref _faces[index];
            var facing = Vector3.TransformNormal(face.Normal, worldToCamera).Z;
            if (facing < MinFacing)
                continue;

            var axisColor = (index / 2) switch
                                {
                                    0 => UiColors.AxisColorX,
                                    1 => UiColors.AxisColorY,
                                    _ => UiColors.AxisColorZ,
                                };
            var fill = Color.Mix(UiColors.BackgroundPopup, axisColor, 0.07f + 0.1f * facing).Fade(Opacity);
            DrawCell(drawList, face, worldToCamera, -1, 1, -1, 1, fill);

            if (Vector3.Dot(highlightedSide, face.Normal) > 0.5f)
            {
                GetCellRange(Vector3.Dot(highlightedSide, face.U), out var minU, out var maxU);
                GetCellRange(Vector3.Dot(highlightedSide, face.V), out var minV, out var maxV);
                DrawCell(drawList, face, worldToCamera, minU, maxU, minV, maxV, UiColors.ForegroundFull.Fade(0.3f * Opacity));
            }

            drawList.AddQuad(ToScreen(face, worldToCamera, -1, -1), ToScreen(face, worldToCamera, -1, 1),
                             ToScreen(face, worldToCamera, 1, 1), ToScreen(face, worldToCamera, 1, -1), UiColors.WidgetLine.Fade(Opacity));

            var labelVisibility = Math.Clamp((facing - LabelFadeStart) / (LabelFadeEnd - LabelFadeStart), 0, 1);
            if (labelVisibility > 0)
            {
                var labelOpacity = facing > MinFacingForAligned ? AlignedLabelOpacity : LabelOpacity;
                var labelSize = ImGui.CalcTextSize(face.Label);
                var labelPos = ToScreen(face, worldToCamera, 0, 0) - labelSize * 0.5f;
                labelPos = new Vector2(MathF.Round(labelPos.X), MathF.Round(labelPos.Y));
                var labelColor = UiColors.Text.Fade(labelOpacity * Opacity * labelVisibility);
                drawList.AddText(labelPos, labelColor, face.Label);
                if (isOrthographic)
                {
                    var underlineMin = labelPos + new Vector2(0, labelSize.Y);
                    drawList.AddRectFilled(underlineMin, underlineMin + new Vector2(labelSize.X, MathF.Max(1, MathF.Round(T3Ui.UiScaleFactor))), labelColor);
                }
            }
        }

        ImGui.PopFont();
    }

    private static void GetCellRange(float cell, out float min, out float max)
    {
        min = cell > 0.5f ? BorderStart : cell < -0.5f ? -1 : -BorderStart;
        max = cell > 0.5f ? 1 : cell < -0.5f ? -BorderStart : BorderStart;
    }

    private void DrawCell(ImDrawListPtr drawList, in Face face, in Matrix4x4 worldToCamera, float minU, float maxU, float minV, float maxV, Color color)
    {
        drawList.AddQuadFilled(ToScreen(face, worldToCamera, minU, minV), ToScreen(face, worldToCamera, minU, maxV),
                               ToScreen(face, worldToCamera, maxU, maxV), ToScreen(face, worldToCamera, maxU, minV), color);
    }

    private Vector2 ToScreen(in Face face, in Matrix4x4 worldToCamera, float u, float v)
    {
        var inCamera = Vector3.TransformNormal(face.Normal + face.U * u + face.V * v, worldToCamera);
        return _center + new Vector2(inCamera.X, -inCamera.Y) * _halfEdge;
    }

    /// <summary>Whether the view looks straight at a face. Edges and corners have no label that could show it.</summary>
    private static bool IsAlignedTo(Vector3 side, in Matrix4x4 worldToCamera)
    {
        return side.LengthSquared() < 1.5f && Vector3.TransformNormal(side, worldToCamera).Z > MinFacingForAligned;
    }

    private static void DrawProjectionTooltip(bool isOrthographic)
    {
        CustomComponents.DrawTooltip(UiColors.Text,
                                     isOrthographic ? "Click to switch to perspective" : "Click to switch to orthographic",
                                     UserActions.CameraToggleOrthographic.ListKeyboardShortcutsForActionWithLabel());
    }

    private readonly record struct Face(string Label, Vector3 Normal, Vector3 U, Vector3 V);

    /** In pairs along X, Y and Z. U x V points along the normal, which gives the corners the order ImGui needs for smooth edges. */
    private static readonly Face[] _faces =
        [
            new("R", Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ),
            new("L", -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitZ),
            new("T", Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX),
            new("B", -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitX),
            new("F", Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY),
            new("B", -Vector3.UnitZ, Vector3.UnitX, -Vector3.UnitY),
        ];

    private const float HalfEdge = 16;
    private const float Opacity = 0.8f;
    private const float LabelOpacity = 0.5f;
    private const float AlignedLabelOpacity = 0.8f;

    /** Where edges and corners begin on a face that reaches from -1 to 1. */
    private const float BorderStart = 0.6f;

    /** Faces seen from the side are too thin to draw or click. */
    private const float MinFacing = 0.02f;

    /** Within a degree, because the view stops just short of straight up and down. */
    private const float MinFacingForAligned = 0.9999f;

    /** Labels fade in while their face turns towards the viewer. */
    private const float LabelFadeStart = 0.3f;

    private const float LabelFadeEnd = 0.7f;

    private Vector2 _center;
    private float _halfEdge;
    private bool _isPressed;
    private bool _isDragging;
    private Vector3 _pressedSide;
}
