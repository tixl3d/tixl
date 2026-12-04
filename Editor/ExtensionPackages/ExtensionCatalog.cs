#nullable enable
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Xml.Linq;
using T3.Core.Compilation;

namespace T3.Editor.ExtensionPackages;

/// <summary>
/// The extensions available for this TiXL version: the extensions.json index attached to its GitHub release, which
/// CI writes with Installer/pack-extensions.py, plus the community extensions of the <see cref="ExtensionRegistry"/>.
/// Downloads and staging run on background tasks; the UI reads the immutable <see cref="State"/> and
/// <see cref="Operation"/> snapshots.
/// </summary>
internal static class ExtensionCatalog
{
    internal enum LoadStatus
    {
        NotLoaded,
        Loading,
        Loaded,
        Failed,
    }

    internal sealed record Extension(
        string Id,
        string Name,
        string Title,
        string Description,
        string Licence,
        string[] Platforms,
        long Size,
        string Sha256,
        string Version,
        Uri PackageUri,
        string? Author = null,
        bool IsCommunity = false)
    {
        /** No platforms listed means all of them, as for source extensions. */
        public bool IsAvailableHere => Platforms.Length == 0 || Platforms.Contains(InstalledExtensions.CurrentPlatform);
    }

    /** Error is set when nothing could be loaded; Note when some of it could, e.g. an offline registry shown from cache. */
    internal sealed record CatalogState(LoadStatus Status, IReadOnlyList<Extension> Extensions, string? Error, string? Note = null);

    internal sealed record OperationState(bool IsRunning, string? Message, bool Failed);

    public static CatalogState State { get; private set; } = new(LoadStatus.NotLoaded, [], null);
    public static OperationState Operation { get; private set; } = new(false, null, false);

    /** Set to a URL or a local folder/file to read extensions from somewhere else than the release (testing, offline). */
    public const string IndexOverrideVariable = "TIXL_EXTENSIONS_INDEX";

    public static string IndexLocation =>
        Environment.GetEnvironmentVariable(IndexOverrideVariable) is { Length: > 0 } location
            ? location
            : $"https://github.com/tixl3d/tixl/releases/download/v{Program.Version}/extensions.json";

    public static void LoadIfNeeded()
    {
        if (State.Status == LoadStatus.NotLoaded)
            Reload();
    }

    /// <summary>
    /// Loads the lists again. With <paramref name="bypassCaches"/> (a refresh the user asked for) the registry is
    /// fetched past the CDN cache of its host, so a version pushed a minute ago shows up.
    /// </summary>
    public static void Reload(bool bypassCaches = false)
    {
        if (State.Status == LoadStatus.Loading)
            return;

        State = new CatalogState(LoadStatus.Loading, State.Extensions, null);
        Task.Run(() => LoadIndexAsync(bypassCaches));
    }

    /// <summary>
    /// Stages installs for the wanted extensions that are missing or outdated and removals for installed ones no
    /// longer wanted. Returns true when the changes are staged and the editor should restart.
    /// </summary>
    /// <summary>
    /// Downloads and stages the listed version of one installed extension, leaving every other choice as it is.
    /// Returns true when the update is staged and the editor should restart.
    /// </summary>
    public static Task<bool> StageUpdateAsync(string name)
    {
        Extension? extension = null;
        foreach (var candidate in State.Extensions)
        {
            if (candidate.Name == name)
                extension = candidate;
        }

        if (extension == null)
            return Task.FromResult(false);

        return RunOperationAsync(async () =>
                                 {
                                     await DownloadAndStageAsync(extension);
                                     var pending = InstalledExtensions.ReadPending();
                                     pending.Install[name] = new InstalledExtensions.InstalledExtension(extension.Id, extension.Title, extension.Version,
                                                                                                        extension.Sha256);
                                     pending.Remove.Remove(name);
                                     InstalledExtensions.WritePending(pending);
                                 });
    }

    public static Task<bool> StageChangesAsync(IReadOnlyCollection<string> wantedNames)
    {
        var extensions = State.Extensions;
        return RunOperationAsync(async () =>
                                 {
                                     var installed = InstalledExtensions.ReadInstalled();
                                     var pending = InstalledExtensions.ReadPending();
                                     var stagedNow = new Dictionary<string, InstalledExtensions.InstalledExtension>();

                                     foreach (var extension in extensions)
                                     {
                                         if (!wantedNames.Contains(extension.Name) || !extension.IsAvailableHere)
                                             continue;

                                         var isCurrent = installed.TryGetValue(extension.Name, out var existing) && existing.Sha256 == extension.Sha256;
                                         var isStaged = pending.Install.TryGetValue(extension.Name, out var staged) && staged.Sha256 == extension.Sha256;
                                         if (isCurrent || isStaged)
                                             continue;

                                         await DownloadAndStageAsync(extension);
                                         stagedNow[extension.Name] = new InstalledExtensions.InstalledExtension(extension.Id, extension.Title, extension.Version,
                                                                                                                 extension.Sha256);
                                     }

                                     foreach (var (name, extension) in stagedNow)
                                         pending.Install[name] = extension;

                                     foreach (var name in installed.Keys)
                                     {
                                         if (!wantedNames.Contains(name) && !pending.Remove.Contains(name))
                                             pending.Remove.Add(name);
                                     }

                                     // Unticking an extension that is only staged cancels its installation
                                     foreach (var name in pending.Install.Keys.ToList())
                                     {
                                         if (wantedNames.Contains(name))
                                             continue;

                                         pending.Install.Remove(name);
                                         var staging = InstalledExtensions.StagingDirectory(name);
                                         if (Directory.Exists(staging))
                                             Directory.Delete(staging, recursive: true);
                                     }

                                     pending.Remove.RemoveAll(wantedNames.Contains);
                                     InstalledExtensions.WritePending(pending);
                                 });
    }

    /** Stages an extension from a .nupkg file, e.g. downloaded by hand or built locally with pack-extensions.py. */
    public static Task<bool> StageFromFileAsync(string path)
    {
        return RunOperationAsync(() =>
                                 {
                                     Operation = new OperationState(true, $"Unpacking {Path.GetFileName(path)}...", false);
                                     var (id, title, version, platforms) = ReadPackageIdentity(path);
                                     if (platforms.Length > 0 && !platforms.Contains(InstalledExtensions.CurrentPlatform))
                                         throw new InvalidDataException($"{title} is built for {string.Join(", ", platforms)}, not for {InstalledExtensions.CurrentPlatform}.");

                                     var name = id.StartsWith(OfficialIdPrefix, StringComparison.Ordinal) ? id[OfficialIdPrefix.Length..] : id;
                                     StageArchive(path, name);

                                     using var stream = File.OpenRead(path);
                                     var sha256 = Convert.ToHexStringLower(SHA256.HashData(stream));
                                     var pending = InstalledExtensions.ReadPending();
                                     pending.Install[name] = new InstalledExtensions.InstalledExtension(id, title, version, sha256);
                                     pending.Remove.Remove(name);
                                     InstalledExtensions.WritePending(pending);
                                     return Task.CompletedTask;
                                 });
    }

    private static async Task<bool> RunOperationAsync(Func<Task> operation)
    {
        if (Operation.IsRunning)
            return false;

        Operation = new OperationState(true, null, false);
        try
        {
            await Task.Run(operation);
            Operation = new OperationState(false, null, false);
            return true;
        }
        catch (Exception e)
        {
            Log.Warning($"Extensions: {e.Message}");
            Operation = new OperationState(false, e.Message, true);
            return false;
        }
    }

    private static async Task LoadIndexAsync(bool bypassCaches)
    {
        try
        {
            await LoadIndexUnguardedAsync(bypassCaches);
        }
        catch (Exception e)
        {
            // Without this the state would stay Loading, which also disables the refresh button until a restart
            Log.Warning($"Could not load the list of extensions: {e.Message}");
            State = new CatalogState(LoadStatus.Failed, [], $"The list of extensions could not be loaded: {e.Message}");
        }
    }

    private static async Task LoadIndexUnguardedAsync(bool bypassCaches)
    {
        var officialTask = LoadReleaseIndexAsync();
        var registryTask = ExtensionRegistry.LoadAsync(bypassCaches);
        var (official, officialError) = await officialTask;
        var registry = await registryTask;

        var extensions = new List<Extension>(official);
        foreach (var extension in registry.Extensions)
        {
            // An extension released with TiXL wins over a registry entry of the same name
            if (!extensions.Exists(e => e.Name == extension.Name))
                extensions.Add(extension);
        }

        extensions.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
        if (extensions.Count == 0 && officialError != null && registry.Note != null)
        {
            State = new CatalogState(LoadStatus.Failed, [], $"{officialError}\n{registry.Note}");
            return;
        }

        string?[] notes = [officialError, registry.Note];
        var note = string.Join('\n', notes.Where(n => n != null));
        State = new CatalogState(LoadStatus.Loaded, extensions, null, note.Length > 0 ? note : null);
    }

    /** The extensions released with this TiXL version, or an error message. */
    private static async Task<(List<Extension> Extensions, string? Error)> LoadReleaseIndexAsync()
    {
        try
        {
            var indexUri = ToUri(IndexLocation);
            var json = indexUri.IsFile
                           ? await File.ReadAllTextAsync(indexUri.LocalPath)
                           : await _http.GetStringAsync(indexUri);
            var index = JsonSerializer.Deserialize<IndexFile>(json, _jsonOptions)
                        ?? throw new InvalidDataException("The extension index is empty.");

            var entries = index.Extensions ?? [];
            var extensions = new List<Extension>(entries.Count);
            foreach (var entry in entries)
            {
                // The rows are drawn every frame, so an incomplete entry is skipped here rather than failing there
                if (entry is not { Id: not null, Name: not null, File: not null, Sha256: not null })
                {
                    Log.Warning("Skipping an incomplete entry in the extension index.");
                    continue;
                }

                extensions.Add(new Extension(entry.Id, entry.Name, entry.Title ?? entry.Name, entry.Description ?? "", entry.Licence ?? "",
                                             entry.Platforms ?? [], entry.Size, entry.Sha256.ToLowerInvariant(), index.TixlVersion,
                                             new Uri(indexUri, entry.File)));
            }

            return (extensions, null);
        }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return ([], $"No extensions are released with TiXL {Program.Version}.");
        }
        catch (Exception e)
        {
            return ([], $"Could not load the extensions released with TiXL: {e.Message}");
        }
    }

    private static async Task DownloadAndStageAsync(Extension extension)
    {
        Operation = new OperationState(true, $"Downloading {extension.Title}...", false);
        var archive = await DownloadVerifiedAsync(extension);
        try
        {
            Operation = new OperationState(true, $"Unpacking {extension.Title}...", false);
            StageArchive(archive, extension.Name);
        }
        finally
        {
            File.Delete(archive);
        }
    }

    /** Downloads a package to a temporary file and checks it against the index. Returns the file path. */
    private static async Task<string> DownloadVerifiedAsync(Extension extension)
    {
        var path = Path.Combine(Path.GetTempPath(), $"tixl-{extension.Name}-{Guid.NewGuid():N}.nupkg");
        try
        {
            if (extension.PackageUri.IsFile)
            {
                File.Copy(extension.PackageUri.LocalPath, path);
            }
            else
            {
                using var response = await _http.GetAsync(extension.PackageUri, HttpCompletionOption.ResponseHeadersRead);
                response.EnsureSuccessStatusCode();
                await using var target = File.Create(path);
                await response.Content.CopyToAsync(target);
            }

            await using var stream = File.OpenRead(path);
            var sha256 = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream));
            if (stream.Length != extension.Size || sha256 != extension.Sha256)
                throw new InvalidDataException($"The download of {extension.Title} is damaged (size or checksum differs). Please try again.");

            return path;
        }
        catch
        {
            File.Delete(path);
            throw;
        }
    }

    /// <summary>
    /// Unpacks a .nupkg into the staging folder of the extension and checks that it is a TiXL package: a build for
    /// this version (packed by pack-extensions.py), or a project exported with Share Project, which the editor
    /// compiles itself.
    /// </summary>
    private static void StageArchive(string archivePath, string name)
    {
        var staging = InstalledExtensions.StagingDirectory(name);
        if (Directory.Exists(staging))
            Directory.Delete(staging, recursive: true);
        Directory.CreateDirectory(staging);

        var stagingRoot = Path.GetFullPath(staging) + Path.DirectorySeparatorChar;
        bool isProjectPackage;
        using (var archive = ZipFile.OpenRead(archivePath))
        {
            isProjectPackage = ReadPackageType(archive, archivePath) == ProjectPackageType;
            var packageFolder = isProjectPackage ? string.Empty : PackageFolderInArchive;
            foreach (var entry in archive.Entries)
            {
                if (!entry.FullName.StartsWith(packageFolder, StringComparison.Ordinal) || entry.FullName.EndsWith('/'))
                    continue;

                if (isProjectPackage && IsNuGetMetadata(entry.FullName))
                    continue;

                var target = Path.GetFullPath(Path.Combine(staging, entry.FullName[packageFolder.Length..]));
                if (!target.StartsWith(stagingRoot, StringComparison.Ordinal))
                    throw new InvalidDataException($"{Path.GetFileName(archivePath)} contains a file outside its package folder.");

                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                entry.ExtractToFile(target, overwrite: true);
            }
        }

        // A source extension is compiled for whatever editor installs it; the version checks belong to the listing
        if (isProjectPackage)
        {
            if (SourceExtensions.IsSourceExtension(staging))
                return;

            Directory.Delete(staging, recursive: true);
            throw new InvalidDataException($"{Path.GetFileName(archivePath)} contains no project file.");
        }

        if (!AssemblyInformation.TryLoadReleaseInfo(staging, out var releaseInfo))
        {
            Directory.Delete(staging, recursive: true);
            throw new InvalidDataException($"{Path.GetFileName(archivePath)} is not a TiXL extension.");
        }

        var editorVersion = Program.Version;
        if (releaseInfo.EditorVersion.Major != editorVersion.Major || releaseInfo.EditorVersion.Minor != editorVersion.Minor)
        {
            Directory.Delete(staging, recursive: true);
            throw new InvalidDataException($"{Path.GetFileName(archivePath)} was built for TiXL {releaseInfo.EditorVersion}, this is {editorVersion}.");
        }
    }

    /** Platforms come from the nuspec tags that pack-extensions.py writes ("tixl win-x64 linux-x64"); none means all. */
    private static (string Id, string Title, string Version, string[] Platforms) ReadPackageIdentity(string archivePath)
    {
        using var archive = ZipFile.OpenRead(archivePath);
        ReadPackageType(archive, archivePath);
        var metadata = ReadMetadata(archive, archivePath);

        string? Value(string name) => metadata.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value;
        var id = Value("id") ?? throw new InvalidDataException("The package has no id.");
        var platforms = (Value("tags") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                             .Where(tag => tag.Contains('-'))
                                             .ToArray();
        return (id, Value("title") ?? id, Value("version") ?? "", platforms);
    }

    /** The TiXL package type the nuspec declares; throws for any other package. */
    private static string ReadPackageType(ZipArchive archive, string archivePath)
    {
        foreach (var element in ReadMetadata(archive, archivePath).Descendants())
        {
            if (element.Name.LocalName != "packageType")
                continue;

            var packageType = (string?)element.Attribute("name");
            if (packageType is OperatorPackageType or ProjectPackageType)
                return packageType;
        }

        throw new InvalidDataException($"{Path.GetFileName(archivePath)} is not a TiXL extension.");
    }

    private static XElement ReadMetadata(ZipArchive archive, string archivePath)
    {
        var nuspecEntry = archive.Entries.FirstOrDefault(e => !e.FullName.Contains('/') && e.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase))
                          ?? throw new InvalidDataException($"{Path.GetFileName(archivePath)} is not a NuGet package.");

        using var stream = nuspecEntry.Open();
        return XDocument.Load(stream).Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "metadata")
               ?? throw new InvalidDataException($"{Path.GetFileName(archivePath)} has no package metadata.");
    }

    /** Files NuGet adds next to the content of a package, which a project package keeps at its root. */
    private static bool IsNuGetMetadata(string entryName)
    {
        if (!entryName.Contains('/'))
            return entryName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase) || entryName == "[Content_Types].xml";

        return entryName.StartsWith("_rels/", StringComparison.Ordinal) || entryName.StartsWith("package/", StringComparison.Ordinal);
    }

    private static Uri ToUri(string location)
    {
        if (Uri.TryCreate(location, UriKind.Absolute, out var uri) && !uri.IsFile)
            return uri;

        var path = Path.GetFullPath(location);
        if (Directory.Exists(path))
            path = Path.Combine(path, "extensions.json");
        return new Uri(path);
    }

    private sealed record IndexEntry(
        string Id,
        string Name,
        string Title,
        string Description,
        string Licence,
        string[] Platforms,
        string File,
        long Size,
        string Sha256);

    private sealed record IndexFile(int FormatVersion, string TixlVersion, List<IndexEntry> Extensions);

    /** Written by Installer/pack-extensions.py; the package folder sits under this prefix next to the NuGet metadata. */
    private const string PackageFolderInArchive = "tixl/";

    /** A build packed by Installer/pack-extensions.py. */
    private const string OperatorPackageType = "TixlOperatorPackage";

    /** A project exported with Share Project (ProjectPackageExporter), its files at the archive root. */
    private const string ProjectPackageType = "TixlProject";
    private const string OfficialIdPrefix = "TiXL.";

    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(10) };

    private static readonly JsonSerializerOptions _jsonOptions = new()
                                                                     {
                                                                         PropertyNameCaseInsensitive = true,
                                                                         NumberHandling = JsonNumberHandling.AllowReadingFromString,
                                                                     };
}
