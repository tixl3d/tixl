#nullable enable
using ImGuiNET;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;

namespace T3.Editor.Gui.Windows;

/// <summary>
/// Lists every glyph in the icon atlas so an icon can be picked by sight: hovering shows its enum name and
/// clicking copies the <c>Icon.Name</c> reference for pasting into code.
/// </summary>
internal sealed class IconViewerWindow : Window
{
    public IconViewerWindow()
    {
        Config.Title = "Icon Viewer";
        MenuTitle = "Icon Viewer";
        WindowSizeOverride = new Vector2(760, 620);
        WindowPaddingOverride = new Vector2(7);

        BuildEntries();
    }

    internal override List<Window> GetInstances() => [];

    protected override void DrawContent()
    {
        CustomComponents.HelpText("Hover an icon to see its name. Click it to copy the reference to the clipboard.");

        DrawFilterRow();
        FormInputs.AddVerticalSpace(4);

        ImGui.BeginChild("iconGrid", Vector2.Zero, ImGuiChildFlags.None, ImGuiWindowFlags.NoBackground);
        DrawGrid();
        ImGui.EndChild();
    }

    private void DrawFilterRow()
    {
        ImGui.SetNextItemWidth(240 * T3Ui.UiScaleFactor);
        if (ImGui.InputTextWithHint("##iconFilter", "Filter icons...", ref _filter, 128))
            RefreshFilteredEntries();

        CustomComponents.TooltipForLastItem("Matches any part of an icon's name.");

        ImGui.SameLine();
        CustomComponents.StylizedText(_countText, Fonts.FontSmall, UiColors.TextMuted);
    }

    private void DrawGrid()
    {
        if (_filteredIndices.Count == 0)
        {
            CustomComponents.HelpText("No icon names match the filter.");
            return;
        }

        var scale = T3Ui.UiScaleFactor;
        var cellSize = new Vector2(36 * scale);
        var spacing = 4 * scale;
        var columns = Math.Max(1, (int)((ImGui.GetContentRegionAvail().X + spacing) / (cellSize.X + spacing)));

        for (var index = 0; index < _filteredIndices.Count; index++)
        {
            var entry = _entries[_filteredIndices[index]];
            if (index % columns != 0)
                ImGui.SameLine(0, spacing);

            if (CustomComponents.IconButton(entry.Icon, cellSize))
                CopyIconReference(entry);

            CustomComponents.TooltipForLastItem(entry.QualifiedName, "Click to copy");
        }
    }

    private static void CopyIconReference(in IconEntry entry)
    {
        ImGui.SetClipboardText(entry.QualifiedName);
        ActionToast.Show($"{{Copied {entry.QualifiedName}}} to clipboard", Icon.CopyToClipboard);
    }

    /// <summary>
    /// The atlas is the source of truth for which glyphs exist, so a new entry there shows up here without
    /// a second list to maintain. Enum members without an atlas slot (unused placeholders) are skipped.
    /// </summary>
    private void BuildEntries()
    {
        for (var index = 0; index < Icons.CustomIcons.Length; index++)
        {
            var icon = (Icon)Icons.CustomIcons[index].Char;
            if (icon == Icon.None)
                continue;

            var name = icon.ToString();
            _entries.Add(new IconEntry(icon, name, "Icon." + name));
        }

        RefreshFilteredEntries();
    }

    private void RefreshFilteredEntries()
    {
        _filteredIndices.Clear();
        for (var index = 0; index < _entries.Count; index++)
        {
            if (_filter.Length == 0 || _entries[index].Name.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0)
                _filteredIndices.Add(index);
        }

        _countText = _filter.Length == 0
                         ? $"{_entries.Count} icons"
                         : $"{_filteredIndices.Count} of {_entries.Count} icons";
    }

    private readonly record struct IconEntry(Icon Icon, string Name, string QualifiedName);

    private readonly List<IconEntry> _entries = [];
    private readonly List<int> _filteredIndices = [];
    private string _filter = string.Empty;
    private string _countText = string.Empty;
}
