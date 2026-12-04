#nullable enable
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using T3.Core.Compilation;
using T3.Core.Settings;

namespace T3.Editor.ExtensionPackages;

/// <summary>
/// Optional operator packages installed into the settings folder (one per TiXL version). A precompiled extension
/// loads only into the major.minor version it was built for; a source extension is compiled by the editor
/// (<see cref="SourceExtensions"/>). Installing and removing only stage changes; they are applied at the next start,
/// before any package is loaded, so nothing in use is ever replaced.
/// </summary>
internal static class InstalledExtensions
{
    internal sealed record InstalledExtension(string Id, string Title, string Version, string Sha256);

    /** An extension ready to load: its package folder, the folder with its assembly, and how to read it. */
    internal readonly record struct LoadableExtension(string Folder, string AssemblyDirectory, bool IsSource);

    internal sealed record PendingChanges(Dictionary<string, InstalledExtension> Install, List<string> Remove)
    {
        public static PendingChanges Empty => new([], []);

        [JsonIgnore]
        public bool IsEmpty => Install.Count == 0 && Remove.Count == 0;
    }

    public static readonly string Directory = Path.Combine(FileLocations.SettingsDirectory, "Extensions");

    /** True for a package loaded from the installed-extensions folder, as opposed to one shipped with TiXL. */
    public static bool ContainsPackageFolder(string packageFolder)
    {
        var root = Path.GetFullPath(Directory) + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        return Path.GetFullPath(packageFolder).StartsWith(root, comparison);
    }

    /** The platform name used in TixlPlatforms and in the extension index, e.g. "win-x64". */
    public static readonly string CurrentPlatform =
        (OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux")
        + "-" + RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant();

    /** Installed extensions by name (the package folder name, e.g. "AbletonLink"). */
    public static Dictionary<string, InstalledExtension> ReadInstalled() => Read<Dictionary<string, InstalledExtension>>(InstalledPath) ?? [];

    public static PendingChanges ReadPending()
    {
        var pending = Read<PendingChanges>(PendingPath);
        if (pending == null)
            return PendingChanges.Empty;

        // A hand-edited or truncated file can leave either list out
        return new PendingChanges(pending.Install ?? [], pending.Remove ?? []);
    }

    /** Folder that receives a downloaded extension before the restart moves it into place. */
    public static string StagingDirectory(string name) => Path.Combine(Directory, PendingFolderName, ValidatedName(name));

    /** Folder of an installed extension. */
    public static string ExtensionDirectory(string name) => Path.Combine(Directory, ValidatedName(name));

    /// <summary>
    /// Extension names come from package ids in archives the user picks, and folders derived from them are deleted
    /// recursively, so a name must stay a single folder name inside the extensions folder.
    /// </summary>
    private static string ValidatedName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)
            || name.StartsWith('.')
            || Path.GetFileName(name) != name
            || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new InvalidDataException($"'{name}' is not a valid extension name.");

        return name;
    }

    public static void WritePending(PendingChanges pending)
    {
        System.IO.Directory.CreateDirectory(Directory);
        if (pending.IsEmpty)
        {
            File.Delete(PendingPath);
            return;
        }

        File.WriteAllText(PendingPath, JsonSerializer.Serialize(pending, _jsonOptions));
    }

    /// <summary>
    /// Moves staged installs into place and deletes removed extensions. Call once at startup, before packages load.
    /// A failure leaves that extension as it was and is logged; the other changes still apply.
    /// </summary>
    public static void ApplyPendingChanges()
    {
        var pending = ReadPending();
        if (pending.IsEmpty)
            return;

        var installed = ReadInstalled();
        foreach (var name in pending.Remove)
        {
            try
            {
                var directory = ExtensionDirectory(name);
                if (System.IO.Directory.Exists(directory))
                    System.IO.Directory.Delete(directory, recursive: true);
                installed.Remove(name);
                Log.Info($"Removed extension {name}");
            }
            catch (Exception e)
            {
                Log.Warning($"Could not remove extension {name}: {e.Message}");
            }
        }

        foreach (var (name, extension) in pending.Install)
        {
            try
            {
                var staging = StagingDirectory(name);
                if (!System.IO.Directory.Exists(staging))
                {
                    Log.Warning($"Extension {name} was staged for installation, but its files are gone.");
                    continue;
                }

                var directory = ExtensionDirectory(name);
                if (System.IO.Directory.Exists(directory))
                    System.IO.Directory.Delete(directory, recursive: true);
                System.IO.Directory.Move(staging, directory);
                installed[name] = extension;
                Log.Info($"Installed extension {extension.Title} {extension.Version}");
            }
            catch (Exception e)
            {
                Log.Warning($"Could not install extension {name}: {e.Message}");
            }
        }

        // Runs before anything loads, so a locked file must not keep the editor from starting
        try
        {
            File.WriteAllText(InstalledPath, JsonSerializer.Serialize(installed, _jsonOptions));
            WritePending(PendingChanges.Empty);
        }
        catch (Exception e)
        {
            Log.Error($"Could not record the installed extensions in {Directory}: {e.Message}");
        }

        try
        {
            var pendingFolder = Path.Combine(Directory, PendingFolderName);
            if (System.IO.Directory.Exists(pendingFolder))
                System.IO.Directory.Delete(pendingFolder, recursive: true);
        }
        catch (Exception e)
        {
            Log.Warning($"Could not remove the staged extension files: {e.Message}");
        }
    }

    /// <summary>
    /// The installed extensions that this editor can load, compiling source extensions that have no current build.
    /// Skips precompiled extensions built for another TiXL version, source extensions that don't compile, and those
    /// whose package id is already loaded (in a source build the package compiles from the repository instead).
    /// </summary>
    public static IEnumerable<LoadableExtension> LoadableExtensions(Func<Guid, bool> isPackageLoaded, Version editorVersion)
    {
        if (!System.IO.Directory.Exists(Directory))
            yield break;

        foreach (var directory in System.IO.Directory.EnumerateDirectories(Directory))
        {
            var name = Path.GetFileName(directory);
            if (name.StartsWith('.'))
                continue;

            bool isSource;
            string? assemblyDirectory;
            try
            {
                isSource = SourceExtensions.IsSourceExtension(directory);
                if (!isSource)
                {
                    assemblyDirectory = directory;
                }
                else if (!SourceExtensions.TryGetBuildDirectory(directory, out assemblyDirectory))
                {
                    continue;
                }
            }
            catch (Exception e)
            {
                // A broken extension must never keep the editor from loading the bundled packages and projects
                Log.Error($"Skipping extension {name}: {e.Message}");
                continue;
            }

            if (!AssemblyInformation.TryLoadReleaseInfo(assemblyDirectory, out var releaseInfo))
                continue;

            if (!isSource && (releaseInfo.EditorVersion.Major != editorVersion.Major || releaseInfo.EditorVersion.Minor != editorVersion.Minor))
            {
                Log.Warning($"Skipping extension {name}: built for TiXL {releaseInfo.EditorVersion}, this is {editorVersion}. "
                            + "Install it again from Settings → Extensions.");
                continue;
            }

            if (isPackageLoaded(releaseInfo.PackageId))
            {
                Log.Debug($"Skipping installed extension {name}: the same package is already loaded.");
                continue;
            }

            yield return new LoadableExtension(directory, assemblyDirectory, isSource);
        }
    }

    private static T? Read<T>(string path) where T : class
    {
        if (!File.Exists(path))
            return null;

        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), _jsonOptions);
        }
        catch (Exception e)
        {
            Log.Warning($"Could not read {path}: {e.Message}");
            return null;
        }
    }

    private const string PendingFolderName = ".pending";
    private static string InstalledPath => Path.Combine(Directory, "installed.json");
    private static string PendingPath => Path.Combine(Directory, "pending.json");
    private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };
}
