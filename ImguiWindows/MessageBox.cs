using System.Numerics;
using ImGuiNET;

namespace SilkWindows;

/// <summary>
/// The message box's content, independent of the window system that shows it: the title as a heading, the first
/// paragraph emphasized, the rest of the message scrolling above a row of buttons that always stays in view.
/// With details, the first paragraph takes the place of the heading and the details start collapsed.
/// </summary>
public sealed class MessageBox<T> : IImguiDrawer<T>
{
    /// <param name="look">Draws the message as Markdown and the buttons in the host's style. Without one the
    /// message is wrapped plain text with ImGui buttons.</param>
    /// <param name="details">Plain text. Tabs split a line into segments that are drawn muted, bold, faint, muted and
    /// faint, in this order.</param>
    /// <param name="clipboardText">Copied in place of the message.</param>
    public MessageBox(string message, T[]? buttons, Func<T, string>? toString, IMessageBoxLook? look = null, string? details = null,
                      string? clipboardText = null)
    {
        if (buttons == null || buttons.Length == 0)
        {
            buttons = [];
        }

        toString ??= item => item!.ToString()!;
        _clipboardText = clipboardText ?? message;
        _detailLines = string.IsNullOrWhiteSpace(details) ? [] : ParseDetails(details);
        _look = look;
        _buttons = buttons;
        _buttonLabels = buttons.Select(button => toString(button)).ToArray();
        SplitLeadParagraph(message, out _leadParagraph, out _remainingMessage);
        _plainRemainingMessage = _remainingMessage.Replace("**", string.Empty).Replace("`", string.Empty);
    }

    public void Init()
    {
    }

    public void OnRender(string windowName, double deltaSeconds, ImFonts fonts)
    {
        // The buttons are measured first: the message scrolls in what remains, so they can never be pushed out.
        ImGui.PushFont(fonts.Regular);
        var style = ImGui.GetStyle();
        var availableWidth = ImGui.GetContentRegionAvail().X;
        var buttonRowHeight = ButtonHeight(style);
        var copyButtonSize = CopyButtonSize(buttonRowHeight, style);
        var buttonsWidth = availableWidth - copyButtonSize.X - style.ItemSpacing.X;
        var buttonRows = MeasureButtonRows(buttonsWidth, style);
        var footerPadding = style.WindowPadding.Y;
        var footerHeight = buttonRows * buttonRowHeight + (buttonRows - 1) * style.ItemSpacing.Y + footerPadding * 2 + style.ItemSpacing.Y;
        ImGui.PopFont();

        var messageFlags = _detailLines.Length > 0 ? ImGuiWindowFlags.HorizontalScrollbar : ImGuiWindowFlags.None;
        if (ImGui.BeginChild("message", new Vector2(0, -footerHeight), ImGuiChildFlags.None, messageFlags))
        {
            DrawMessage(windowName, fonts, style);
        }

        ImGui.EndChild();

        ImGui.Dummy(new Vector2(0, footerPadding));
        ImGui.PushFont(fonts.Regular);
        var rowStart = ImGui.GetCursorPos();
        ImGui.SetCursorPosY(rowStart.Y + Math.Max(buttonRows - 1, 0) * (buttonRowHeight + style.ItemSpacing.Y));
        DrawCopyButton(copyButtonSize, style);
        ImGui.SetCursorPos(rowStart + new Vector2(copyButtonSize.X + style.ItemSpacing.X, 0));
        DrawButtons(buttonsWidth, style);
        ImGui.PopFont();
    }

    private void DrawMessage(string title, ImFonts fonts, ImGuiStylePtr style)
    {
        if (_detailLines.Length > 0)
        {
            DrawMessageWithDetails(fonts, style);
        }
        else if (_look != null)
        {
            _composedMarkdown ??= ComposeMarkdown(title);
            _look.DrawMarkdown(_composedMarkdown);
        }
        else
        {
            ImGui.PushTextWrapPos(ImGui.GetContentRegionAvail().X);
            ImGui.PushFont(fonts.Large);
            ImGui.TextWrapped(title);
            ImGui.PopFont();
            ImGui.Spacing();

            ImGui.PushFont(fonts.Bold);
            ImGui.TextWrapped(_leadParagraph);
            ImGui.PopFont();

            if (_remainingMessage.Length > 0)
            {
                ImGui.Spacing();
                ImGui.PushFont(fonts.Regular);
                ImGui.TextWrapped(_remainingMessage);
                ImGui.PopFont();
            }

            ImGui.PopTextWrapPos();
        }

    }

    private void DrawMessageWithDetails(ImFonts fonts, ImGuiStylePtr style)
    {
        DrawWrapped(_leadParagraph, fonts.Large);
        ImGui.Spacing();

        if (_look != null)
        {
            _look.DrawMarkdown(_remainingMessage);
        }
        else
        {
            DrawWrapped(_plainRemainingMessage, fonts.Regular);
        }

        ImGui.Dummy(new Vector2(0, ImGui.GetFontSize() * 0.5f));
        ImGui.PushFont(fonts.Regular);
        if (ImGui.TreeNodeEx("Show details", ImGuiTreeNodeFlags.NoTreePushOnOpen))
        {
            DrawDetails(fonts, style);
        }

        ImGui.PopFont();
    }

    private void DrawDetails(ImFonts fonts, ImGuiStylePtr style)
    {
        // The background depends on the size of the text, so it is added afterwards on a channel below.
        var padding = new Vector2(style.IndentSpacing * 0.5f);
        var min = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var drawList = ImGui.GetWindowDrawList();
        drawList.ChannelsSplit(2);
        drawList.ChannelsSetCurrent(1);

        ImGui.SetCursorScreenPos(min + padding);
        ImGui.BeginGroup();
        foreach (var segments in _detailLines)
        {
            if (segments.Length > 1)
                DrawSegments(segments, fonts);
            else if (segments[0].Length == 0)
                ImGui.Dummy(new Vector2(0, ImGui.GetFontSize() * 0.4f));
            else
                DrawWrapped(segments[0], fonts.Regular);
        }

        ImGui.EndGroup();
        var max = ImGui.GetItemRectMax() + padding;
        max.X = MathF.Max(max.X, min.X + width);

        drawList.ChannelsSetCurrent(0);
        drawList.AddRectFilled(min, max, ImGui.GetColorU32(ImGuiCol.Text, DetailsBackgroundOpacity), padding.X * 0.5f);
        drawList.ChannelsMerge();

        // Lets the message scroll to the end of the background
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(max - min);
    }

    /** Drawn in one line, however long it is. */
    private static void DrawSegments(string[] segments, ImFonts fonts)
    {
        var isFirst = true;
        for (var index = 0; index < segments.Length; index++)
        {
            if (segments[index].Length == 0)
                continue;

            if (!isFirst)
                ImGui.SameLine(0, 0);

            isFirst = false;
            var opacity = _segmentOpacities[Math.Min(index, _segmentOpacities.Length - 1)];
            ImGui.PushFont(opacity >= 1 ? fonts.Bold : fonts.Regular);
            ImGui.PushStyleColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.Text, opacity));
            ImGui.TextUnformatted(segments[index]);
            ImGui.PopStyleColor();
            ImGui.PopFont();
        }
    }

    /** Unlike ImGui.TextWrapped this doesn't take the text as a format string, so exception messages may contain percent signs. */
    private static void DrawWrapped(string text, ImFontPtr font)
    {
        ImGui.PushFont(font);
        ImGui.PushTextWrapPos(0);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
        ImGui.PopFont();
    }

    /** The segments of each line. */
    private static string[][] ParseDetails(string details)
    {
        var lines = details.Replace("\r\n", "\n").Trim('\n').Split('\n');
        var result = new string[lines.Length][];
        for (var index = 0; index < lines.Length; index++)
        {
            result[index] = lines[index].Split('\t');
        }

        return result;
    }

    /** The lead paragraph is only made bold when that can't collide with formatting of its own. */
    private string ComposeMarkdown(string title)
    {
        var canEmbolden = _leadParagraph.Length > 0 && !_leadParagraph.Contains('\n') && !_leadParagraph.Contains('*');
        var lead = canEmbolden ? $"**{_leadParagraph}**" : _leadParagraph;
        return _remainingMessage.Length > 0
                   ? $"# {title}\n\n{lead}\n\n{_remainingMessage}"
                   : $"# {title}\n\n{lead}";
    }

    private static void SplitLeadParagraph(string message, out string lead, out string remaining)
    {
        var normalized = message.Replace("\r\n", "\n").Trim();
        var split = normalized.IndexOf("\n\n", StringComparison.Ordinal);
        if (split < 0)
        {
            lead = normalized;
            remaining = string.Empty;
            return;
        }

        lead = normalized[..split].Trim();
        remaining = normalized[(split + 2)..].Trim();
    }

    private void DrawCopyButton(Vector2 size, ImGuiStylePtr style)
    {
        var clicked = _look?.DrawCopyButton(size) ?? ImGui.Button(CopyLabel, size);
        if (clicked)
            ImGui.SetClipboardText(_clipboardText);

        var originalHoverFlags = style.HoverFlagsForTooltipMouse;
        style.HoverFlagsForTooltipMouse = ImGuiHoveredFlags.DelayNone;
        if (ImGui.BeginItemTooltip())
        {
            ImGui.TextUnformatted("Copy to clipboard\n\n"
                                  + "Make sure to paste somewhere before closing the window,\n"
                                  + "as some events copy text to the clipboard and can overwrite it.");
            ImGui.EndTooltip();
        }

        style.HoverFlagsForTooltipMouse = originalHoverFlags;
    }

    private Vector2 CopyButtonSize(float rowHeight, ImGuiStylePtr style)
    {
        return _look != null
                   ? new Vector2(rowHeight)
                   : new Vector2(ImGui.CalcTextSize(CopyLabel).X + style.FramePadding.X * 2, rowHeight);
    }

    /** Right-aligned in one row; buttons that do not fit wrap to the next row instead of leaving the window. */
    private void DrawButtons(float availableWidth, ImGuiStylePtr style)
    {
        // Later rows start at the window's edge, so every row is placed from the first one's start.
        var rowStart = ImGui.GetCursorPosX();
        var rowWidth = 0f;
        var rowFirstIndex = 0;

        for (var index = 0; index < _buttons.Length; index++)
        {
            var width = ButtonWidth(index, style);
            var startsNewRow = index > rowFirstIndex && rowWidth + ButtonSpacing(style) + width > availableWidth;
            if (startsNewRow)
            {
                rowFirstIndex = index;
                rowWidth = 0;
            }

            if (index == rowFirstIndex)
            {
                // Right-align the row that starts here.
                ImGui.SetCursorPosX(rowStart + availableWidth - RowWidth(index, availableWidth, style));
            }
            else
            {
                ImGui.SameLine(0, ButtonSpacing(style));
            }

            rowWidth += (index > rowFirstIndex ? ButtonSpacing(style) : 0) + width;

            ImGui.PushID(index);
            var isPrimary = index == 0;
            var clicked = _look != null
                              ? _look.DrawButton(_buttonLabels[index], isPrimary)
                              : ImGui.Button(_buttonLabels[index], new Vector2(width, 0));
            if (clicked)
            {
                _result ??= _buttons[index];
            }

            ImGui.PopID();
        }
    }

    private int MeasureButtonRows(float availableWidth, ImGuiStylePtr style)
    {
        var rows = _buttons.Length > 0 ? 1 : 0;
        var rowWidth = 0f;
        for (var index = 0; index < _buttons.Length; index++)
        {
            var width = ButtonWidth(index, style);
            if (rowWidth > 0 && rowWidth + ButtonSpacing(style) + width > availableWidth)
            {
                rows++;
                rowWidth = 0;
            }

            rowWidth += (rowWidth > 0 ? ButtonSpacing(style) : 0) + width;
        }

        return rows;
    }

    /** Width of the row that starts with the given button, as far as it fits. */
    private float RowWidth(int firstIndex, float availableWidth, ImGuiStylePtr style)
    {
        var rowWidth = 0f;
        for (var index = firstIndex; index < _buttons.Length; index++)
        {
            var width = ButtonWidth(index, style);
            var next = rowWidth + (index > firstIndex ? ButtonSpacing(style) : 0) + width;
            if (index > firstIndex && next > availableWidth)
                break;

            rowWidth = next;
        }

        return rowWidth;
    }

    /** Large buttons need a wider gap than the style's item spacing to read as separate. */
    private static float ButtonSpacing(ImGuiStylePtr style) => MathF.Max(style.ItemSpacing.X, ImGui.GetFontSize() * 0.75f);

    /** Sized to the label, but plain ImGui buttons never narrower than a comfortable click target. */
    private float ButtonWidth(int index, ImGuiStylePtr style)
    {
        if (_look != null)
            return _look.GetButtonSize(_buttonLabels[index]).X;

        var labelWidth = ImGui.CalcTextSize(_buttonLabels[index]).X + style.FramePadding.X * 4;
        return MathF.Max(labelWidth, ImGui.GetFontSize() * MinButtonWidthInFontSizes);
    }

    private float ButtonHeight(ImGuiStylePtr style)
    {
        var height = ImGui.GetFrameHeight();
        if (_look == null)
            return height;

        foreach (var label in _buttonLabels)
        {
            height = MathF.Max(height, _look.GetButtonSize(label).Y);
        }

        return height;
    }

    public void OnWindowUpdate(double deltaSeconds, out bool shouldClose)
    {
        shouldClose = _result != null;
    }
    
    public void OnClose()
    {
    }
    
    public void OnFileDrop(string[] filePaths)
    {
        // do nothing - drag and drop could be supported by another window!
    }
    
    public void OnWindowFocusChanged(bool changedTo)
    {
        // do nothing
    }
    
    public T Result => _result!;
    
    private T? _result;
    private readonly T[] _buttons;
    private readonly string[] _buttonLabels;
    private const string CopyLabel = "Copy";
    private const float MinButtonWidthInFontSizes = 6;
    private const float DetailsBackgroundOpacity = 0.06f;
    private static readonly float[] _segmentOpacities = [0.6f, 1, 0.35f, 0.6f, 0.35f];
    private readonly string _clipboardText;
    private readonly string[][] _detailLines;
    private readonly string _leadParagraph;
    private readonly string _remainingMessage;
    private readonly string _plainRemainingMessage;
    private readonly IMessageBoxLook? _look;
    private string? _composedMarkdown;
}