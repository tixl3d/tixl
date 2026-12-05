#nullable enable
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Build.Construction;
using T3.Core.Compilation;
using T3.Core.Settings;
using T3.Editor.Gui.UiHelpers;
using Encoding = System.Text.Encoding;

// ReSharper disable SuggestBaseTypeForParameterInConstructor

namespace T3.Editor.Compilation;

/// <summary>
/// A class that assists in the creation, modification, and compilation of a csproj file.
/// Each editable project is currently represented by a csproj file, which is compiled and loaded at runtime.
/// There are several unusual properties in the csproj file that are used to accommodate T3's feature set - see <see cref="ProjectXml"/>
/// for more details. This can be considered a higher-level utility class that provides simple compilation methods, and provides
/// straightforward access to properties within the csproj file.
/// </summary>
internal sealed class CsProjectFile
{
    /// <summary>
    /// The path to the csproj file.
    /// </summary>
    public string FullPath => _projectRootElement.FullPath;

    /// <summary>
    /// The directory containing the csproj file.
    /// </summary>
    public string Directory => _projectRootElement.DirectoryPath;

    /// <summary>
    /// The name of the csproj file.
    /// </summary>
    public string Name => Path.GetFileNameWithoutExtension(FullPath);

    /// <summary>
    /// The root namespace of the project, as defined in the csproj file.
    /// </summary>
    public string RootNamespace => _projectRootElement.GetOrAddProperty(PropertyType.RootNamespace, Name);

    /// <summary>
    /// The version string of the project, as defined in the csproj file.
    /// </summary>
    public string VersionString => _projectRootElement.GetOrAddProperty(PropertyType.VersionPrefix, "1.0.0");

    /// <summary>
    /// The id the project is published under as an extension: <c>&lt;owner&gt;.&lt;Name&gt;</c> from TixlExtensionId, so it
    /// can differ from the root namespace users see in the symbol library. Falls back to the root namespace.
    /// </summary>
    /** Writes the version the project is released as (VersionPrefix) and saves the project file. */
    public void SetVersion(string version)
    {
        _projectRootElement.SetOrAddProperty(PropertyType.VersionPrefix, version);
        UpdateLastModifiedDate();
    }

    public string ExtensionId => _projectRootElement.GetPropertyOrNull(PropertyType.TixlExtensionId) ?? RootNamespace;

    /** A package property such as Title or PackageLicenseExpression, or null if the project doesn't set it. */
    public string? GetPackageProperty(PropertyType propertyType) => _projectRootElement.GetPropertyOrNull(propertyType);

    /** The Title property, cached because the Hub draws it every frame. Null if the project doesn't set one. */
    public string? Title
    {
        get
        {
            if (!_isTitleRead)
            {
                _title = GetPackageProperty(PropertyType.Title);
                _isTitleRead = true;
            }

            return _title;
        }
    }

    /** Sets a package property such as Title, or removes it when the value is empty, and saves the project file. */
    public void SetPackageProperty(PropertyType propertyType, string? value)
    {
        if (propertyType == PropertyType.Title)
            _isTitleRead = false;

        if (string.IsNullOrWhiteSpace(value))
            _projectRootElement.RemoveProperty(propertyType);
        else
            _projectRootElement.SetOrAddProperty(propertyType, value.Trim());

        UpdateLastModifiedDate();
    }

    /** The packages this project declares it depends on, read from the project file. */
    public List<PackageDependency> GetDependencies() => _projectRootElement.GetOperatorPackages();

    /** Replaces the declared dependencies and saves the project file. They take effect without a recompile. */
    public void SetDependencies(IReadOnlyList<PackageDependency> dependencies)
    {
        _projectRootElement.SetOperatorPackages(dependencies);
        UpdateLastModifiedDate();
    }

    public Guid PackageId
    {
        get
        {
            var idString = _projectRootElement.GetOrAddProperty(PropertyType.PackageId, string.Empty);
            return Guid.TryParse(idString, out var id) 
                       ? id 
                       : Guid.Empty;
        }
    }

    /// <summary>
    /// Returns the target dotnet framework for the project, or adds the default framework if none is found and returns that.
    /// </summary>
    private string TargetFramework => _projectRootElement.GetOrAddProperty(PropertyType.TargetFramework, ProjectXml.TargetFramework);
    
    /// <summary>
    /// Earlier versions could archive a project so it wasn't loaded. That feature is gone; this removes the flag
    /// from a project that is still archived, so it loads like any other. Saves the file and returns true if the
    /// flag was set. A flag set to false is left alone to avoid rewriting every project file.
    /// </summary>
    public bool TryRemoveArchivedFlag()
    {
        var propertyName = PropertyType.IsArchived.GetItemName();
        foreach (var property in _projectRootElement.Properties)
        {
            if (property.Name != propertyName)
                continue;

            if (!string.Equals(property.Value.Trim(), "true", StringComparison.OrdinalIgnoreCase))
                return false;

            property.Parent.RemoveChild(property);
            UpdateLastModifiedDate(); // This saves the file
            return true;
        }

        return false;
    }
    
    /// <summary>
    /// The project's on-disk format from the csproj marker, or Unknown when unmarked. Reads without
    /// adding the property - an unmarked csproj must stay unmarked until it is actually migrated
    /// (see <see cref="Migrations.ProjectFormatMigration"/>, which sniffs unmarked projects).
    /// </summary>
    public Migrations.ProjectFormats.ProjectFormat ProjectFormat
    {
        get
        {
            var value = _projectRootElement.GetOrAddProperty(PropertyType.ProjectFormatVersion);
            return int.TryParse(value, out var version)
                       ? (Migrations.ProjectFormats.ProjectFormat)version
                       : Migrations.ProjectFormats.ProjectFormat.Unknown;
        }
    }

    /// <summary>Stamps the format marker (removing the pre-release marker name) and saves.</summary>
    public void SetProjectFormat(Migrations.ProjectFormats.ProjectFormat format)
    {
        _projectRootElement.SetOrAddProperty(PropertyType.ProjectFormatVersion, ((int)format).ToString());
        RemoveProperty("ProjectStructureVersion");
        UpdateLastModifiedDate(); // This saves the file
    }

    /// <summary>
    /// Format V1 -> V2: rewrites the release content includes for operator files (.t3/.t3ui/.cs) to
    /// the Symbols folder. Saved by the format stamping that follows in the migration step.
    /// </summary>
    public void MigrateContentIncludesToSymbolsFolder()
    {
        foreach (var item in _projectRootElement.Items)
        {
            if (item.ItemType != ItemType.Content.GetItemName())
                continue;

            var include = item.Include.Replace('\\', '/');
            if (include is not ("**/*.t3" or "**/*.t3ui" or "**/*.cs"))
                continue;

            item.Include = FileLocations.SymbolsSubfolder + '/' + include;

            // The V1 root-level glob needed bin/obj excluded; rooted in Symbols/ they can't match anymore
            item.Exclude = string.Empty;
        }
    }

    /// <summary>
    /// Format V2 -> V3: points the ClearBuildOutput target at the property-based output directory,
    /// so it follows wherever Directory.Build.props roots the build. Saved by the format stamping.
    /// </summary>
    public void MigrateCleanBuildTargetToBaseOutputPath()
    {
        foreach (var target in _projectRootElement.Targets)
        {
            if (target.Name != "ClearBuildOutput")
                continue;

            foreach (var task in target.Tasks)
            {
                if (task.Name != "RemoveDir")
                    continue;

                var directories = task.GetParameter("Directories").Replace('\\', '/');
                if (directories == "bin/$(Configuration)")
                {
                    task.SetParameter("Directories", ProjectXml.CleanBuildDirectory);
                }
            }
        }
    }

    /// <summary>
    /// Format V3 -> V4: points the global using aliases at the graphics facade. A SharpDX alias is
    /// mapped by <paramref name="mapSharpDxTypeName"/> and renamed after its new type; one that
    /// collides with an alias the project already has is dropped. Facade aliases that new projects
    /// get are added when missing. Returns whether anything changed; saved by the format stamping.
    /// </summary>
    public bool MigrateUsingsToGraphicsFacade(Func<string, string?> mapSharpDxTypeName)
    {
        var changed = false;
        var existingIncludes = new HashSet<string>();
        var usingItems = new List<ProjectItemElement>();
        foreach (var item in _projectRootElement.Items)
        {
            if (item.ItemType != ProjectXml.UsingItemName)
                continue;

            usingItems.Add(item);
            existingIncludes.Add(item.Include);
        }

        foreach (var item in usingItems)
        {
            if (!item.Include.StartsWith("SharpDX", StringComparison.Ordinal))
                continue;

            var mapped = mapSharpDxTypeName(item.Include);
            if (mapped == null)
            {
                Log.Warning($"{Name}: keeping the global using for {item.Include}, which has no counterpart on the graphics facade.");
                continue;
            }

            if (existingIncludes.Contains(mapped))
            {
                item.Parent.RemoveChild(item);
                changed = true;
                continue;
            }

            existingIncludes.Remove(item.Include);
            existingIncludes.Add(mapped);
            item.Include = mapped;

            // The alias follows the type name, as in every alias the editor writes
            foreach (var metadata in item.Metadata)
            {
                if (metadata.Name == "Alias")
                    metadata.Value = mapped[(mapped.LastIndexOf('.') + 1)..];
            }

            changed = true;
        }

        changed |= _projectRootElement.AddMissingGraphicsFacadeUsings(existingIncludes);
        return changed;
    }

    /// <summary>
    /// Format V3 -> V4: references the facade assemblies and drops the SharpDX ones, unless a source
    /// still needs them. Returns whether anything changed; saved by the format stamping.
    /// </summary>
    public bool MigrateReferencesToGraphicsFacade(bool keepSharpDxReferences)
    {
        var changed = _projectRootElement.AddMissingDefaultReferences();
        if (keepSharpDxReferences)
            return changed;

        var referenceItemName = ItemType.EditorReference.GetItemName();
        var sharpDxReferences = new List<ProjectItemElement>();
        foreach (var item in _projectRootElement.Items)
        {
            if (item.ItemType == referenceItemName && item.Include.Contains("SharpDX", StringComparison.Ordinal))
                sharpDxReferences.Add(item);
        }

        foreach (var item in sharpDxReferences)
        {
            item.Parent.RemoveChild(item);
            changed = true;
        }

        return changed;
    }

    /// <summary>True when the project references an editor assembly whose file name starts with the given prefix.</summary>
    public bool ReferencesEditorAssembly(string fileNamePrefix)
    {
        var referenceItemName = ItemType.EditorReference.GetItemName();
        foreach (var item in _projectRootElement.Items)
        {
            if (item.ItemType != referenceItemName || !item.Include.Contains(ProjectSetup.EnvironmentVariableName))
                continue;

            var fileName = Path.GetFileName(item.Include.Replace('\\', '/'));
            if (fileName.StartsWith(fileNamePrefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private void RemoveProperty(string propertyName)
    {
        foreach (var property in _projectRootElement.Properties)
        {
            if (property.Name != propertyName)
                continue;

            property.Parent.RemoveChild(property);
            return;
        }
    }

    public DateTime CreatedAt => _fileInfo.CreationTimeUtc;
    public DateTime ModifiedAt => _fileInfo.LastWriteTimeUtc;

    private CsProjectFile(ProjectRootElement projectRootElement) : this(projectRootElement, new FileInfo(projectRootElement.FullPath))
    {
    }

    private CsProjectFile(ProjectRootElement projectRootElement, FileInfo fileInfo)
    {
        _projectRootElement = projectRootElement;
        _fileInfo = fileInfo;

        var targetFramework = TargetFramework;

        // check if the project needs its dotnet version upgraded. If so, update the project file accordingly.
        if (!ProjectXml.FrameworkIsCurrent(targetFramework))
        {
            var newFramework = ProjectXml.UpdateFramework(targetFramework);
            _projectRootElement.SetOrAddProperty(PropertyType.TargetFramework, newFramework);
        }

        // Build output lives under .temp/ (project format V3); the Directory.Build.props written by
        // ProjectXml.WriteBuildOutputProps is what makes MSBuild agree with these paths.
        var dir = Directory;
        _releaseRootDirectory = Path.Combine(dir, FileLocations.TempSubfolder, "bin", "Release");
        _debugRootDirectory = Path.Combine(dir, FileLocations.TempSubfolder, "bin", "Debug");
    }

    /// <summary>
    /// Details about a loaded csproj file, including any errors that occurred during loading.
    /// </summary>
    public readonly struct CsProjectLoadInfo
    {
        public readonly string? Error;

        /// <summary>The exception that aborted the load, when there was one — lets callers classify the failure (e.g. access denied).</summary>
        public readonly Exception? Exception;
        public readonly CsProjectFile? CsProjectFile;
        public readonly bool NeedsUpgrade;
        public readonly bool NeedsRecompile;
        public readonly List<string> Warnings = [];

        internal CsProjectLoadInfo(CsProjectFile? file, string? error, Exception? exception = null)
        {
            Error = error;
            Exception = exception;
            CsProjectFile = file;

            if (file == null)
            {
                NeedsUpgrade = false;
                NeedsRecompile = false;
                return;
            }

            var targetFramework = file.TargetFramework;
            var currentFramework = RuntimeInformation.FrameworkDescription;

            // todo - additional version checks
            var needsUpgrade = !targetFramework.Contains(currentFramework);
            NeedsUpgrade = needsUpgrade;

            var csProjContents = file._projectRootElement;

            // 1. Migration: Ensure PackageId exists
            var currentPackageId = csProjContents.GetOrAddProperty(PropertyType.PackageId, string.Empty);

            if (string.IsNullOrWhiteSpace(currentPackageId) || currentPackageId == Guid.Empty.ToString())
            {
                var newId = Guid.NewGuid().ToString();
                csProjContents.SetOrAddProperty(PropertyType.PackageId, newId);
                Warnings.Add($"Assigned new unique PackageId ({newId}) to {file.Name}");
                Log.Info($"Migrated {file.Name} with stable PackageId: {newId}");
            }

            // 2. Migration: Repair/Update CreatePackageInfo target
            var packageTarget = csProjContents.Targets.FirstOrDefault(t => t.Name == "CreatePackageInfo");

            // Check if the target is missing the PackageId field in its JSON template
            bool isOutdated = packageTarget != null &&
                              !packageTarget.Children
                                            .OfType<ProjectPropertyGroupElement>()
                                            .Any(g => g.Properties.Any(p => p.Value.Contains("PackageId")));

            if (packageTarget == null || isOutdated)
            {
                if (packageTarget != null)
                {
                    csProjContents.RemoveChild(packageTarget);
                    Warnings.Add($"Updating outdated CreatePackageInfo target in {file.Name}");
                }

                // Re-inject the latest target defined in ProjectXml
                csProjContents.AddPackageInfoTarget();
            }

            // 3. Hotfixes: check items for correctness
            foreach (var group in csProjContents.ItemGroups)
            {
                foreach (var item in group.Items)
                {
                    #region Hotfix June-2-2025
                    if (item.ItemType == "Reference" && item.Include.Contains(ProjectSetup.EnvironmentVariableName))
                    {
                        foreach (var metadata in item.Metadata)
                        {
                            if (!metadata.ExpressedAsAttribute || metadata.Name != "Private") continue;
                            if (metadata.Value == "false")
                                continue;

                            metadata.Value = "false";
                            var warning = $"Modified {item} ({item.Include}) to set {metadata.Name} to {metadata.Value}";
                            Warnings.Add(warning);
                            Log.Warning(warning);
                        }
                    }
                    
                    // Migration: Update Resources inclusion to Assets
                    if (item.ItemType == "Content" && item.Include.Contains("Resources/"))
                    {
                        // 1. Update the inclusion path
                        item.Include = item.Include.Replace("Resources/", "Assets/");

                        // 2. Update the Link metadata if it exists
                        foreach (var metadata in item.Metadata)
                        {
                            if (metadata.Name == "Link" && metadata.Value.Contains("Resources/"))
                            {
                                metadata.Value = metadata.Value.Replace("Resources/", "Assets/");
                            }
                        }

                        Warnings.Add($"Automated migration of content paths from Resources/ to Assets/ in {file.Name}");
                        // This triggers csProjContents.HasUnsavedChanges, which causes the file to be saved automatically below
                    }                    
                    
                    #endregion
                }
            }

            // 4. Hotfixes: Check properties for correctness
            var outputPathPropertyName = PropertyType.OutputPath.GetItemName();
            foreach (var group in csProjContents.PropertyGroups)
            {
                foreach (var property in group.Properties)
                {
                    if (property == null)
                        continue;

                    #region Project updates post-June-26-2025
                    if (property.Name == outputPathPropertyName)
                    {
                        Log.Debug($"Removing OutputPath property from {file.FullPath}");
                        group.RemoveChild(property);
                        Warnings.Add($"Removed OutputPath property from {file.FullPath}");
                    }
                    #endregion
                }
            }

            if (csProjContents.AddCleanBuildTarget())
            {
                Warnings.Add($"Added or updated Release-only clean build target in {file.FullPath}");
            }

            // 5. Finalize changes and trigger recompile if necessary
            if (csProjContents.HasUnsavedChanges)
            {
                Warnings.Add($"Saving corrections to {file.FullPath}");
                try
                {
                    csProjContents.Save();
                }
                catch (Exception e)
                {
                    Warnings.Add($"Failed to save project file {file.FullPath}: {e.Message}");
                    Log.Error($"Failed to save project file {file.FullPath}: {e}");
                }

                NeedsRecompile = true;
            }

            if (!NeedsRecompile)
            {
                var versionInfoDirectory = file.GetBuildTargetDirectory();
                if (!AssemblyInformation.TryLoadReleaseInfo(versionInfoDirectory, out _))
                {
                    NeedsRecompile = true;
                    Warnings.Add($"{file.Name} needs to be compiled because the version info file does not exist.");
                }
                else if (!SourceManifest.IsBuildCurrent(file, versionInfoDirectory, out var reason))
                {
                    NeedsRecompile = true;
                    Warnings.Add($"{file.Name} needs to be compiled because {reason}.");
                }
            }
        }
    }

    /// <summary>
    /// Loads the csproj file at the given path, returning a <see cref="CsProjectLoadInfo"/> struct that contains the loaded file and any errors.
    /// Does not actually handle any assemblies or type loading - it's just a way to load the xml file.
    /// </summary>
    /// <returns>True if successful</returns>
    public static bool TryLoad(FileInfo fileInfo, out CsProjectLoadInfo loadInfo)
    {
        bool success;
        var filePath = fileInfo.FullName;
        try
        {
            var fileContents = ProjectRootElement.Open(filePath);
            if (fileContents == null)
            {
                loadInfo = new CsProjectLoadInfo(null, $"Failed to open project file at \"{filePath}\"");
                success = false;
            }
            else
            {
                loadInfo = new CsProjectLoadInfo(new CsProjectFile(fileContents, fileInfo), null);
                success = true;
            }
        }
        catch (Exception e)
        {
            var error = $"Failed to open project file at \"{filePath}\":\n{e}";
            loadInfo = new CsProjectLoadInfo(null, error, e);
            success = false;
        }

        // log any warnings that were generated during the load
        if (loadInfo.Warnings.Count > 0)
        {
            var name = loadInfo.CsProjectFile?.Name ?? Path.GetFileName(filePath);
            foreach (var warning in loadInfo.Warnings)
            {
                Log.Warning($"{name} {warning}");
            }
        }

        return success;
    }

    /// <summary>
    /// Returns the directory where the primary dll for this project is built. This directory may or may not exist, as this is simply a "functional"
    /// way to generate the directory path.
    /// </summary>
    public string GetBuildTargetDirectory(Compiler.BuildMode buildMode = EditorBuildMode)
    {
        // this functionality should mirror the way that <OutputPath> is defined in the csproj files
        return Path.Combine(GetRootDirectory(buildMode), TargetFramework);
    }

    /// <summary>
    /// Returns the debug & release build directories for this project.
    /// </summary>
    /// <param name="buildMode"></param>
    /// <returns></returns>
    private string GetRootDirectory(Compiler.BuildMode buildMode) => buildMode == Compiler.BuildMode.Debug ? _debugRootDirectory : _releaseRootDirectory;

    // todo - rate limit recompiles for when multiple files change
    /// <summary>
    /// Compiles/recompiles this project in debug mode for runtime use in the Editor.
    /// </summary>
    /// <param name="nugetRestore">True if NuGet packages should be restored</param>
    /// <param name="output">The output of the compilation process</param>
    /// <returns>True if successful</returns>
    public bool TryRecompile(bool nugetRestore, [NotNullWhen(false)] out string? output)
    {
        using var activity = MainThreadActivity.Begin(nugetRestore ? "compile-restore" : "compile", $"Compiling {Name}...");
        var sources = SourceManifest.Capture(this);
        if (!Compiler.TryCompile(this, EditorBuildMode, nugetRestore, out output))
        {
            return false;
        }

        sources.SaveForBuild(GetBuildTargetDirectory(EditorBuildMode));
        return true;
    }

    /// <summary>
    /// For building release-mode assemblies for use in the Player. All other runtime-compilation is done in debug mode.
    /// </summary>
    /// <param name="nugetRestore">True if NuGet packages should be restored</param>
    /// <param name="output">Compilation process output in case of failure</param>
    /// <returns>True if successful</returns>
    public bool TryCompileRelease(bool nugetRestore, [NotNullWhen(false)] out string? output)
    {
        return Compiler.TryCompile(this, PlayerBuildMode, nugetRestore, out output);
    }

    /// <summary>
    /// Updates the last modified date of the project file by re-saving the project XML.
    /// </summary>
    public void UpdateLastModifiedDate()
    {
        // we can set the last modified date by re-saving the project xml
        using var textWriter = new StreamWriter(_projectRootElement.FullPath);
        try
        {
            _projectRootElement.Save(textWriter);
            _fileInfo.Refresh();
        }
        catch (Exception e)
        {
            Log.Error($"{Name}: Failed to save project file {_projectRootElement.FullPath}: {e}");
        }
    }

    // todo- use Microsoft.Build.Construction and Microsoft.Build.Evaluation
    /// <summary>
    /// Creates a new .csproj file and populates all required files for a new T3 project.
    /// </summary>
    /// <param name="projectName">The name of the new project</param>
    /// <param name="nameSpace">The root namespace of the new project</param>
    /// <param name="shareResources">True if the project should share its resources with other packages</param>
    /// <param name="parentDirectory">The directory inside which the new project should be created. The project will actually reside inside
    /// "parentDirectory/projectName"</param>
    /// <returns></returns>
    /// <remarks>
    /// todo - find a better home for this
    /// todo: - files copied into the new project should be generated at runtime where possible -
    /// for example, the default home canvas symbol/symbolui
    /// should probably be copied from the Examples package wholesale, with replaced guids.
    /// </remarks>
    public static CsProjectFile CreateNewProject(string projectName, string nameSpace, bool shareResources, string parentDirectory)
    {
        var defaultHomeDir = Path.Combine(FileLocations.ReadOnlySettingsPath, "default-home");
        var files = System.IO.Directory.EnumerateFiles(defaultHomeDir, "*");
        string destinationDirectory = Path.Combine(parentDirectory, projectName);
        destinationDirectory = Path.GetFullPath(destinationDirectory);
        System.IO.Directory.CreateDirectory(destinationDirectory);

        var dependenciesDirectory = Path.Combine(destinationDirectory, ProjectXml.DependenciesFolder);
        System.IO.Directory.CreateDirectory(dependenciesDirectory);

        var resourcesDirectory = Path.Combine(destinationDirectory, FileLocations.AssetsSubfolder);
        System.IO.Directory.CreateDirectory(resourcesDirectory);

        string placeholderDependencyPath = Path.Combine(dependenciesDirectory, "PlaceNativeDllDependenciesHere.txt");
        File.Create(placeholderDependencyPath).Dispose();

        // todo - use source generation and direct type references instead of this copy and replace strategy
        const string guidPlaceholder = "{{GUID}}";
        const string nameSpacePlaceholder = "{{NAMESPACE}}";
        const string usernamePlaceholder = "{{USER}}";
        const string shareResourcesPlaceholder = "{{SHARE_RESOURCES}}";
        const string projectNamePlaceholder = "{{PROJ}}";

        var shouldShareResources = shareResources ? "true" : "false";
        var username = nameSpace.Split('.').First();

        var packageId = Guid.NewGuid();
        var homeId = Guid.NewGuid();
        var homeGuidString = homeId.ToString();

        var projRoot = ProjectXml.CreateNewProjectRootElement(nameSpace, homeId, packageId);

        ProjectXml.WriteBuildOutputProps(destinationDirectory);

        // Operator files live in the Symbols folder - the only place symbol discovery looks
        var symbolsDirectory = Path.Combine(destinationDirectory, FileLocations.SymbolsSubfolder);
        System.IO.Directory.CreateDirectory(symbolsDirectory);

        foreach (var file in files)
        {
            var text = File.ReadAllText(file)
                           .Replace(projectNamePlaceholder, projectName)
                           .Replace(guidPlaceholder, homeGuidString)
                           .Replace(nameSpacePlaceholder, nameSpace)
                           .Replace(usernamePlaceholder, username)
                           .Replace(shareResourcesPlaceholder, shouldShareResources);

            var destinationFilePath = Path.Combine(symbolsDirectory, Path.GetFileName(file))
                                          .Replace(projectNamePlaceholder, projectName)
                                          .Replace(guidPlaceholder, homeGuidString);

            File.WriteAllText(destinationFilePath, text);
        }

        projRoot.FullPath = Path.Combine(destinationDirectory, $"{projectName}.csproj");
        projRoot.Save(Encoding.UTF8);
        ProjectXml.WriteRiderNamespaceSettings(projRoot.FullPath);
        return new CsProjectFile(projRoot);
    }

    internal const Compiler.BuildMode EditorBuildMode = Compiler.BuildMode.Debug;
    internal const Compiler.BuildMode PlayerBuildMode = Compiler.BuildMode.Release;

    private readonly string _releaseRootDirectory;
    private readonly string _debugRootDirectory;
    private readonly ProjectRootElement _projectRootElement;
    private readonly FileInfo _fileInfo;
    private string? _title;
    private bool _isTitleRead;
}