using ImGuiNET;
using T3.Core.DataTypes.Vector;
using T3.Core.Utils;

namespace T3.Editor.Gui.Styling;

internal static partial class CustomComponents
{
    private readonly record struct OpenTreeNode(uint Id, Vector2 GuideStart);

    /// <summary>
    /// A tree node drawn with a chevron instead of ImGui's triangle. While it is open, a guide line runs along its
    /// children. Ctrl+click expands or collapses the node with all its descendants.
    /// Call <see cref="EndTreeNode"/> exactly when this returns true.
    /// </summary>
    /// <remarks>
    /// The label is drawn as given, so it must not carry an ImGui "##" id suffix; push an id instead.
    /// </remarks>
    public static bool BeginTreeNode(ReadOnlySpan<char> label)
    {
        var style = ImGui.GetStyle();
        Color textColor = style.Colors[(int)ImGuiCol.Text];
        textColor = textColor.Fade(style.Alpha);

        var isInsideRecursiveToggle = _recursiveToggleLevel >= 0;
        if (isInsideRecursiveToggle && _recursiveToggleOpens)
            ImGui.SetNextItemOpen(true, ImGuiCond.Always);

        // ImGui draws its triangle in the text color, so hide both and draw chevron and label ourselves.
        ImGui.PushStyleColor(ImGuiCol.Text, Vector4.Zero);
        var isOpen = ImGui.TreeNodeEx(label);
        ImGui.PopStyleColor();
        var nodeId = ImGui.GetItemID();

        if (!isInsideRecursiveToggle && ImGui.IsItemToggledOpen() && ImGui.GetIO().KeyCtrl)
        {
            _recursiveToggleLevel = _openTreeNodeCount;
            _recursiveToggleOpens = isOpen;
            if (!isOpen)
            {
                // Stay open for this frame, so the open descendants are visited and close themselves in EndTreeNode.
                ImGui.GetStateStorage().SetInt(nodeId, 1);
                ImGui.TreePush(label.ToString());
                isOpen = true;
            }
        }

        var itemMin = ImGui.GetItemRectMin();
        var rowHeight = ImGui.GetItemRectSize().Y;
        var fontSize = ImGui.GetFontSize();
        var padding = style.FramePadding;
        var drawList = ImGui.GetWindowDrawList();

        // The chevron takes the column ImGui reserves for its triangle, so labels and hit areas stay where they were.
        var chevron = isOpen ? Icon.ChevronDown : Icon.ChevronRight;
        Icons.GetGlyphDefinition(chevron, out _, out var chevronSize);
        var chevronCenterX = itemMin.X + padding.X + fontSize * 0.5f;
        var chevronPos = new Vector2(chevronCenterX - chevronSize.X * 0.5f,
                                     itemMin.Y + (rowHeight - chevronSize.Y) * 0.5f).Floor();
        Icons.DrawIconAtScreenPosition(chevron, chevronPos, drawList, textColor.Fade(0.6f));

        drawList.AddText(new Vector2(itemMin.X + fontSize + padding.X * 2, itemMin.Y + padding.Y), textColor, label);

        if (isOpen)
        {
            if (_openTreeNodeCount < _openTreeNodes.Length)
            {
                _openTreeNodes[_openTreeNodeCount] = new OpenTreeNode(nodeId,
                                                                      new Vector2(MathF.Floor(chevronCenterX - _guideOffset.X * T3Ui.UiScaleFactor),
                                                                                  MathF.Floor(itemMin.Y + rowHeight - _guideOffset.Y * T3Ui.UiScaleFactor)));
            }

            _openTreeNodeCount++;
        }

        return isOpen;
    }

    /// <summary>Closes a node opened by <see cref="BeginTreeNode"/> and draws the guide line along its children.</summary>
    public static void EndTreeNode()
    {
        ImGui.TreePop();
        if (_openTreeNodeCount == 0)
            return;

        _openTreeNodeCount--;
        var level = _openTreeNodeCount;
        var isTracked = level < _openTreeNodes.Length;

        if (_recursiveToggleLevel >= 0 && level >= _recursiveToggleLevel)
        {
            if (!_recursiveToggleOpens && isTracked)
                ImGui.GetStateStorage().SetInt(_openTreeNodes[level].Id, 0);

            if (level == _recursiveToggleLevel)
                _recursiveToggleLevel = -1;
        }

        if (!isTracked)
            return;

        var start = _openTreeNodes[level].GuideStart;
        var endY = ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y - _guideOffset.Y * T3Ui.UiScaleFactor;
        if (endY <= start.Y)
            return;

        var thickness = MathF.Max(1, MathF.Round(T3Ui.UiScaleFactor));
        ImGui.GetWindowDrawList().AddLine(start, new Vector2(start.X, MathF.Floor(endY)), UiColors.Text.Fade(0.15f), thickness);
    }

    /** How far guide lines sit left of the chevron's center and above the row edges, so they line up with the chevron's ink. */
    private static readonly Vector2 _guideOffset = new(1, 3);

    /** The currently open tree nodes, outermost first. Deeper nodes than this draw no guide and don't toggle recursively. */
    private static readonly OpenTreeNode[] _openTreeNodes = new OpenTreeNode[64];

    private static int _openTreeNodeCount;

    /** Nesting level of the node whose subtree a ctrl+click is expanding or collapsing, or -1. */
    private static int _recursiveToggleLevel = -1;

    private static bool _recursiveToggleOpens;
}
