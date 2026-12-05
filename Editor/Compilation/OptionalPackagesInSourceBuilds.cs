#nullable enable
using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using T3.Core.Model;
using T3.Editor.ExtensionPackages;

namespace T3.Editor.Compilation;

/// <summary>
/// A source build loads every package in Operators/ as a project, compiling it when its sources changed. Optional
/// packages (TixlDistribution=Optional, installed as extensions in releases) are skipped unless ticked in
/// Settings → Extensions or named in TIXL_DEBUG_EXTENSIONS, so they cost no startup time for work that doesn't touch them.
/// </summary>
internal static partial class OptionalPackagesInSourceBuilds
{
    /** Semicolon- or comma-separated package folder names, or "all". Overrides the selection saved in Settings → Extensions. */
    public const string EnvironmentVariableName = "TIXL_DEBUG_EXTENSIONS";

    /** True when the environment variable picks the packages, so the selection in Settings → Extensions has no effect. */
    public static bool IsSelectedByEnvironment => _environmentSelection.Count > 0;

    /** The optional packages found in Operators/ at startup, by folder name, and whether they were loaded. Empty in release builds. */
    public static IReadOnlyDictionary<string, bool> SourcePackages => _isLoadedByName;

    /** True if the package will be loaded from source when the editor starts the next time. */
    public static bool LoadsAfterRestart(string name)
    {
        var selection = IsSelectedByEnvironment ? _environmentSelection : _savedSelection;
        return selection.Contains("all") || selection.Contains(name);
    }

    /** True if the next start loads a different set of optional packages than this one. */
    public static bool HasChangesAfterRestart
    {
        get
        {
            foreach (var (name, isLoaded) in _isLoadedByName)
            {
                if (LoadsAfterRestart(name) != isLoaded)
                    return true;
            }

            return false;
        }
    }

    /** Saves which optional packages the next start of a source build loads. */
    public static void SaveSelection(IEnumerable<string> names)
    {
        _savedSelection.Clear();
        _savedSelection.UnionWith(names);
        try
        {
            Directory.CreateDirectory(InstalledExtensions.Directory);
            File.WriteAllText(SelectionPath, JsonSerializer.Serialize(_savedSelection.Order(StringComparer.OrdinalIgnoreCase).ToArray()));
        }
        catch (Exception e)
        {
            Log.Error($"Could not save the extensions to load from source in {SelectionPath}: {e.Message}");
        }
    }

    /// <summary>
    /// False for an optional package that wasn't asked for; its operator ids are then collected, so projects and
    /// examples that use them don't report them as missing.
    /// </summary>
    public static bool ShouldLoad(string packageDirectory)
    {
        if (!IsOptional(packageDirectory))
            return true;

        var name = Path.GetFileName(packageDirectory);
        var isRequested = _requested.Contains("all") || _requested.Contains(name);
        _isLoadedByName[name] = isRequested;
        if (isRequested)
            return true;

        _skippedNames.Add(name);
        var symbolsDirectory = Path.Combine(packageDirectory, "Symbols");
        if (Directory.Exists(symbolsDirectory))
        {
            foreach (var symbolFile in Directory.EnumerateFiles(symbolsDirectory, "*.t3", SearchOption.AllDirectories))
            {
                var match = SymbolId().Match(File.ReadAllText(symbolFile));
                if (match.Success && Guid.TryParse(match.Groups[1].Value, out var id))
                    _skippedSymbolIds.Add(id);
            }
        }

        return false;
    }

    /** True if the csproj in this package folder declares TixlDistribution=Optional. Cached per folder. */
    public static bool IsOptional(string packageDirectory)
    {
        if (_isOptionalByDirectory.TryGetValue(packageDirectory, out var isOptional))
            return isOptional;

        var csproj = Directory.Exists(packageDirectory)
                         ? Directory.EnumerateFiles(packageDirectory, "*.csproj", SearchOption.TopDirectoryOnly).FirstOrDefault()
                         : null;
        isOptional = csproj != null && OptionalDistribution().IsMatch(File.ReadAllText(csproj));
        _isOptionalByDirectory[packageDirectory] = isOptional;
        return isOptional;
    }

    /** Call after the project folders were scanned and before packages load. */
    public static void PublishSkipped()
    {
        if (_skippedNames.Count == 0)
            return;

        SymbolPackage.ExpectedMissingSymbolIds = _skippedSymbolIds;
        Log.Info($"Not loading optional packages {string.Join(", ", _skippedNames)} in this source build. "
                 + $"Tick them in Settings → Extensions or set {EnvironmentVariableName}={string.Join(";", _skippedNames)} (or all) to load them.");
    }

    [GeneratedRegex(@"<TixlDistribution>\s*Optional\s*</TixlDistribution>")]
    private static partial Regex OptionalDistribution();

    /** A symbol file starts with its own id, before any child's. */
    [GeneratedRegex(@"""Id""\s*:\s*""([0-9a-fA-F-]{36})""")]
    private static partial Regex SymbolId();

    private static HashSet<string> ReadSavedSelection()
    {
        try
        {
            if (File.Exists(SelectionPath))
                return new HashSet<string>(JsonSerializer.Deserialize<string[]>(File.ReadAllText(SelectionPath)) ?? [], StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception e)
        {
            Log.Warning($"Could not read {SelectionPath}: {e.Message}");
        }

        return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    private static string SelectionPath => Path.Combine(InstalledExtensions.Directory, "source-build.json");

    private static readonly HashSet<string> _environmentSelection =
        new((Environment.GetEnvironmentVariable(EnvironmentVariableName) ?? "")
           .Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> _savedSelection = ReadSavedSelection();

    /** What this run loads; later edits of the saved selection only apply after a restart. */
    private static readonly HashSet<string> _requested = new(_environmentSelection.Count > 0 ? _environmentSelection : _savedSelection,
                                                             StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, bool> _isLoadedByName = new(StringComparer.OrdinalIgnoreCase);

    private static readonly List<string> _skippedNames = [];
    private static readonly HashSet<Guid> _skippedSymbolIds = [];
    private static readonly ConcurrentDictionary<string, bool> _isOptionalByDirectory = new(StringComparer.Ordinal);
}
