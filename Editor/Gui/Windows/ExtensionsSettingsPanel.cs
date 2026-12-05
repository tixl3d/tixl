#nullable enable
using System.IO;
using ImGuiNET;
using T3.Core.Model;
using T3.Core.SystemUi;
using T3.Editor.Compilation;
using T3.Editor.ExtensionPackages;
using T3.Editor.Gui.Help;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.SystemUi;
using T3.Editor.UiModel;

namespace T3.Editor.Gui.Windows;

/// <summary>
/// Settings → Extensions: optional operator packages with a checkbox each. Installing and removing are staged and
/// applied by a restart (<see cref="InstalledExtensions"/>). Row texts are built when the catalog or an operation
/// changes, so drawing allocates nothing.
/// </summary>
internal static class ExtensionsSettingsPanel
{
    private sealed class Row
    {
        public required string Name;
        public required string Title;
        public required string Description;
        public required string Details;
        public string? Status;
        public bool IsAvailable;
        public bool IsWanted;

        /** Loaded from a project without an installed copy: shown checked but disabled. */
        public bool IsLoaded;

        /** An optional package in Operators/ of this source build: the checkbox picks whether it loads from source. */
        public bool IsFromSource;

        /** The checkbox shows the state but can't change it, e.g. when TIXL_DEBUG_EXTENSIONS picks the source packages. */
        public bool IsLocked;

        /** Installed or staged for installation and not staged for removal; for a source package, loaded on the next start. */
        public bool IsInstalledAfterRestart;

        public bool NeedsUpdate;

        /** The listed version an update would install, shown in the update button's tooltip. */
        public string? UpdateVersion;
    }

    public static void Draw()
    {
        ExtensionCatalog.LoadIfNeeded();
        RebuildRowsIfNeeded();

        // A download that finished while the panel was hidden must not restart TiXL the next time it is opened;
        // the staged changes then show as "Restart to Apply" instead.
        var frame = ImGui.GetFrameCount();
        if (frame - _lastDrawnFrame > 1)
            _restartRequested = false;
        _lastDrawnFrame = frame;

        if (_restartRequested)
        {
            _restartRequested = false;

            // The restart exits without saving, so unsaved changes would be lost.
            T3Ui.Save(false);
            _restartFailed = !EditorRestart.TryRestart();
        }

        CustomComponents.HelpText("Operator packages that are not part of the default install, because of their licence, size or platform. "
                                  + "Changes apply after a restart.");
        DrawRegistryLine();
        FormInputs.AddVerticalSpace();

        var catalog = ExtensionCatalog.State;
        if (catalog.Status == ExtensionCatalog.LoadStatus.Loading)
        {
            CustomComponents.StylizedText("Loading the list of extensions...", Fonts.FontSmall, UiColors.TextMuted);
        }
        else if (catalog.Status == ExtensionCatalog.LoadStatus.Failed)
        {
            CustomComponents.StylizedText(catalog.Error ?? "The list of extensions could not be loaded.", Fonts.FontSmall, UiColors.TextMuted);
            if (ImGui.Button("Retry"))
                ExtensionCatalog.Reload();
        }
        else if (catalog.Note != null)
        {
            CustomComponents.StylizedText(catalog.Note, Fonts.FontSmall, UiColors.TextMuted);
        }

        for (var index = 0; index < _rows.Count; index++)
            DrawRow(_rows[index]);

        FormInputs.AddVerticalSpace();
        DrawActions();
        DrawPublishingSettings();
    }

    /** Where Share Project adds new versions of your own community extensions. */
    private static void DrawPublishingSettings()
    {
        FormInputs.AddVerticalSpace();
        FormInputs.AddSectionSubHeader("Publishing");
        string? folder = UserSettings.Config.ExtensionRegistryFolder;
        if (FormInputs.AddFilePicker("Registry folder", ref folder, "Clone of github.com/tixl3d/extensions",
                                     tooltip: "Share Project adds new versions of your community extensions to the registry.json in this folder.",
                                     showFilePicker: FileOperations.FilePickerTypes.Folder))
        {
            UserSettings.Config.ExtensionRegistryFolder = folder ?? string.Empty;
            UserSettings.Save();
        }
    }

    /** Names where community extensions come from, so it's clear they are reviewed and how to add one. */
    private static void DrawRegistryLine()
    {
        ImGui.PushFont(Fonts.FontSmall);
        ImGui.PushStyleColor(ImGuiCol.Text, UiColors.TextMuted.Rgba);
        // The link can't wrap, so it goes below the label when both don't fit on one line
        var linkWidth = ImGui.CalcTextSize(ExtensionRegistry.ListingDisplayName).X;
        var fitsOnOneLine = ImGui.CalcTextSize(RegistryLabel).X + ImGui.GetStyle().ItemSpacing.X + linkWidth <= ImGui.GetContentRegionAvail().X;
        if (fitsOnOneLine)
        {
            ImGui.TextUnformatted(RegistryLabel);
            ImGui.SameLine();
        }
        else
        {
            ImGui.TextWrapped(RegistryLabel);
        }

        ImGui.PopStyleColor();
        if (ImGui.TextLink(ExtensionRegistry.ListingDisplayName))
            CoreUi.Instance.OpenWithDefaultApplication(ExtensionRegistry.ListingLocation);
        CustomComponents.TooltipForLastItem("Open the extension registry", "It lists the community extensions and explains how to add one.");
        ImGui.PopFont();
    }

    /** Refresh and help buttons on the line of the section headline, like the sections of the render settings. */
    public static void DrawHeaderTools()
    {
        var size = new Vector2(ImGui.GetFrameHeight(), ImGui.GetFrameHeight());
        var spacing = ImGui.GetStyle().ItemSpacing.X;

        // Flush to the content region's right edge; RightAlign() would count the window padding twice
        ImGui.SameLine();
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - 2 * size.X - spacing);

        var isLoading = ExtensionCatalog.State.Status == ExtensionCatalog.LoadStatus.Loading;
        if (CustomComponents.IconButton(Icon.Refresh, size, isLoading ? CustomComponents.ButtonStates.Disabled : CustomComponents.ButtonStates.Default)
            && !isLoading)
            ExtensionCatalog.Reload(bypassCaches: true);
        CustomComponents.TooltipForLastItem("Check for new extensions and versions",
                                            "Loads the lists again, past the few minutes a host may keep an old copy.");

        ImGui.SameLine(0, spacing);
        DocumentationButton.Draw(HelpDocId, HelpUrl, size);
    }

    /** Downloads the newer version of this one extension; it is applied after a restart like any other change. */
    private static void DrawUpdateButton(Row row)
    {
        ImGui.SameLine();
        var isBusy = ExtensionCatalog.Operation.IsRunning;
        var size = new Vector2(ImGui.GetTextLineHeight());
        if (CustomComponents.IconButton(Icon.ArrowDown, size, isBusy ? CustomComponents.ButtonStates.Disabled : CustomComponents.ButtonStates.Emphasized)
            && !isBusy)
            ExtensionCatalog.StageUpdateAsync(row.Name);
        CustomComponents.TooltipForLastItem(row.UpdateVersion != null ? $"Update to {row.UpdateVersion}" : "Update",
                                            "Downloads the new version now; it is applied when TiXL restarts.");
    }

    private static void DrawRow(Row row)
    {
        ImGui.PushID(row.Name);
        FormInputs.AddVerticalSpace(4);

        if (!row.IsAvailable)
            ImGui.BeginDisabled();

        // A package that is already loaded wins over an installed copy, so installing it would only download it
        if (row.IsLoaded || row.IsLocked)
            ImGui.BeginDisabled();

        var isChecked = row.IsWanted || row.IsLoaded;
        if (ImGui.Checkbox("##wanted", ref isChecked))
            row.IsWanted = isChecked;

        if (row.IsLoaded || row.IsLocked)
            ImGui.EndDisabled();

        ImGui.SameLine();
        var textIndent = ImGui.GetCursorPosX();
        ImGui.TextUnformatted(row.Title);
        if (row.NeedsUpdate && row.IsInstalledAfterRestart)
            DrawUpdateButton(row);

        ImGui.PushFont(Fonts.FontSmall);
        var detailsWidth = ImGui.CalcTextSize(row.Details).X;
        ImGui.SameLine();

        // Long details (a compound licence, a version) go below the title instead of running into it
        if (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().WindowPadding.X < detailsWidth + MinGapBetweenTitleAndDetails)
        {
            ImGui.NewLine();
            ImGui.SetCursorPosX(textIndent);
        }
        else
        {
            CustomComponents.RightAlign(detailsWidth, sameLine: false);
        }

        ImGui.PushStyleColor(ImGuiCol.Text, UiColors.TextMuted.Rgba);
        ImGui.TextUnformatted(row.Details);

        ImGui.SetCursorPosX(textIndent);
        ImGui.TextWrapped(row.Description);
        ImGui.PopStyleColor();
        if (row.Status != null)
        {
            ImGui.SetCursorPosX(textIndent);
            ImGui.TextWrapped(row.Status);
        }

        ImGui.PopFont();

        if (!row.IsAvailable)
            ImGui.EndDisabled();

        ImGui.PopID();
    }

    private static void DrawActions()
    {
        var operation = ExtensionCatalog.Operation;
        var hasNewChanges = false;
        for (var index = 0; index < _rows.Count; index++)
        {
            var row = _rows[index];
            if (row.IsWanted != row.IsInstalledAfterRestart || (row.IsWanted && row.NeedsUpdate))
                hasNewChanges = true;
        }

        var label = hasNewChanges || !_hasStagedChanges ? "Install & Restart" : "Restart to Apply";
        var isEnabled = !operation.IsRunning && (hasNewChanges || _hasStagedChanges);
        if (CustomComponents.DrawCtaButton(label, Icon.None, isEnabled ? CustomComponents.ButtonStates.Emphasized : CustomComponents.ButtonStates.Disabled)
            && isEnabled)
        {
            if (hasNewChanges)
                StageAndRestart();
            else
                _restartRequested = true;
        }

        ImGui.SameLine();
        if (ImGui.Button("Install from File...") && !operation.IsRunning)
            InstallFromFile();

        if (operation.Message != null)
            CustomComponents.StylizedText(operation.Message, Fonts.FontSmall, operation.Failed ? UiColors.StatusAttention : UiColors.TextMuted);

        if (_restartFailed)
            CustomComponents.StylizedText("TiXL could not restart itself. Please restart it to apply the changes.", Fonts.FontSmall, UiColors.StatusAttention);
    }

    private static void StageAndRestart()
    {
        // An installed copy of a source package is neither downloaded nor removed by the source switch
        var installed = InstalledExtensions.ReadInstalled();
        var pending = InstalledExtensions.ReadPending();

        var wantedInstalls = new List<string>();
        var wantedFromSource = new List<string>();
        var hasInstallChanges = false;
        foreach (var row in _rows)
        {
            if (row.IsFromSource)
            {
                if (row.IsWanted)
                    wantedFromSource.Add(row.Name);

                if ((installed.ContainsKey(row.Name) || pending.Install.ContainsKey(row.Name)) && !pending.Remove.Contains(row.Name))
                    wantedInstalls.Add(row.Name);
                continue;
            }

            if (row.IsWanted)
                wantedInstalls.Add(row.Name);

            if (row.IsWanted != row.IsInstalledAfterRestart || (row.IsWanted && row.NeedsUpdate))
                hasInstallChanges = true;
        }

        if (!OptionalPackagesInSourceBuilds.IsSelectedByEnvironment)
        {
            OptionalPackagesInSourceBuilds.SaveSelection(wantedFromSource);
            _rowsBuiltFromCatalog = null;
        }

        if (hasInstallChanges)
            ExtensionCatalog.StageChangesAsync(wantedInstalls).ContinueWith(task => _restartRequested = task.Result);
        else
            _restartRequested = true;
    }

    private static void InstallFromFile()
    {
        using var picker = EditorUi.Instance.CreateFilePicker();
        picker.Filter = "TiXL extensions (*.nupkg)|*.nupkg";
        try
        {
            if (!picker.ChooseFile())
                return;
        }
        catch (Exception e)
        {
            Log.Warning("Couldn't open file picker: " + e.Message);
            return;
        }

        ExtensionCatalog.StageFromFileAsync(picker.FileName);
    }

    /** Rebuilds the rows when the catalog was (re)loaded or an install operation finished. */
    private static void RebuildRowsIfNeeded()
    {
        var catalog = ExtensionCatalog.State;
        var operation = ExtensionCatalog.Operation;
        if (ReferenceEquals(catalog, _rowsBuiltFromCatalog) && ReferenceEquals(operation, _rowsBuiltFromOperation))
            return;

        _rowsBuiltFromCatalog = catalog;
        _rowsBuiltFromOperation = operation;
        if (operation.IsRunning)
            return;

        var installed = InstalledExtensions.ReadInstalled();
        var pending = InstalledExtensions.ReadPending();
        _hasStagedChanges = !pending.IsEmpty || OptionalPackagesInSourceBuilds.HasChangesAfterRestart;
        _rows.Clear();
        var sourcePackages = OptionalPackagesInSourceBuilds.SourcePackages;

        foreach (var extension in catalog.Extensions)
        {
            if (sourcePackages.TryGetValue(extension.Name, out var isLoadedFromSource))
            {
                _rows.Add(CreateSourceRow(extension.Name, extension.Title, extension.Description,
                                          $"{DisplayLicence(extension.Licence)} · built from source", isLoadedFromSource));
                continue;
            }

            installed.TryGetValue(extension.Name, out var installedExtension);
            var details = extension.IsCommunity
                              ? $"{extension.Version} · {DisplayLicence(extension.Licence)} · {FormatSize(extension.Size)}"
                              : $"{DisplayLicence(extension.Licence)} · {FormatSize(extension.Size)}";
            var description = extension.IsCommunity
                                  ? $"{extension.Description}\nBy {extension.Author ?? "an unknown author"}, not maintained by the TiXL team."
                                  : extension.Description;
            _rows.Add(CreateRow(extension.Name, extension.Title, description, details,
                                extension.IsAvailableHere, installedExtension != null, pending,
                                needsUpdate: installedExtension != null && installedExtension.Sha256 != extension.Sha256,
                                loadedFrom: FindLoadedSource(extension),
                                installedVersion: installedExtension?.Version, listedVersion: extension.Version));
        }

        // Not published yet: listed so it can be loaded from source while it is being written
        foreach (var (name, isLoaded) in sourcePackages)
        {
            if (!_rows.Any(r => r.Name == name))
                _rows.Add(CreateSourceRow(name, name, "Not in the list of published extensions yet.", "built from source", isLoaded));
        }

        // Installed from a file, or no longer published: still listed, so it can be removed
        foreach (var (name, extension) in installed.Concat(pending.Install))
        {
            if (_rows.Any(r => r.Name == name))
                continue;

            _rows.Add(CreateRow(name, extension.Title, $"Version {extension.Version}", "", true, installed.ContainsKey(name), pending, false));
        }
    }

    private static Row CreateRow(string name, string title, string description, string details, bool isAvailable, bool isInstalled,
                                 InstalledExtensions.PendingChanges pending, bool needsUpdate, string? loadedFrom = null,
                                 string? installedVersion = null, string? listedVersion = null)
    {
        var willInstall = pending.Install.ContainsKey(name);
        var willRemove = pending.Remove.Contains(name);
        var installedAfterRestart = (isInstalled || willInstall) && !willRemove;

        string? status = null;
        if (loadedFrom != null)
            status = installedAfterRestart ? $"{loadedFrom} · the installed copy is not used" : loadedFrom;
        else if (!isAvailable)
            status = $"Not available on {PlatformName} yet";
        else if (willRemove)
            status = "Will be removed on restart";
        else if (willInstall && isInstalled)
            status = $"Will be updated to {pending.Install[name].Version} on restart";
        else if (willInstall)
            status = "Will be installed on restart";
        else if (isInstalled && needsUpdate)
            status = $"Installed {installedVersion} · {listedVersion} available";
        else if (isInstalled && SourceExtensions.CompileFailures.ContainsKey(name))
            status = "Installed · doesn't work with this TiXL version, needs an update";
        else if (isInstalled)
            status = "Installed";

        return new Row
                   {
                       Name = name,
                       Title = title,
                       Description = description,
                       Details = details,
                       Status = status,
                       IsAvailable = isAvailable,
                       IsWanted = installedAfterRestart,
                       IsLoaded = loadedFrom != null && !installedAfterRestart,
                       IsInstalledAfterRestart = installedAfterRestart,
                       NeedsUpdate = needsUpdate && !willInstall,
                       UpdateVersion = needsUpdate && !willInstall ? listedVersion : null,
                   };
    }

    private static Row CreateSourceRow(string name, string title, string description, string details, bool isLoaded)
    {
        var loadsAfterRestart = OptionalPackagesInSourceBuilds.LoadsAfterRestart(name);
        var isLocked = OptionalPackagesInSourceBuilds.IsSelectedByEnvironment;

        string status;
        if (isLocked)
            status = $"{(isLoaded ? "Built from source" : "Not loaded")} · picked by {OptionalPackagesInSourceBuilds.EnvironmentVariableName}";
        else if (isLoaded != loadsAfterRestart)
            status = loadsAfterRestart ? "Will be built from source on restart" : "Will be skipped on restart";
        else
            status = isLoaded ? "Built from source in this TiXL build" : "Not loaded in this source build";

        return new Row
                   {
                       Name = name,
                       Title = title,
                       Description = description,
                       Details = details,
                       Status = status,
                       IsAvailable = true,
                       IsFromSource = true,
                       IsLocked = isLocked,
                       IsWanted = loadsAfterRestart,
                       IsInstalledAfterRestart = loadsAfterRestart,
                   };
    }

    /// <summary>
    /// Where a package with this extension's id is already loaded from a project of the user (its declared extension
    /// id), or null.
    /// </summary>
    private static string? FindLoadedSource(ExtensionCatalog.Extension extension)
    {
        foreach (var project in EditableSymbolProject.AllProjects)
        {
            if (string.Equals(project.CsProjectFile.ExtensionId, extension.Id, StringComparison.OrdinalIgnoreCase))
                return $"Loaded from your projects ({Path.GetFileName(project.Folder.TrimEnd('/', '\\'))})";
        }

        return null;
    }

    private static string DisplayLicence(string licence)
        => licence.StartsWith("LicenseRef-", StringComparison.Ordinal) ? licence["LicenseRef-".Length..].Replace('-', ' ') : licence;

    private static string FormatSize(long bytes) => bytes < 100_000 ? "0.1 MB" : $"{bytes / 1_000_000.0:0.#} MB";

    private static string PlatformName => OperatingSystem.IsWindows() ? "Windows" : OperatingSystem.IsMacOS() ? "macOS" : "Linux";

    private const float MinGapBetweenTitleAndDetails = 20;
    private const string HelpDocId = "Extensions";
    private const string RegistryLabel = "Community extensions are listed in a reviewed registry:";
    private const string HelpUrl = "https://help.tixl.app/using/Extensions/";

    private static readonly List<Row> _rows = [];
    private static ExtensionCatalog.CatalogState? _rowsBuiltFromCatalog;
    private static ExtensionCatalog.OperationState? _rowsBuiltFromOperation;
    private static bool _hasStagedChanges;
    private static volatile bool _restartRequested;
    private static bool _restartFailed;
    private static int _lastDrawnFrame = -2;
}
