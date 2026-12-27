using ImGuiNET;
using SilkWindows;
using T3.Core.DataTypes.Vector;
using T3.Core.Utils;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.Styling.Markdown;

namespace T3.Editor.SystemUi;

/// <summary>
/// Draws message boxes with the editor's Markdown and call-to-action buttons. Operator links show but don't
/// navigate: the box is modal, so the editor behind it can't follow them.
/// </summary>
internal sealed class EditorMessageBoxLook : IMessageBoxLook
{
    public void DrawMarkdown(string markdown) => _markdown.Draw(markdown);

    public Vector2 GetButtonSize(string label) => CustomComponents.GetCtaButtonSize(label);

    public bool DrawButton(string label, bool isPrimary)
    {
        return CustomComponents.DrawCtaButton(label, Icon.None,
                                              isPrimary ? CustomComponents.ButtonStates.Activated : CustomComponents.ButtonStates.Default);
    }

    public bool DrawCopyButton(Vector2 size)
    {
        var clicked = CustomComponents.IconButton(Icon.CopyToClipboard, size, Color.Transparent);

        // Icons only come in whole multiples of their size, which is too small next to the large buttons at scales in between.
        Icons.GetGlyphDefinition(Icon.CopyToClipboard, out _, out var nativeSize);
        var iconSize = nativeSize * MathF.Max(1, Fonts.FontNormal.FontSize * CopyIconSizeInFontSizes / nativeSize.Y);
        var center = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) * 0.5f;
        Icons.DrawIconAtScreenPosition(Icon.CopyToClipboard,
                                       (center - iconSize * 0.5f).Floor(),
                                       iconSize.Floor(),
                                       ImGui.GetWindowDrawList(),
                                       ImGui.IsItemHovered() ? UiColors.ForegroundFull : UiColors.TextMuted);
        return clicked;
    }

    private const float CopyIconSizeInFontSizes = 1.25f;

    private readonly MarkdownView _markdown = new(new MarkdownView.Options());
}
