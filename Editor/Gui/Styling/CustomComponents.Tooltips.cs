using ImGuiNET;
using T3.Core.DataTypes.Vector;

namespace T3.Editor.Gui.Styling;

internal static partial class CustomComponents
{
    /// <summary>
    /// This needs to be called once a frame
    /// </summary>
    public static void BeginFrame()
    {
        var frameDuration = 1 / ImGui.GetIO().Framerate;
        if (FrameStats.Last.SomethingWithTooltipHovered)
        {
            _toolTipHoverDelay -= frameDuration;
            _timeSinceTooltipHover = 0;
        }
        else
        {
            _timeSinceTooltipHover += frameDuration;
            if (_timeSinceTooltipHover > 0.2)
                _toolTipHoverDelay = 0.6f;
        }
    }    
    
    public static void TooltipForLastItem(Color color, string message, string additionalNotes = null, bool useHoverDelay = true)
    {
        if (!ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            return;

        DrawTooltip(color, message, additionalNotes, useHoverDelay);
    }

    /// <summary>
    /// For menu items: opens beside the menu instead of at the mouse, where it would cover the item it explains and
    /// the ones below. Uses the left side where the right one has no space.
    /// </summary>
    internal static void TooltipBesideLastItem(string message)
    {
        if (!ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            return;

        FrameStats.Current.SomethingWithTooltipHovered = true;
        if (_toolTipHoverDelay > 0)
            return;

        const float wrapWidth = 300;
        var gap = 4 * T3Ui.UiScaleFactor;
        var menuMin = ImGui.GetWindowPos();
        var menuMaxX = menuMin.X + ImGui.GetWindowWidth();
        var viewport = ImGui.GetWindowViewport();
        var fitsRight = menuMaxX + gap + (wrapWidth + 20) * T3Ui.UiScaleFactor < viewport.Pos.X + viewport.Size.X;
        var y = ImGui.GetItemRectMin().Y;
        ImGui.SetNextWindowPos(new Vector2(fitsRight ? menuMaxX + gap : menuMin.X - gap, y), ImGuiCond.Always, new Vector2(fitsRight ? 0 : 1, 0));

        BeginTooltip(wrapWidth);
        ImGui.TextColored(UiColors.Text, message);
        ImGui.PopTextWrapPos();
        EndTooltip();
    }

    /// <summary>For things drawn without an ImGui item. Call every frame while hovered, so the hover delay can pass.</summary>
    internal static void DrawTooltip(Color color, string message, string additionalNotes = null, bool useHoverDelay = true)
    {
        FrameStats.Current.SomethingWithTooltipHovered = true;
        if (!useHoverDelay)
            _toolTipHoverDelay = 0;

        if (_toolTipHoverDelay > 0)
            return;

        BeginTooltip();
        ImGui.TextColored(color, message);
        if (!string.IsNullOrEmpty(additionalNotes))
        {
            ImGui.TextColored(color.Fade(0.7f), additionalNotes);
        }

        ImGui.PopTextWrapPos();

        EndTooltip();
    }

    /** Should be used for drawing consistently styled tooltips. <paramref name="wrapPos"/> is scaled with the UI. */
    public static bool BeginTooltip(float wrapPos = 300)
    {
        var isHovered = false;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(6, 6));
        isHovered = ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(wrapPos * T3Ui.UiScaleFactor);
        return isHovered;
    }

    public static void EndTooltip()
    {
        ImGui.EndTooltip();
        ImGui.PopStyleVar();
    }

    public static void TooltipForLastItem(Action drawContent, bool useHoverDelay = true)
    {
        // A disabled item is exactly the one whose tooltip has to say why.
        if (!ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            return;

        FrameStats.Current.SomethingWithTooltipHovered = true;
        if (!useHoverDelay)
            _toolTipHoverDelay = 0;

        if (_toolTipHoverDelay > 0)
            return;

        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(6, 6));
        ImGui.BeginTooltip();

        drawContent.Invoke();

        ImGui.EndTooltip();
        ImGui.PopStyleVar();
    }

    public static void TooltipForLastItem(string message, string additionalNotes = null, bool useHoverDelay = true)
    {
        TooltipForLastItem(UiColors.Text, message, additionalNotes, useHoverDelay);
    }

    private static double _toolTipHoverDelay;
    private static double _timeSinceTooltipHover;
}