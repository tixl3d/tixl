#nullable enable
using System.IO;
using System.Text.RegularExpressions;
using ImGuiNET;
using T3.Core.Model;
using T3.Editor.Compilation;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.UiModel;

namespace T3.Editor.Gui.Dialogs;

/// <summary>
/// Edits the package metadata of a project from the Hub's context menu: the fields Share Project and the extension
/// registry read (title, description, licence, extension id) and the packages the project depends on. Everything is
/// written to the project file on Apply; none of it needs a recompile.
/// </summary>
internal sealed partial class PackagePropertiesDialog : ModalDialog
{
    internal void ShowNextFrame(EditableSymbolProject project)
    {
        _projectFolder = project.Folder;
        _projectName = project.DisplayName;
        _fileName = project.CsProjectFile.Name;
        var projectFile = project.CsProjectFile;
        _title = projectFile.GetPackageProperty(PropertyType.Title) ?? string.Empty;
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
        if (BeginDialog("Package properties"))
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
                                  "Shown in Settings > Extensions and in the package file.");

        FormInputs.DrawInputLabel("Description");
        var descriptionSize = new Vector2(FormInputs.GetAvailableInputSize(null, false, true).X, 60 * T3Ui.UiScaleFactor);
        ImGui.InputTextMultiline("##description", ref _description, 2000, descriptionSize);

        FormInputs.AddStringInputWithSuggestions("Licence", ref _licence, _licenceSuggestions, "e.g. CC-BY-4.0", null,
                                                 "An SPDX licence expression. Users see it before they install the package.");

        var extensionIdWarning = string.IsNullOrEmpty(_extensionId) || ExtensionIdPattern().IsMatch(_extensionId)
                                     ? null
                                     : "Use <owner>.<Name>, e.g. pixtur.ExamplesByPixtur";
        FormInputs.AddStringInput("Extension Id", ref _extensionId, _rootNamespace, extensionIdWarning,
                                  "The id the package is published and depended on under. Set it once before sharing: "
                                  + "projects that depend on this one refer to it by this id.");

        FormInputs.DrawInputLabel("Version");
        ImGui.TextColored(UiColors.TextMuted, _versionLabel);
        CustomComponents.TooltipForLastItem("Raised with the version buttons of Share Project.");

        FormInputs.AddVerticalSpace();
        FormInputs.AddSectionSubHeader("Dependencies");
        DrawDependencies(project);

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

    private void DrawDependencies(EditableSymbolProject project)
    {
        var iconSize = new Vector2(ImGui.GetFrameHeight());
        var removeIndex = -1;
        for (var index = 0; index < _rows.Count; index++)
        {
            var row = _rows[index];
            ImGui.PushID(index);
            FormInputs.SetCursorToParameterEdit();
            ImGui.AlignTextToFramePadding();
            switch (row.Status)
            {
                case PackageDependencies.Status.Loaded:
                    Icon.Checkmark.DrawAtCursor(UiColors.TextMuted);
                    break;
                case PackageDependencies.Status.Outdated:
                    Icon.Warning.DrawAtCursor(UiColors.StatusAttention);
                    break;
                default:
                    Icon.Warning.DrawAtCursor(UiColors.StatusError);
                    break;
            }

            ImGui.SameLine();
            ImGui.TextUnformatted(row.Title);
            ImGui.SameLine();
            ImGui.TextColored(row.Status == PackageDependencies.Status.Loaded ? UiColors.TextMuted : UiColors.StatusAttention, row.Detail);
            CustomComponents.TooltipForLastItem(row.Tooltip);

            ImGui.SameLine();
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - iconSize.X);
            if (CustomComponents.IconButton(Icon.Trash, iconSize))
                removeIndex = index;

            CustomComponents.TooltipForLastItem("Remove this dependency");
            ImGui.PopID();
        }

        if (_rows.Count == 0)
        {
            FormInputs.SetCursorToParameterEdit();
            ImGui.TextColored(UiColors.TextMuted, "None. Lib and Types are always available.");
        }

        if (removeIndex >= 0)
        {
            _dependencies.RemoveAt(removeIndex);
            Refresh(project);
        }

        // Undeclared packages found in the graph, one click to add
        for (var index = 0; index < _undeclared.Count; index++)
        {
            var (package, label) = _undeclared[index];
            ImGui.PushID("undeclared" + index);
            FormInputs.SetCursorToParameterEdit();
            ImGui.AlignTextToFramePadding();
            Icon.Warning.DrawAtCursor(UiColors.StatusAttention);
            ImGui.SameLine();
            ImGui.TextColored(UiColors.StatusAttention, label);
            ImGui.SameLine();
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - iconSize.X);
            var add = CustomComponents.IconButton(Icon.Plus, iconSize);
            CustomComponents.TooltipForLastItem("Add as dependency");
            ImGui.PopID();
            if (add)
            {
                AddDependency(project, package);
                break;
            }
        }

        FormInputs.SetCursorToParameterEdit();
        ImGui.SetNextItemWidth(FormInputs.GetAvailableInputSize(null, false, true).X);
        if (ImGui.BeginCombo("##addDependency", "Add dependency...", ImGuiComboFlags.HeightLarge))
        {
            if (_candidates.Count == 0)
                ImGui.TextColored(UiColors.TextMuted, "No other packages are loaded.");

            SymbolPackage? picked = null;
            foreach (var (package, label) in _candidates)
            {
                if (ImGui.Selectable(label))
                    picked = package;
            }

            ImGui.EndCombo();
            if (picked != null)
                AddDependency(project, picked);
        }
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
            var detail = resolution.Status switch
                             {
                                 PackageDependencies.Status.Loaded   => $"{dependency.Id}  {minVersion} or newer",
                                 PackageDependencies.Status.Outdated => $"{minVersion} needed, {resolution.LoadedVersion?.ToBasicVersionString()} loaded",
                                 _                                   => $"{dependency.Id} {minVersion} is not loaded",
                             };
            var tooltip = resolution.Status == PackageDependencies.Status.Missing
                              ? "Install it in Settings > Extensions, or add its project folder in Settings > Projects."
                              : resolution.Package?.Folder ?? string.Empty;
            _rows.Add(new Row(resolution.Status, title, detail, tooltip));
        }

        _undeclared.Clear();
        foreach (var (package, count) in PackageDependencies.FindUndeclared(project, _dependencies))
        {
            var operators = count == 1 ? "1 operator" : $"{count} operators";
            _undeclared.Add((package, $"{PackageDependencies.GetTitle(package)}: {operators} used, not declared"));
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
            Log.Warning($"{project.DisplayName}: Failed to save package properties: {e.Message}");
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

    private readonly record struct Row(PackageDependencies.Status Status, string Title, string Detail, string Tooltip);

    private static readonly IOrderedEnumerable<string> _licenceSuggestions =
        new[] { "CC-BY-4.0", "CC-BY-SA-4.0", "CC-BY-NC-4.0", "CC0-1.0", "MIT", "Apache-2.0", "GPL-3.0-or-later", "LGPL-3.0-or-later" }
           .OrderBy(x => x, StringComparer.Ordinal);

    private readonly List<PackageDependency> _dependencies = [];
    private readonly List<Row> _rows = [];
    private readonly List<(SymbolPackage Package, string Label)> _undeclared = [];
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
