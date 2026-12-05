#nullable enable
using System.Diagnostics.CodeAnalysis;
using System.IO;
using T3.Core.Model;
using T3.Editor.ExtensionPackages;
using T3.Editor.UiModel;

namespace T3.Editor.Compilation;

/// <summary>
/// A package a project declares it depends on: the dependency's extension id (see
/// <see cref="CsProjectFile.ExtensionId"/>) and the lowest version the project works with.
/// </summary>
internal sealed record PackageDependency(string Id, Version MinVersion, bool ResourcesOnly = false);

/// <summary>
/// Resolves declared package dependencies against the loaded packages and finds the packages a project's operators
/// use. Symbols resolve globally by Guid, so a declaration never changes what a project can use: it documents what
/// the project needs and lets the editor warn when that is missing.
/// </summary>
internal static class PackageDependencies
{
    internal enum Status
    {
        Loaded,
        Outdated,
        Missing,
    }

    internal readonly record struct Resolution(PackageDependency Dependency, Status Status, SymbolPackage? Package, Version? LoadedVersion);

    /// <summary>
    /// Packages that ship with every TiXL install (Lib, Types, Examples, Io, ...) are always loaded, so projects use
    /// them without declaring them. Optional packages, installed as extensions in releases, are not.
    /// </summary>
    internal static bool IsImplicit(SymbolPackage package)
    {
        if (package is EditableSymbolProject project)
            return project.IsBuiltIn && !OptionalPackagesInSourceBuilds.IsOptional(project.Folder);

        return !InstalledExtensions.ContainsPackageFolder(package.Folder) && !OptionalPackagesInSourceBuilds.IsOptional(package.Folder);
    }

    /// <summary>
    /// The id dependencies use for a loaded package: the extension id of an editable project, the registry id of an
    /// installed extension, or the root namespace of a package shipped with TiXL.
    /// </summary>
    internal static string GetId(SymbolPackage package)
    {
        if (package is EditableSymbolProject project)
            return project.CsProjectFile.ExtensionId;

        if (TryGetInstalledExtension(package, out var installed))
            return installed.Id;

        return package.Name;
    }

    internal static Version GetVersion(SymbolPackage package)
    {
        if (package is EditableSymbolProject project)
            return Version.TryParse(project.CsProjectFile.VersionString, out var projectVersion) ? projectVersion : new Version(0, 0);

        if (TryGetInstalledExtension(package, out var installed) && Version.TryParse(installed.Version, out var installedVersion))
            return installedVersion;

        return package.AssemblyInformation.TryGetReleaseInfo(out var releaseInfo) ? releaseInfo.Version : new Version(0, 0);
    }

    /** A user-facing name for the package: the project file's Title, the installed extension's title, or its name. */
    internal static string GetTitle(SymbolPackage package)
    {
        if (package is EditableSymbolProject project)
            return project.CsProjectFile.Title ?? project.CsProjectFile.Name;

        if (TryGetInstalledExtension(package, out var installed) && !string.IsNullOrWhiteSpace(installed.Title))
            return installed.Title;

        return package.Name;
    }

    internal static bool TryFindPackage(string id, [NotNullWhen(true)] out SymbolPackage? package)
    {
        foreach (var candidate in SymbolPackage.AllPackages)
        {
            if (string.Equals(GetId(candidate), id, StringComparison.OrdinalIgnoreCase))
            {
                package = candidate;
                return true;
            }
        }

        // Ids written by hand may name the root namespace of a package that has an extension id
        foreach (var candidate in SymbolPackage.AllPackages)
        {
            if (string.Equals(candidate.Name, id, StringComparison.OrdinalIgnoreCase))
            {
                package = candidate;
                return true;
            }
        }

        package = null;
        return false;
    }

    internal static Resolution Resolve(PackageDependency dependency)
    {
        if (!TryFindPackage(dependency.Id, out var package))
            return new Resolution(dependency, Status.Missing, null, null);

        var version = GetVersion(package);
        var status = version < dependency.MinVersion ? Status.Outdated : Status.Loaded;
        return new Resolution(dependency, status, package, version);
    }

    internal static bool IsDeclared(IReadOnlyList<PackageDependency> dependencies, SymbolPackage package)
    {
        var id = GetId(package);
        foreach (var dependency in dependencies)
        {
            if (string.Equals(dependency.Id, id, StringComparison.OrdinalIgnoreCase)
                || string.Equals(dependency.Id, package.Name, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Counts the distinct symbols of other packages that the project's symbols use as children, per package
    /// (restricted to <paramref name="keptSymbolIds"/> when set). Walks every symbol: call it on demand, not per frame.
    /// </summary>
    internal static void CollectUsedPackages(EditableSymbolProject project, HashSet<Guid>? keptSymbolIds,
                                             Dictionary<SymbolPackage, int> usedSymbolCounts)
    {
        var countedSymbolIds = new HashSet<Guid>();
        foreach (var symbol in project.Symbols.Values)
        {
            if (keptSymbolIds != null && !keptSymbolIds.Contains(symbol.Id))
                continue;

            foreach (var child in symbol.Children.Values)
            {
                var childPackage = child.Symbol.SymbolPackage;
                if (childPackage == project || !countedSymbolIds.Add(child.Symbol.Id))
                    continue;

                usedSymbolCounts[childPackage] = usedSymbolCounts.TryGetValue(childPackage, out var count) ? count + 1 : 1;
            }
        }
    }

    /** Packages the project's operators use but the project doesn't declare, with their usage counts. */
    internal static List<(SymbolPackage Package, int Count)> FindUndeclared(EditableSymbolProject project,
                                                                            IReadOnlyList<PackageDependency> dependencies)
    {
        var usageCounts = new Dictionary<SymbolPackage, int>();
        CollectUsedPackages(project, null, usageCounts);

        var undeclared = new List<(SymbolPackage, int)>();
        foreach (var (package, count) in usageCounts)
        {
            if (!IsImplicit(package) && !IsDeclared(dependencies, package))
                undeclared.Add((package, count));
        }

        undeclared.Sort((a, b) => b.Item2.CompareTo(a.Item2));
        return undeclared;
    }

    /** Logs a warning for each declared dependency that is missing or older than required. */
    internal static void LogProblems(EditableSymbolProject project)
    {
        foreach (var dependency in project.CsProjectFile.GetDependencies())
        {
            var resolution = Resolve(dependency);
            switch (resolution.Status)
            {
                case Status.Missing:
                    Log.Warning($"{project.DisplayName}: depends on {dependency.Id} {dependency.MinVersion.ToBasicVersionString()}, "
                                + "which is not loaded. Its operators will be missing.");
                    break;
                case Status.Outdated:
                    Log.Warning($"{project.DisplayName}: depends on {dependency.Id} {dependency.MinVersion.ToBasicVersionString()}, "
                                + $"but version {resolution.LoadedVersion?.ToBasicVersionString()} is loaded.");
                    break;
            }
        }
    }

    #region Status cache for drawing
    /// <summary>
    /// The missing or outdated dependencies of a project, cached for per-frame drawing such as the Hub row. The
    /// cache is dropped when packages are added or removed and when <see cref="Invalidate"/> is called after an edit.
    /// </summary>
    internal static IReadOnlyList<Resolution> GetProblems(EditableSymbolProject project) => GetCachedProblems(project).Problems;

    /** A one-line summary of <see cref="GetProblems"/>, empty when there are none. */
    internal static string GetProblemsLabel(EditableSymbolProject project) => GetCachedProblems(project).Label;

    internal static void Invalidate() => _problemsByProject.Clear();

    private static CachedProblems GetCachedProblems(EditableSymbolProject project)
    {
        var packageCount = SymbolPackage.AllPackages.Count();
        if (packageCount != _cachedPackageCount)
        {
            _problemsByProject.Clear();
            _cachedPackageCount = packageCount;
        }

        if (_problemsByProject.TryGetValue(project, out var cached))
            return cached;

        var problems = new List<Resolution>();
        foreach (var dependency in project.CsProjectFile.GetDependencies())
        {
            var resolution = Resolve(dependency);
            if (resolution.Status != Status.Loaded)
                problems.Add(resolution);
        }

        var label = problems.Count switch
                        {
                            0 => string.Empty,
                            1 => problems[0].Status == Status.Missing
                                     ? $"Missing dependency: {problems[0].Dependency.Id}"
                                     : $"Outdated dependency: {problems[0].Dependency.Id}",
                            _ => $"{problems.Count} dependencies missing or outdated",
                        };

        cached = new CachedProblems(problems, label);
        _problemsByProject[project] = cached;
        return cached;
    }

    private sealed record CachedProblems(List<Resolution> Problems, string Label);

    private static readonly Dictionary<EditableSymbolProject, CachedProblems> _problemsByProject = new();
    private static int _cachedPackageCount = -1;
    #endregion

    private static bool TryGetInstalledExtension(SymbolPackage package, [NotNullWhen(true)] out InstalledExtensions.InstalledExtension? extension)
    {
        extension = null;
        if (!InstalledExtensions.ContainsPackageFolder(package.Folder))
            return false;

        // Installed extensions only change at startup, before packages load
        _installed ??= InstalledExtensions.ReadInstalled();
        var folder = Path.GetFullPath(package.Folder).TrimEnd(Path.DirectorySeparatorChar);
        foreach (var (name, installed) in _installed)
        {
            var extensionFolder = Path.GetFullPath(InstalledExtensions.ExtensionDirectory(name)).TrimEnd(Path.DirectorySeparatorChar);
            if (folder == extensionFolder || folder.StartsWith(extensionFolder + Path.DirectorySeparatorChar))
            {
                extension = installed;
                return true;
            }
        }

        return false;
    }

    private static Dictionary<string, InstalledExtensions.InstalledExtension>? _installed;
}
