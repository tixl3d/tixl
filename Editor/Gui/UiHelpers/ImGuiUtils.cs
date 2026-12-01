#nullable enable
using ImGuiNET;

namespace T3.Editor.Gui.UiHelpers;

/// <summary>
/// Small helpers for working around ImGui quirks.
/// </summary>
internal static class ImGuiUtils
{
    /// <summary>
    /// Resets the cursor to <see cref="ImGui.GetCursorStartPos"/> so the
    /// "SetCursorPos extends parent boundaries" assertion (added in ImGui 1.91)
    /// passes at the next <c>End*</c> call.
    /// <para>
    /// Why it's needed: any scope that calls <c>SetCursorPos*</c> sets an
    /// internal <c>IsSetPos</c> flag which is checked at <c>End/EndChild/EndGroup</c>.
    /// Because <c>ItemSize</c> always advances the cursor by an extra
    /// <c>ItemSpacing.y</c> beyond <c>CursorMaxPos</c>, the check fails after
    /// any normal item submission. Resetting the cursor to the content start
    /// position (which is by definition <see cref="ImGui.GetCursorStartPos"/>)
    /// is always within bounds and silences the assert.
    /// </para>
    /// <para>
    /// Call this immediately before <c>End/EndChild/EndGroup</c> in any scope
    /// that uses <c>SetCursorPos*</c>.
    /// </para>
    /// </summary>
    public static void ResetCursorForExtentCheck()
    {
        ImGui.SetCursorPos(ImGui.GetCursorStartPos());
    }

    /// <summary>
    /// Returns the screen area for a drop-down list of <paramref name="listSize"/> attached to an item. It opens
    /// below the item, or above it when the window has no room below. Where neither side fits, it takes the
    /// roomier side and gets shorter. It is also shifted left to stay inside the window.
    /// </summary>
    public static ImRect PlaceDropDownList(Vector2 itemMin, Vector2 itemMax, Vector2 listSize)
    {
        var viewport = ImGui.GetMainViewport();
        var windowMin = viewport.Pos;
        var windowMax = viewport.Pos + viewport.Size;

        var spaceBelow = windowMax.Y - itemMax.Y;
        var spaceAbove = itemMin.Y - windowMin.Y;

        float top;
        float height;
        if (listSize.Y <= spaceBelow || spaceBelow >= spaceAbove)
        {
            height = MathF.Min(listSize.Y, spaceBelow);
            top = itemMax.Y;
        }
        else
        {
            height = MathF.Min(listSize.Y, spaceAbove);
            top = itemMin.Y - height;
        }

        var left = MathF.Floor(MathF.Max(MathF.Min(itemMin.X, windowMax.X - listSize.X), windowMin.X));
        top = MathF.Floor(top);
        return new ImRect(new Vector2(left, top), new Vector2(left + listSize.X, top + height));
    }
}
