#nullable enable
using System.IO;
using ImGuiNET;
using T3.Core.SystemUi;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.Gui.Windows.Layouts;
using T3.Editor.SystemUi;
using T3.Editor.UiModel;
using T3.Editor.UiModel.Exporting;

namespace T3.Editor.Gui.Dialogs;

/// <summary>
/// Exports a project as a shareable, source-only package file (see <see cref="ProjectPackageExporter"/>).
/// The two size reductions are opt-in and off by default: both are derived from the live graph and
/// under-approximate what the project might actually need. After the export it shows what publishing the package as a
/// community extension takes: the registry entry and the release commands (see <see cref="ExtensionPublishing"/>).
/// </summary>
internal sealed class ShareProjectDialog : ModalDialog
{
    internal void ShowNextFrame(EditableSymbolProject project)
    {
        _stripUnusedSymbols = false;
        _excludeUnreferencedAssets = false;
        _release = null;

        if (string.IsNullOrEmpty(_targetFolder))
        {
            // DoNotVerify: without it a missing ~/Desktop yields an empty string, and the export would
            // be written relative to the launch folder.
            _targetFolder = Environment.GetFolderPath(Environment.SpecialFolder.Desktop, Environment.SpecialFolderOption.DoNotVerify);
        }

        // Flush modified symbols so the analysis reflects the current graph state
        T3Ui.Save(false);
        Analyze(project);

        // The version buttons step from the version the dialog opened with, so clicking twice doesn't add up
        _versionAtOpen = project.CsProjectFile.VersionString;
        _selectedVersion = _versionAtOpen;
        _majorVersion = ExtensionPublishing.RaiseVersion(_versionAtOpen, ExtensionPublishing.VersionPart.Major);
        _minorVersion = ExtensionPublishing.RaiseVersion(_versionAtOpen, ExtensionPublishing.VersionPart.Minor);
        _patchVersion = ExtensionPublishing.RaiseVersion(_versionAtOpen, ExtensionPublishing.VersionPart.Patch);
        _majorTooltip = $"Removed operators, inputs or outputs: {_versionAtOpen} > {_majorVersion}";
        _minorTooltip = $"New operators, inputs or outputs: {_versionAtOpen} > {_minorVersion}";
        _patchTooltip = $"Fixes and changed content: {_versionAtOpen} > {_patchVersion}";
        _revertTooltip = $"Back to {_versionAtOpen}";
        ShowNextFrame();
    }

    private void Analyze(EditableSymbolProject project)
    {
        _analysis = ProjectPackageExporter.TryAnalyze(project, out var analysis, out _)
                        ? analysis
                        : null;
        _registryState = _analysis == null
                             ? ExtensionPublishing.RegistryState.NoRegistryFolder
                             : ExtensionPublishing.CheckRegistry(UserSettings.Config.ExtensionRegistryFolder,
                                                                 project.CsProjectFile.ExtensionId, _analysis.VersionString);
    }

    public void Draw()
    {
        DialogSize = _release == null ? new Vector2(550, 380) : new Vector2(700, 470);

        if (BeginDialog("Share project"))
        {
            if (_release != null)
            {
                DrawPublishing(_release);
                EndDialogContent();
                EndDialog();
                return;
            }

            if (_analysis == null)
            {
                ImGui.TextColored(UiColors.StatusError, "Failed to analyze the project - see log for details.");
                AlignCtaButtons("Close");
                if (CustomComponents.DrawCtaButton("Close", Icon.None, CustomComponents.ButtonStates.Emphasized))
                {
                    ImGui.CloseCurrentPopup();
                }

                EndDialogContent();
                EndDialog();
                return;
            }

            var analysis = _analysis;

            FormInputs.SetCursorToParameterEdit();
            CustomComponents.StylizedText(analysis.Project.DisplayName, Fonts.FontBold, UiColors.Text);

            var folderWarning = Directory.Exists(_targetFolder) ? null : "Folder does not exist.";
            FormInputs.AddStringInput("Folder", ref _targetFolder, null, folderWarning,
                                      "The package file is written into this folder.");
            DrawVersion(analysis);

            var unusedSymbolCount = analysis.UnreachableSymbolIds.Count;
            if (analysis.CanComputeReachability && unusedSymbolCount > 0)
            {
                FormInputs.AddCheckBox($"Tree shake unused operators ({unusedSymbolCount} symbols)", ref _stripUnusedSymbols,
                                       """
                                       Excludes operators not reachable from the project's home canvas.

                                       Operators that are only temporarily disconnected or referenced
                                       from C# code count as unused, so leave this off when unsure.
                                       """);
            }

            var unusedAssetCount = analysis.UnreferencedAssetFiles.Count;
            if (unusedAssetCount > 0)
            {
                var sizeLabel = ProjectPackageExporter.FormatBytes(analysis.UnreferencedAssetBytes);
                FormInputs.AddCheckBox($"Exclude unreferenced assets ({unusedAssetCount} files, {sizeLabel})", ref _excludeUnreferencedAssets,
                                       """
                                       Excludes asset files no operator parameter refers to.

                                       File paths that are built procedurally in code can't be detected,
                                       so leave this off when unsure.
                                       """);
            }

            var hasCrossProjectReferences = analysis.CrossProjectReferences.Count > 0;
            if (hasCrossProjectReferences)
            {
                FormInputs.SetCursorToParameterEdit();
                ImGui.TextColored(UiColors.StatusError, "Declare the projects this one uses before sharing it:");
                foreach (var reference in analysis.CrossProjectReferences)
                {
                    FormInputs.SetCursorToParameterEdit();
                    ImGui.TextColored(UiColors.TextMuted, reference);
                }

                FormInputs.SetCursorToParameterEdit();
                if (ImGui.Button("Project Properties..."))
                {
                    ImGui.CloseCurrentPopup();
                    T3Ui.ProjectPropertiesDialog.ShowNextFrame(analysis.Project);
                }
            }

            FormInputs.AddVerticalSpace(5);

            var canExport = !hasCrossProjectReferences && Directory.Exists(_targetFolder);
            FormInputs.SetIndentToLeft();
            FormInputs.AddHint("""
                               Saves the project as a single package file. Others install it with
                               Settings > Extensions > Install from File. Operators from built-in
                               packages like Lib are listed as requirements but not included.
                               """);
            FormInputs.SetIndentToParameters();

            AlignCtaButtons("Cancel", "Export");
            if (CustomComponents.DrawCtaButton("Cancel", Icon.None, CustomComponents.ButtonStates.Emphasized))
            {
                ImGui.CloseCurrentPopup();
            }

            ImGui.SameLine();
            if (CustomComponents.DrawCtaButton("Export", isEnabled: canExport) && TryApplySelectedVersion(analysis, out analysis))
            {
                if (ProjectPackageExporter.TryExport(analysis, _targetFolder,
                                                     _stripUnusedSymbols, _excludeUnreferencedAssets,
                                                     out var reason, out var packageFilePath))
                {
                    Log.Info(reason);
                    _release = ExtensionPublishing.DescribeRelease(analysis.Project, packageFilePath);
                    _registryMessage = null;
                    _commands = ExtensionPublishing.BuildCommands(_release, UserSettings.Config.ExtensionRegistryFolder);
                    _hasUncommittedChanges = ExtensionPublishing.HasUncommittedChanges(analysis.Project.Folder);
                    _registryState = ExtensionPublishing.CheckRegistry(UserSettings.Config.ExtensionRegistryFolder, _release.ExtensionId, _release.Version);
                }
                else
                {
                    Log.Error(reason);
                    BlockingWindow.Instance.ShowMessageBox(reason, "Failed to share project");
                }
            }

            EndDialogContent();
        }

        EndDialog();
    }

    /// <summary>
    /// The version the package is released as. Major, Minor and Patch (in the order of the version's numbers) each
    /// step once from the version the dialog opened with; clicking the active one or the revert icon goes back to it.
    /// The choice is written to the project file only on export, so cancelling leaves the project as it was.
    /// </summary>
    private void DrawVersion(ProjectPackageExporter.Analysis analysis)
    {
        var project = analysis.Project;
        var current = _selectedVersion;
        FormInputs.DrawInputLabel("Version");
        ImGui.TextUnformatted(current);

        ImGui.SameLine();
        DrawVersionChoice(project, current, "Major", _majorVersion, _majorTooltip);
        ImGui.SameLine();
        DrawVersionChoice(project, current, "Minor", _minorVersion, _minorTooltip);
        ImGui.SameLine();
        DrawVersionChoice(project, current, "Patch", _patchVersion, _patchTooltip);

        if (current != _versionAtOpen)
        {
            ImGui.SameLine();
            if (CustomComponents.IconButton(Icon.Revert, new Vector2(ImGui.GetFrameHeight())))
                SelectVersion(project, _versionAtOpen);
            CustomComponents.TooltipForLastItem(_revertTooltip);
        }

        if (_registryState == ExtensionPublishing.RegistryState.VersionAlreadyListed)
        {
            FormInputs.SetCursorToParameterEdit();
            ImGui.TextColored(UiColors.StatusAttention, "This version is already in the registry. Raise it before exporting.");
        }
    }

    private void DrawVersionChoice(EditableSymbolProject project, string currentVersion, string label, string version, string tooltip)
    {
        var isActive = currentVersion == version;
        if (CustomComponents.ToggleButton(ref isActive, label, Vector2.Zero))
            SelectVersion(project, isActive ? version : _versionAtOpen);
        CustomComponents.TooltipForLastItem(tooltip);
    }

    private void SelectVersion(EditableSymbolProject project, string version)
    {
        _selectedVersion = version;
        _registryState = ExtensionPublishing.CheckRegistry(UserSettings.Config.ExtensionRegistryFolder, project.CsProjectFile.ExtensionId, version);
    }

    /** Writes the chosen version to the project file and analyzes again, so the package carries it. */
    private bool TryApplySelectedVersion(ProjectPackageExporter.Analysis analysis, out ProjectPackageExporter.Analysis updated)
    {
        updated = analysis;
        if (_selectedVersion == analysis.VersionString)
            return true;

        var project = analysis.Project;
        project.CsProjectFile.SetVersion(_selectedVersion);
        Analyze(project);
        if (_analysis == null)
            return false;

        updated = _analysis;
        return true;
    }

    /** Shown after a successful export: the package, its registry entry and the commands that publish it. */
    private void DrawPublishing(ExtensionPublishing.Release release)
    {
        CustomComponents.StylizedText($"Exported {release.Title} {release.Version}", Fonts.FontBold, UiColors.Text);
        CustomComponents.StylizedText($"{release.PackagePath}\n{ProjectPackageExporter.FormatBytes(release.Size)} · SHA-256 {release.Sha256}",
                                      Fonts.FontSmall, UiColors.TextMuted);

        FormInputs.AddVerticalSpace(5);
        CustomComponents.StylizedText("Publish as a community extension", Fonts.FontBold, UiColors.Text);
        DrawRegistryStatus(release);

        FormInputs.AddVerticalSpace(5);
        if (_hasUncommittedChanges)
            ImGui.TextColored(UiColors.StatusAttention, "The project has uncommitted changes: commit and push them first, so the release tag matches the package.");

        ImGui.TextUnformatted(release.Repository != null
                                  ? $"Commands for the release {release.Tag} on {release.Repository}:"
                                  : "This project isn't in a GitHub repository:");
        ImGui.InputTextMultiline("##commands", ref _commands, 4000, new Vector2(-1, 110 * T3Ui.UiScaleFactor), ImGuiInputTextFlags.ReadOnly);

        AlignCtaButtons("Open Folder", "Copy Commands", "Close");
        if (CustomComponents.DrawCtaButton("Open Folder", Icon.None))
            CoreUi.Instance.OpenWithDefaultApplication(Path.GetDirectoryName(release.PackagePath)!);

        ImGui.SameLine();
        if (CustomComponents.DrawCtaButton("Copy Commands", Icon.None))
            EditorUi.Instance.SetClipboardText(_commands);

        ImGui.SameLine();
        if (CustomComponents.DrawCtaButton("Close", Icon.None, CustomComponents.ButtonStates.Emphasized))
            ImGui.CloseCurrentPopup();
    }

    private void DrawRegistryStatus(ExtensionPublishing.Release release)
    {
        var registryFolder = UserSettings.Config.ExtensionRegistryFolder;
        if (_registryMessage != null)
        {
            ImGui.TextWrapped(_registryMessage);
            return;
        }

        switch (_registryState)
        {
            case ExtensionPublishing.RegistryState.NoRegistryFolder:
            case ExtensionPublishing.RegistryState.RegistryFileMissing:
                ImGui.TextWrapped("Set the folder of your clone of the extension registry to add the version to it.");

                // Edited here: the settings window would open behind this modal dialog
                string? folder = registryFolder;
                if (FormInputs.AddFilePicker("Registry folder", ref folder, "Clone of github.com/tixl3d/extensions",
                                             tooltip: "Also in Settings > Extensions. Share Project adds new versions of your community extensions "
                                                      + "to the registry.json in this folder.",
                                             showFilePicker: FileOperations.FilePickerTypes.Folder))
                {
                    UserSettings.Config.ExtensionRegistryFolder = folder ?? string.Empty;
                    UserSettings.Save();
                    _commands = ExtensionPublishing.BuildCommands(release, UserSettings.Config.ExtensionRegistryFolder);
                    _registryState = ExtensionPublishing.CheckRegistry(UserSettings.Config.ExtensionRegistryFolder, release.ExtensionId, release.Version);
                }

                return;
            case ExtensionPublishing.RegistryState.Tracked:
                ImGui.TextWrapped($"{release.ExtensionId} is tracked: update its extension.json instead of the registry.");
                return;
            case ExtensionPublishing.RegistryState.VersionAlreadyListed:
                ImGui.TextColored(UiColors.StatusAttention, $"Version {release.Version} is already in the registry. Raise the version and export again.");
                return;
        }

        var action = _registryState == ExtensionPublishing.RegistryState.NotListed
                         ? $"Add {release.ExtensionId} to the registry"
                         : $"Add version {release.Version} to the registry";
        ImGui.TextWrapped($"Registry: {registryFolder}");
        if (ImGui.Button(action))
        {
            ExtensionPublishing.TryAddToRegistry(registryFolder, release, out var message);
            _registryMessage = message;
        }
    }

    private string _versionAtOpen = string.Empty;
    private string _selectedVersion = string.Empty;
    private string _majorVersion = string.Empty;
    private string _minorVersion = string.Empty;
    private string _patchVersion = string.Empty;
    private string _majorTooltip = string.Empty;
    private string _minorTooltip = string.Empty;
    private string _patchTooltip = string.Empty;
    private string _revertTooltip = string.Empty;
    private ExtensionPublishing.Release? _release;
    private ExtensionPublishing.RegistryState _registryState;
    private string? _registryMessage;
    private string _commands = string.Empty;
    private bool _hasUncommittedChanges;
    private ProjectPackageExporter.Analysis? _analysis;
    private string _targetFolder = string.Empty;
    private bool _stripUnusedSymbols;
    private bool _excludeUnreferencedAssets;
}
