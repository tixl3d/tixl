#nullable enable
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using T3.Core.Model;
using T3.Core.Settings;
using T3.Editor.Gui.Interaction.Variations.Model;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.UiModel;
using T3.Editor.UiModel.Helpers;

namespace T3.Editor.Compilation;

/// <summary>
/// Renames a user project: the last segment of its root namespace, its .csproj, its home operator and its folder.
/// Changing the username instead replaces the first segment of the root namespace and keeps the rest.
/// A rename is only staged while the editor runs and applied at the next start, before any project loads: the
/// running editor holds the project's assembly, file watchers and symbols under the old names, and a later save
/// would write them back.
/// </summary>
internal static class ProjectRenaming
{
    private const string CapitalizationWarning = "Project names must start with a capital letter.";

    internal sealed record PendingRename(string ProjectFolder, string OldRootNamespace, string NewRootNamespace)
    {
        [JsonIgnore]
        public string NewName { get; } = GetLastSegment(NewRootNamespace);
    }

    /// <summary>The rename staged for the project in this folder, or null. Cached, so it is cheap to call per frame.</summary>
    public static PendingRename? GetPending(string projectFolder)
    {
        foreach (var rename in Pending)
        {
            if (IsSameFolder(rename.ProjectFolder, projectFolder))
                return rename;
        }

        return null;
    }

    /// <summary>
    /// Returns why the name can't be used for a project, or null if it can. The project in
    /// <paramref name="renamedProjectFolder"/> is left out of the conflict check, so it doesn't clash with itself.
    /// </summary>
    public static string? ValidateName(string name, string? renamedProjectFolder)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Name is required.";

        if (!GraphUtils.IsValidProjectName(name))
            return $"{GraphUtils.InvalidIdentifierWarning} {CapitalizationWarning}";

        if (name.Contains('.'))
            return "Name must not contain dots.";

        // The name becomes the home symbol's class name; all-lowercase type names
        // trigger CS8981 (reserved for future language keywords) on every build.
        if (!char.IsUpper(name[0]))
            return CapitalizationWarning;

        if (IsNameTaken(name, renamedProjectFolder))
            return "A project with this name already exists.";

        return null;
    }

    /// <summary>
    /// Stages renaming the project to <paramref name="newName"/> for the next start. Takes a pinned backup first,
    /// so restoring it undoes the rename. The caller saves the project before and restarts the editor after.
    /// </summary>
    public static bool TryStage(EditableSymbolProject project, string newName, out string? error)
    {
        var folder = project.Folder;
        error = ValidateName(newName, folder);
        if (error != null)
            return false;

        var parentFolder = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(folder));
        if (parentFolder != null)
        {
            var targetFolder = Path.Combine(parentFolder, newName);
            if (Directory.Exists(targetFolder) && !IsSameFolder(targetFolder, folder))
            {
                error = $"A folder named '{newName}' already exists next to the project.";
                return false;
            }
        }

        var stagedNamespace = GetStagedRootNamespace(project);
        var newRootNamespace = stagedNamespace[..(stagedNamespace.LastIndexOf('.') + 1)] + newName;
        return TryStage([new PendingRename(folder, project.CsProjectFile.RootNamespace, newRootNamespace)], out error);
    }

    /// <summary>Collects the user's own projects whose namespace starts with the username.</summary>
    public static void CollectProjectsOfUser(string userName, List<EditableSymbolProject> projects)
    {
        projects.Clear();
        foreach (var project in EditableSymbolProject.AllProjects)
        {
            if (!project.IsBuiltIn && GetStagedRootNamespace(project).StartsWith(userName + ".", StringComparison.Ordinal))
                projects.Add(project);
        }
    }

    /// <summary>
    /// Stages moving the projects from one username to another for the next start: all of them or, on failure, none.
    /// Backs up each project first. The caller saves the projects before and restarts the editor after.
    /// </summary>
    public static bool TryStageUserNameChange(IReadOnlyList<EditableSymbolProject> projects, string oldUserName, string newUserName,
                                              out string? error)
    {
        var renames = new List<PendingRename>(projects.Count);
        foreach (var project in projects)
        {
            var newRootNamespace = newUserName + GetStagedRootNamespace(project)[oldUserName.Length..];
            if (IsRootNamespaceTaken(newRootNamespace, project))
            {
                error = $"A project with the namespace '{newRootNamespace}' already exists.";
                return false;
            }

            renames.Add(new PendingRename(project.Folder, project.CsProjectFile.RootNamespace, newRootNamespace));
        }

        return TryStage(renames, out error);
    }

    private static bool TryStage(List<PendingRename> renames, out string? error)
    {
        var tag = $"preRename{DateTime.Now:yyyyMMdd.HHmmss}";
        foreach (var rename in renames)
        {
            if (!Gui.AutoBackup.AutoBackup.CreatePinnedBackup(rename.ProjectFolder, tag, out _))
            {
                error = $"Could not back up '{rename.OldRootNamespace}', so nothing was renamed. See the log for details.";
                return false;
            }
        }

        var pending = new List<PendingRename>(Pending);
        foreach (var rename in renames)
        {
            pending.RemoveAll(other => IsSameFolder(other.ProjectFolder, rename.ProjectFolder));
            pending.Add(rename);
        }

        try
        {
            WritePending(pending);
        }
        catch (Exception e)
        {
            error = $"Could not stage the rename: {e.Message}";
            return false;
        }

        _pending = pending;
        error = null;
        return true;
    }

    /// <summary>
    /// Applies the renames staged in the previous session. Call once at startup, before projects are found and loaded.
    /// A failed rename is logged and dropped, so a broken one can't repeat on every start.
    /// </summary>
    public static void ApplyPendingRenames()
    {
        var pending = Pending;
        if (pending.Count == 0)
            return;

        try
        {
            File.Delete(PendingPath);
        }
        catch (Exception e)
        {
            Log.Warning($"Could not remove {PendingPath}, skipping project renames: {e.Message}");
            return;
        }

        var applied = new List<(PendingRename Rename, string Folder)>(pending.Count);
        foreach (var rename in pending)
        {
            try
            {
                if (TryApply(rename, out var newFolder))
                    applied.Add((rename, newFolder));
            }
            catch (Exception e)
            {
                LogFailure(rename, e);
            }
        }

        // Projects renamed together may use each other's assets, sources or packages
        foreach (var (rename, folder) in applied)
        {
            try
            {
                foreach (var (other, otherFolder) in applied)
                {
                    if (other == rename)
                        continue;

                    RewriteNamespace(folder, other.OldRootNamespace, other.NewRootNamespace);
                    RewriteDependency(folder, other, otherFolder);
                }
            }
            catch (Exception e)
            {
                LogFailure(rename, e);
            }
        }

        pending.Clear();
        return;

        static void LogFailure(PendingRename rename, Exception e)
        {
            Log.Error($"Renaming project '{rename.OldRootNamespace}' to '{rename.NewRootNamespace}' failed: {e.Message}\n"
                      + "Right-click the project and restore the 'preRename' backup to undo the partial rename.");
        }
    }

    private static bool TryApply(PendingRename rename, out string newFolder)
    {
        var folder = rename.ProjectFolder;
        newFolder = folder;
        var oldNamespace = rename.OldRootNamespace;
        if (!Directory.Exists(folder))
        {
            Log.Warning($"Can't rename project '{oldNamespace}': its folder {folder} no longer exists.");
            return false;
        }

        var csProjFiles = Directory.GetFiles(folder, "*.csproj", SearchOption.TopDirectoryOnly);
        if (csProjFiles.Length != 1)
        {
            Log.Warning($"Can't rename project '{oldNamespace}': expected one .csproj in {folder}, found {csProjFiles.Length}.");
            return false;
        }

        var csProjPath = csProjFiles[0];
        var csProjText = File.ReadAllText(csProjPath);
        var oldRootNamespaceElement = $"<RootNamespace>{oldNamespace}</RootNamespace>";
        if (!csProjText.Contains(oldRootNamespaceElement, StringComparison.Ordinal))
        {
            Log.Warning($"Can't rename project '{oldNamespace}': its root namespace changed since the rename was requested.");
            return false;
        }

        var oldName = GetLastSegment(oldNamespace);
        var newName = rename.NewName;
        var newNamespace = rename.NewRootNamespace;

        var rewrittenFiles = RewriteNamespace(folder, oldNamespace, newNamespace);

        // Rewritten in place and moved later, so a case-only rename never writes the new name over the old file.
        File.WriteAllText(csProjPath, csProjText.Replace(oldRootNamespaceElement,
                                                         $"<RootNamespace>{newNamespace}</RootNamespace>",
                                                         StringComparison.Ordinal));

        // The assembly is named after the root namespace; stale output under the old name must not be loaded.
        DeleteFolder(Path.Combine(folder, FileLocations.TempSubfolder, "bin"));
        DeleteFolder(Path.Combine(folder, FileLocations.TempSubfolder, "obj"));
        DeleteFolder(Path.Combine(folder, "bin"));
        DeleteFolder(Path.Combine(folder, "obj"));

        // A username change keeps the project's name, and with it all file and folder names
        if (newName != oldName)
        {
            RenameHomeOperator(Path.Combine(folder, FileLocations.SymbolsSubfolder), csProjText, oldName, newName);
            newFolder = RenameProjectFiles(folder, csProjPath, oldName, newName);
        }

        Log.Info($"Renamed project '{oldNamespace}' to '{newNamespace}' ({rewrittenFiles} files updated).");
        return true;
    }

    /** Renames the .csproj with its IDE companions (.csproj.DotSettings, .csproj.user) and the folder. Returns the final folder. */
    private static string RenameProjectFiles(string folder, string csProjPath, string oldName, string newName)
    {
        var oldCsProjName = Path.GetFileNameWithoutExtension(csProjPath);
        MoveFile(csProjPath, Path.Combine(folder, newName + ".csproj"));

        // Matched by exact prefix: a "Name.csproj.*" search pattern also matches "Name.csproj" itself.
        var companionPrefix = oldCsProjName + ".csproj.";
        foreach (var companion in Directory.GetFiles(folder, "*", SearchOption.TopDirectoryOnly))
        {
            var fileName = Path.GetFileName(companion);
            if (!fileName.StartsWith(companionPrefix, StringComparison.Ordinal))
                continue;

            MoveFile(companion, Path.Combine(folder, newName + ".csproj." + fileName[companionPrefix.Length..]));
        }

        var newFolder = TryRenameFolder(folder, oldName, oldCsProjName, newName);
        if (IsSameFolder(UserSettings.Config.LastOpenProjectFolder, folder))
        {
            UserSettings.Config.LastOpenProjectFolder = newFolder;
            UserSettings.Save();
        }

        return newFolder;
    }

    /// <summary>
    /// Replaces a root namespace in operator sources and symbol files, and in the asset addresses
    /// ("User.Project:images/photo.png") of presets and output setups. Returns the number of changed files.
    /// </summary>
    private static int RewriteNamespace(string projectFolder, string oldNamespace, string newNamespace)
    {
        // Whole namespace prefix only: not "Foo.User.Proj" and not "User.ProjExtras".
        var pattern = new Regex(@"(?<![\w.])" + Regex.Escape(oldNamespace) + @"(?!\w)");
        var count = 0;
        foreach (var filePath in EnumerateFilesWithNamespaces(projectFolder))
        {
            var text = File.ReadAllText(filePath);
            var replaced = pattern.Replace(text, newNamespace);
            if (replaced == text)
                continue;

            File.WriteAllText(filePath, replaced);
            count++;
        }

        return count;
    }

    /** Follows a renamed project in the declared dependencies. One with its own extension id keeps being found by that. */
    private static void RewriteDependency(string projectFolder, PendingRename dependency, string dependencyFolder)
    {
        foreach (var filePath in Directory.GetFiles(dependencyFolder, "*.csproj", SearchOption.TopDirectoryOnly))
        {
            if (File.ReadAllText(filePath).Contains($"<{PropertyType.TixlExtensionId}>", StringComparison.Ordinal))
                return;
        }

        foreach (var filePath in Directory.GetFiles(projectFolder, "*.csproj", SearchOption.TopDirectoryOnly))
        {
            var text = File.ReadAllText(filePath);
            var replaced = text.Replace($"Include=\"{dependency.OldRootNamespace}\"",
                                        $"Include=\"{dependency.NewRootNamespace}\"",
                                        StringComparison.OrdinalIgnoreCase);
            if (replaced != text)
                File.WriteAllText(filePath, replaced);
        }
    }

    private static IEnumerable<string> EnumerateFilesWithNamespaces(string projectFolder)
    {
        foreach (var subFolder in _subFoldersWithNamespaces)
        {
            var folder = Path.Combine(projectFolder, subFolder);
            if (!Directory.Exists(folder))
                continue;

            foreach (var filePath in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                if (_extensionsWithNamespaces.Contains(Path.GetExtension(filePath)))
                    yield return filePath;
            }
        }
    }

    /// <summary>
    /// New projects name their home operator after the project. Keep that in step, but leave a home operator
    /// the user has renamed alone.
    /// </summary>
    private static void RenameHomeOperator(string symbolsFolder, string csProjText, string oldName, string newName)
    {
        if (!Directory.Exists(symbolsFolder))
            return;

        var homeGuid = Regex.Match(csProjText, @"<HomeGuid>([^<]+)</HomeGuid>").Groups[1].Value.Trim();
        if (string.IsNullOrEmpty(homeGuid))
            return;

        foreach (var sourcePath in Directory.EnumerateFiles(symbolsFolder, oldName + EditorSymbolPackage.SourceCodeExtension, SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(sourcePath);
            if (!source.Contains(homeGuid, StringComparison.OrdinalIgnoreCase))
                continue;

            var directory = Path.GetDirectoryName(sourcePath)!;
            var newSourcePath = Path.Combine(directory, newName + EditorSymbolPackage.SourceCodeExtension);
            var newSymbolPath = Path.Combine(directory, newName + SymbolPackage.SymbolExtension);
            var newSymbolUiPath = Path.Combine(directory, newName + EditorSymbolPackage.SymbolUiExtension);
            if (!IsCaseOnlyChange(oldName, newName)
                && (File.Exists(newSourcePath) || File.Exists(newSymbolPath) || File.Exists(newSymbolUiPath)))
            {
                Log.Warning($"Kept the home operator name '{oldName}': an operator named '{newName}' already exists.");
                return;
            }

            File.WriteAllText(sourcePath, Regex.Replace(source, @"\b" + Regex.Escape(oldName) + @"\b", newName));
            MoveFile(sourcePath, newSourcePath);

            var symbolUiPath = Path.Combine(directory, oldName + EditorSymbolPackage.SymbolUiExtension);
            if (File.Exists(symbolUiPath))
            {
                var symbolUi = File.ReadAllText(symbolUiPath).Replace($"/*{oldName}*/", $"/*{newName}*/", StringComparison.Ordinal);
                File.WriteAllText(symbolUiPath, symbolUi);
                MoveFile(symbolUiPath, newSymbolUiPath);
            }

            var symbolPath = Path.Combine(directory, oldName + SymbolPackage.SymbolExtension);
            if (File.Exists(symbolPath))
                MoveFile(symbolPath, newSymbolPath);

            return;
        }
    }

    /// <summary>
    /// Renames the folder if it carries the project's name; a folder the user named differently keeps its name.
    /// Failing here is harmless (projects are found by their .csproj), so it only warns. Returns the final folder.
    /// </summary>
    private static string TryRenameFolder(string folder, string oldName, string oldCsProjName, string newName)
    {
        var trimmed = Path.TrimEndingDirectorySeparator(folder);
        var folderName = Path.GetFileName(trimmed);
        var parent = Path.GetDirectoryName(trimmed);
        if (parent == null
            || (!folderName.Equals(oldName, StringComparison.OrdinalIgnoreCase)
                && !folderName.Equals(oldCsProjName, StringComparison.OrdinalIgnoreCase)))
        {
            return folder;
        }

        var target = Path.Combine(parent, newName);
        if (folderName == newName)
            return folder;

        try
        {
            if (IsCaseOnlyChange(folderName, newName))
            {
                // Case-insensitive file systems treat a case-only rename as a move onto itself.
                var intermediate = Path.Combine(parent, newName + ".renaming");
                Directory.Move(trimmed, intermediate);
                Directory.Move(intermediate, target);
            }
            else if (Directory.Exists(target))
            {
                Log.Warning($"Kept the project folder {folder}: {target} already exists.");
                return folder;
            }
            else
            {
                Directory.Move(trimmed, target);
            }
        }
        catch (Exception e)
        {
            Log.Warning($"The project was renamed, but its folder {folder} could not be: {e.Message}");
            return folder;
        }

        return target;
    }

    private static bool IsNameTaken(string name, string? renamedProjectFolder)
    {
        foreach (var package in SymbolPackage.AllPackages)
        {
            if (package is not EditorSymbolPackage { HasHome: true } editorPackage)
                continue;

            if (renamedProjectFolder != null && IsSameFolder(editorPackage.Folder, renamedProjectFolder))
                continue;

            if (IsLastSegment(name, editorPackage.AssemblyInformation.Name))
                return true;
        }

        foreach (var rename in Pending)
        {
            if (renamedProjectFolder != null && IsSameFolder(rename.ProjectFolder, renamedProjectFolder))
                continue;

            if (rename.NewName.Equals(name, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static bool IsRootNamespaceTaken(string rootNamespace, EditableSymbolProject renamedProject)
    {
        foreach (var package in SymbolPackage.AllPackages)
        {
            if (package == renamedProject)
                continue;

            var otherNamespace = package is EditableSymbolProject project ? GetStagedRootNamespace(project) : package.RootNamespace;
            if (otherNamespace.Equals(rootNamespace, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /** The root namespace the project will have after the next start. */
    private static string GetStagedRootNamespace(EditableSymbolProject project)
    {
        return GetPending(project.Folder)?.NewRootNamespace ?? project.CsProjectFile.RootNamespace;
    }

    private static string GetLastSegment(string dottedName) => dottedName[(dottedName.LastIndexOf('.') + 1)..];

    private static bool IsLastSegment(string name, ReadOnlySpan<char> dottedName)
    {
        var lastDot = dottedName.LastIndexOf('.');
        return dottedName[(lastDot + 1)..].Equals(name, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsCaseOnlyChange(string a, string b) => a != b && a.Equals(b, StringComparison.OrdinalIgnoreCase);

    private static bool IsSameFolder(string? a, string? b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b))
            return false;

        return IsSamePath(Path.TrimEndingDirectorySeparator(a), Path.TrimEndingDirectorySeparator(b));
    }

    private static bool IsSamePath(string a, string b)
    {
        return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
    }

    private static void MoveFile(string source, string target)
    {
        if (source == target)
            return;

        if (IsCaseOnlyChange(source, target))
        {
            var intermediate = target + ".renaming";
            File.Move(source, intermediate);
            File.Move(intermediate, target);
            return;
        }

        File.Move(source, target);
    }

    private static void DeleteFolder(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch (Exception e)
        {
            Log.Warning($"Could not delete {path}: {e.Message}");
        }
    }

    private static List<PendingRename> Pending => _pending ??= ReadPending();

    private static List<PendingRename> ReadPending()
    {
        try
        {
            if (File.Exists(PendingPath))
                return JsonSerializer.Deserialize<List<PendingRename>>(File.ReadAllText(PendingPath)) ?? [];
        }
        catch (Exception e)
        {
            Log.Warning($"Could not read staged project renames from {PendingPath}: {e.Message}");
        }

        return [];
    }

    private static void WritePending(List<PendingRename> pending)
    {
        Directory.CreateDirectory(FileLocations.SettingsDirectory);
        File.WriteAllText(PendingPath, JsonSerializer.Serialize(pending, _jsonOptions));
    }

    private static string PendingPath => Path.Combine(FileLocations.SettingsDirectory, "pendingProjectRenames.json");

    private static readonly string[] _subFoldersWithNamespaces =
        [
            FileLocations.SymbolsSubfolder,
            Path.Combine(FileLocations.MetaSubFolder, SymbolVariationPool.VariationsSubFolder),
            Path.Combine(FileLocations.MetaSubFolder, T3.Core.Output.Setup.FolderName),
        ];

    private static readonly HashSet<string> _extensionsWithNamespaces =
        new(StringComparer.OrdinalIgnoreCase)
            {
                EditorSymbolPackage.SourceCodeExtension,
                SymbolPackage.SymbolExtension,
                EditorSymbolPackage.SymbolUiExtension,
                ".var",
                ".json",
            };

    private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };
    private static List<PendingRename>? _pending;
}
