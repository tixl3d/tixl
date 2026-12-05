#nullable enable
using System.IO;
using System.Text.RegularExpressions;
using ImGuiNET;
using T3.Core.DataTypes.Vector;
using T3.Core.Model;
using T3.Core.Utils;
using T3.Editor.Compilation;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.UiModel;

namespace T3.Editor.Gui.Dialogs;

/// <summary>
/// Edits what describes a project as a whole, from the Hub's context menu: the fields Share Project and the extension
/// registry read (title, description, licence, extension id) and the projects and extensions it depends on.
/// Everything is written to the project file on Apply; none of it needs a recompile.
/// </summary>
internal sealed partial class ProjectPropertiesDialog : ModalDialog
{
    internal void ShowNextFrame(EditableSymbolProject project)
    {
        _projectFolder = project.Folder;
        _projectName = project.DisplayName;
        var projectFile = project.CsProjectFile;
        _fileName = projectFile.Name;
        _title = projectFile.Title ?? string.Empty;
        _description = projectFile.GetPackageProperty(PropertyType.Description) ?? string.Empty;
        _licence = projectFile.GetPackageProperty(PropertyType.PackageLicenseExpression) ?? string.Empty;
        _extensionId = projectFile.GetPackageProperty(PropertyType.TixlExtensionId) ?? string.Empty;
        _rootNamespace = projectFile.RootNamespace;
        _versionLabel = projectFile.VersionString;
        _dependencies.Clear();
        _dependencies.AddRange(projectFile.GetDependencies());
        _errorMessage = null;

        // Flush modified symbols so the scan sees the current graph
        T3Ui.Save(false);
        Refresh(project);
        ShowNextFrame();
    }

    public void Draw()
    {
        DialogSize = new Vector2(620, 520);
        if (BeginDialog("Project properties"))
        {
            if (!TryGetProject(out var project))
            {
                ImGui.TextColored(UiColors.StatusError, "The project is no longer loaded.");
                AlignCtaButtons("Close");
                if (CustomComponents.DrawCtaButton("Close"))
                    ImGui.CloseCurrentPopup();
            }
            else
            {
                DrawForm(project);
            }

            EndDialogContent();
        }

        EndDialog();
    }

    private void DrawForm(EditableSymbolProject project)
    {
        FormInputs.SetCursorToParameterEdit();
        CustomComponents.StylizedText(_projectName, Fonts.FontBold, UiColors.Text);

        FormInputs.AddStringInput("Title", ref _title, _fileName, null,
                                  "Shown in the project list, in Settings > Extensions and in shared project files.");

        FormInputs.DrawInputLabel("Description");
        var descriptionSize = new Vector2(FormInputs.GetAvailableInputSize(null, false, true).X, 60 * T3Ui.UiScaleFactor);
        ImGui.InputTextMultiline("##description", ref _description, 2000, descriptionSize);

        FormInputs.AddStringInputWithSuggestions("Licence", ref _licence, _licenceSuggestions, "e.g. CC-BY-4.0", null,
                                                 "An SPDX licence expression. Users see it before they install a shared project.");

        var extensionIdWarning = string.IsNullOrEmpty(_extensionId) || ExtensionIdPattern().IsMatch(_extensionId)
                                     ? null
                                     : "Use <owner>.<Name>, e.g. pixtur.ExamplesByPixtur";
        FormInputs.AddStringInput("Extension Id", ref _extensionId, _rootNamespace, extensionIdWarning,
                                  "The id the project is shared and depended on under. Set it once before sharing: "
                                  + "projects that depend on this one refer to it by this id.");

        FormInputs.DrawInputLabel("Version");
        ImGui.TextColored(UiColors.TextMuted, _versionLabel);
        CustomComponents.TooltipForLastItem("Raised with the version buttons of Share Project.");

        FormInputs.AddVerticalSpace();
        DrawDependencyList(project);

        FormInputs.AddVerticalSpace();
        if (_errorMessage != null)
        {
            FormInputs.SetCursorToParameterEdit();
            ImGui.TextColored(UiColors.StatusError, _errorMessage);
        }

        AlignCtaButtons("Cancel", "Apply");
        if (CustomComponents.DrawCtaButton("Cancel", Icon.None, CustomComponents.ButtonStates.Default))
            ImGui.CloseCurrentPopup();

        ImGui.SameLine();
        if (CustomComponents.DrawCtaButton("Apply", isEnabled: extensionIdWarning == null) && TryApply(project))
            ImGui.CloseCurrentPopup();
    }

    /// <summary>
    /// The declared dependencies and, below them, what the graph uses without declaring it, as list rows over the
    /// full dialog width with the section title and an add button above them.
    /// </summary>
    private void DrawDependencyList(EditableSymbolProject project)
    {
        var scale = T3Ui.UiScaleFactor;
        ImGui.SetCursorPosX(ImGui.GetCursorStartPos().X);
        var listScreenX = ImGui.GetCursorScreenPos().X;
        var listWidth = ImGui.GetContentRegionAvail().X;

        ImGui.AlignTextToFramePadding();
        CustomComponents.StylizedText("Dependencies", Fonts.FontBold, UiColors.TextMuted);
        var addWidth = ImGui.CalcTextSize(AddLabel).X + ImGui.GetStyle().FramePadding.X * 2;
        ImGui.SameLine(listScreenX + listWidth - addWidth - ImGui.GetWindowPos().X);
        if (ImGui.Button(AddLabel))
            ImGui.OpenPopup(AddPopupId);

        CustomComponents.TooltipForLastItem("Declare another loaded project or extension.");
        DrawAddPopup(project);
        FormInputs.AddVerticalSpace(4);

        var drawList = ImGui.GetWindowDrawList();
        var rowHeight = FormInputs.ListRowHeight;
        var rowStride = rowHeight + MathF.Round(RowGap * scale);
        var y = MathF.Floor(ImGui.GetCursorScreenPos().Y);

        var removeIndex = -1;
        for (var index = 0; index < _rows.Count; index++)
        {
            ref readonly var row = ref System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_rows)[index];
            if (DrawRow(drawList, index, new Vector2(listScreenX, y), listWidth, rowHeight, row, Icon.Trash, "Remove this dependency"))
                removeIndex = index;

            y += rowStride;
        }

        if (_rows.Count == 0)
        {
            y = DrawNote(new Vector2(listScreenX, y), "None. Everything that ships with TiXL is always available.");
        }

        SymbolPackage? toAdd = null;
        if (_undeclared.Count > 0)
        {
            y = DrawNote(new Vector2(listScreenX, y + MathF.Round(4 * scale)), "Used but not declared");
            for (var index = 0; index < _undeclared.Count; index++)
            {
                var (package, row) = _undeclared[index];
                if (DrawRow(drawList, 1000 + index, new Vector2(listScreenX, y), listWidth, rowHeight, row, Icon.Plus, "Declare as dependency"))
                    toAdd = package;

                y += rowStride;
            }
        }

        // An ImGui window's extent must not rest on a bare cursor set, so the end of the list is claimed with an item
        ImGui.SetCursorScreenPos(new Vector2(listScreenX, y));
        ImGui.Dummy(Vector2.Zero);

        if (removeIndex >= 0)
        {
            _dependencies.RemoveAt(removeIndex);
            Refresh(project);
        }
        else if (toAdd != null)
        {
            AddDependency(project, toAdd);
        }
    }

    /// <summary>
    /// One list row: status icon, title and a smaller detail on the title's baseline, all centered on the row, and an
    /// icon button at the right end. Returns true when the button was clicked.
    /// </summary>
    private static bool DrawRow(ImDrawListPtr drawList, int id, Vector2 position, float width, float rowHeight, in Row row,
                                Icon actionIcon, string actionTooltip)
    {
        var scale = T3Ui.UiScaleFactor;
        ImGui.PushID(id);
        var rowMin = position.Floor();
        var rowMax = rowMin + new Vector2(width, rowHeight).Floor();
        FormInputs.DrawListRowBackground(drawList, rowMin, rowMax, isDragging: false, drawGrip: false);

        ImGui.SetCursorScreenPos(rowMin);
        ImGui.InvisibleButton("##row", new Vector2(MathF.Max(width - rowHeight, 1), rowHeight));
        CustomComponents.TooltipForLastItem(row.Tooltip);

        var padding = MathF.Round(6 * scale);
        var iconPos = new Vector2(rowMin.X + padding, rowMin.Y + (rowHeight - Icons.FontSize) / 2).Floor();
        Icons.DrawIconAtScreenPosition(row.Icon, iconPos, drawList, row.IconColor);

        drawList.PushClipRect(rowMin, new Vector2(rowMax.X - rowHeight, rowMax.Y), true);
        var textX = iconPos.X + Icons.FontSize + padding;
        var titleTop = MathF.Floor(rowMin.Y + (rowHeight - Fonts.FontNormal.FontSize) * 0.5f);
        drawList.AddText(Fonts.FontNormal, Fonts.FontNormal.FontSize, new Vector2(textX, titleTop), UiColors.Text, row.Title);

        var detailX = textX + Fonts.FontNormal.CalcTextSizeA(Fonts.FontNormal.FontSize, float.MaxValue, 0, row.Title).X + MathF.Round(8 * scale);
        var detailTop = MathF.Round(titleTop + Fonts.FontNormal.Ascent - Fonts.FontSmall.Ascent);
        drawList.AddText(Fonts.FontSmall, Fonts.FontSmall.FontSize, new Vector2(detailX, detailTop), row.DetailColor, row.Detail);
        drawList.PopClipRect();

        ImGui.SameLine(0, 0);
        var clicked = CustomComponents.IconButton(actionIcon, new Vector2(rowHeight));
        CustomComponents.TooltipForLastItem(actionTooltip);
        ImGui.PopID();
        return clicked;
    }

    /** A small muted line inside the list; returns the y below it. */
    private static float DrawNote(Vector2 position, string text)
    {
        ImGui.SetCursorScreenPos(position);
        CustomComponents.StylizedText(text, Fonts.FontSmall, UiColors.TextMuted);
        return MathF.Floor(ImGui.GetCursorScreenPos().Y);
    }

    private void DrawAddPopup(EditableSymbolProject project)
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(5, 5));
        if (ImGui.BeginPopup(AddPopupId))
        {
            if (_candidates.Count == 0)
                CustomComponents.DrawMenuGroupLabel("No Other Projects or Extensions Loaded", alignWithIconColumn: false);

            SymbolPackage? picked = null;
            for (var index = 0; index < _candidates.Count; index++)
            {
                var (package, label) = _candidates[index];
                if (CustomComponents.DrawMenuItem(AddMenuIdBase + index, label, reserveIconColumn: false, reserveCheckmarkColumn: false))
                    picked = package;
            }

            ImGui.EndPopup();
            if (picked != null)
                AddDependency(project, picked);
        }

        ImGui.PopStyleVar();
    }

    private void AddDependency(EditableSymbolProject project, SymbolPackage package)
    {
        if (!PackageDependencies.IsDeclared(_dependencies, package))
            _dependencies.Add(new PackageDependency(PackageDependencies.GetId(package), PackageDependencies.GetVersion(package)));

        Refresh(project);
    }

    /** Rebuilds the row labels and lists after the dependencies changed, so drawing doesn't allocate. */
    private void Refresh(EditableSymbolProject project)
    {
        _rows.Clear();
        foreach (var dependency in _dependencies)
        {
            var resolution = PackageDependencies.Resolve(dependency);
            var minVersion = dependency.MinVersion.ToBasicVersionString();
            var title = resolution.Package != null ? PackageDependencies.GetTitle(resolution.Package) : dependency.Id;
            _rows.Add(resolution.Status switch
                          {
                              PackageDependencies.Status.Loaded
                                  => new Row(Icon.Checkmark, UiColors.TextMuted, title, $"{minVersion} or newer", UiColors.TextMuted,
                                             $"{dependency.Id}\n{resolution.Package?.Folder}"),
                              PackageDependencies.Status.Outdated
                                  => new Row(Icon.Warning, UiColors.StatusAttention, title,
                                             $"needs {minVersion}, {resolution.LoadedVersion?.ToBasicVersionString()} is loaded",
                                             UiColors.StatusAttention, $"{dependency.Id}\nUpdate it in Settings > Extensions."),
                              _ => new Row(Icon.Warning, UiColors.StatusError, title, $"{minVersion} or newer, not loaded", UiColors.StatusError,
                                           "Install it in Settings > Extensions, or add its project folder in Settings > Projects."),
                          });
        }

        _undeclared.Clear();
        foreach (var (package, count) in PackageDependencies.FindUndeclared(project, _dependencies))
        {
            var detail = count == 1 ? "1 symbol used" : $"{count} symbols used";
            _undeclared.Add((package, new Row(Icon.Warning, UiColors.StatusAttention, PackageDependencies.GetTitle(package), detail,
                                              UiColors.StatusAttention, $"{PackageDependencies.GetId(package)}\nUsed by this project but not declared.")));
        }

        _candidates.Clear();
        foreach (var package in SymbolPackage.AllPackages)
        {
            if (package == project || PackageDependencies.IsImplicit(package) || PackageDependencies.IsDeclared(_dependencies, package))
                continue;

            _candidates.Add((package, $"{PackageDependencies.GetTitle(package)}  ({PackageDependencies.GetId(package)})"));
        }

        _candidates.Sort((a, b) => string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase));
    }

    private bool TryApply(EditableSymbolProject project)
    {
        try
        {
            var projectFile = project.CsProjectFile;
            projectFile.SetPackageProperty(PropertyType.Title, _title);
            projectFile.SetPackageProperty(PropertyType.Description, _description);
            projectFile.SetPackageProperty(PropertyType.PackageLicenseExpression, _licence);
            projectFile.SetPackageProperty(PropertyType.TixlExtensionId, _extensionId);
            projectFile.SetDependencies(_dependencies);
            PackageDependencies.Invalidate();
            return true;
        }
        catch (Exception e)
        {
            Log.Warning($"{project.DisplayName}: Failed to save project properties: {e.Message}");
            _errorMessage = "Saving the project file failed - see log for details.";
            return false;
        }
    }

    private bool TryGetProject([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out EditableSymbolProject? project)
    {
        foreach (var candidate in EditableSymbolProject.AllProjects)
        {
            if (string.Equals(Path.GetFullPath(candidate.Folder), Path.GetFullPath(_projectFolder), StringComparison.OrdinalIgnoreCase))
            {
                project = candidate;
                return true;
            }
        }

        project = null;
        return false;
    }

    [GeneratedRegex(@"^[A-Za-z0-9_-]+\.[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex ExtensionIdPattern();

    private readonly record struct Row(Icon Icon, Color IconColor, string Title, string Detail, Color DetailColor, string Tooltip);

    private const string AddLabel = "Add...";
    private const string AddPopupId = "##addDependency";
    private const int AddMenuIdBase = 0x5EED;
    private const float RowGap = 2;

    private static readonly IOrderedEnumerable<string> _licenceSuggestions =
        new[] { "CC-BY-4.0", "CC-BY-SA-4.0", "CC-BY-NC-4.0", "CC0-1.0", "MIT", "Apache-2.0", "GPL-3.0-or-later", "LGPL-3.0-or-later" }
           .OrderBy(x => x, StringComparer.Ordinal);

    private readonly List<PackageDependency> _dependencies = [];
    private readonly List<Row> _rows = [];
    private readonly List<(SymbolPackage Package, Row Row)> _undeclared = [];
    private readonly List<(SymbolPackage Package, string Label)> _candidates = [];

    private string _projectFolder = string.Empty;
    private string _projectName = string.Empty;
    private string _fileName = string.Empty;
    private string _rootNamespace = string.Empty;
    private string _versionLabel = string.Empty;
    private string _title = string.Empty;
    private string _description = string.Empty;
    private string _licence = string.Empty;
    private string _extensionId = string.Empty;
    private string? _errorMessage;
}
