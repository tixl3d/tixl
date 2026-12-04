#nullable enable
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace T3.Editor.ExtensionPackages;

/// <summary>
/// The reviewed list of extensions published outside TiXL releases (registry.json of tixl3d/extensions). An entry
/// either lists its versions itself, so every new version is a reviewed pull request, or tracks an extension.json
/// its publisher replaces for each release. Fetched lists are cached in the settings folder, so the list stays
/// available offline.
/// </summary>
internal static partial class ExtensionRegistry
{
    internal sealed record LoadResult(IReadOnlyList<ExtensionCatalog.Extension> Extensions, string? Note);

    /** Set to URLs or local paths of registry files, separated by ';', to read the registry from elsewhere (testing, mirrors). */
    public const string LocationOverrideVariable = "TIXL_EXTENSIONS_REGISTRY";

    /** Where people can read the registry and propose an extension: the repository, or the overriding location. */
    public static readonly string ListingLocation = Environment.GetEnvironmentVariable(LocationOverrideVariable) is { Length: > 0 } location
                                                        ? location
                                                        : "https://github.com/tixl3d/extensions";

    /** <see cref="ListingLocation"/> without the scheme, short enough for a narrow settings window. */
    public static readonly string ListingDisplayName = ListingLocation.Replace("https://", "", StringComparison.Ordinal);

    /// <summary>
    /// Loads the registry from the first location that answers, or from the cache, and resolves every entry to the
    /// newest version this editor can use. Entries without such a version are left out. Never throws.
    /// </summary>
    public static async Task<LoadResult> LoadAsync(bool bypassCaches = false)
    {
        var isOverridden = Environment.GetEnvironmentVariable(LocationOverrideVariable) is { Length: > 0 };
        var locations = isOverridden
                            ? Environment.GetEnvironmentVariable(LocationOverrideVariable)!
                                         .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            : DefaultLocations;

        var uris = new List<Uri>(locations.Length);
        foreach (var location in locations)
            uris.Add(ToUri(location));

        var registry = await FetchWithCacheAsync(uris, RegistryCacheName, bypassCaches);
        if (registry.Json == null)
            return new LoadResult([], registry.Note);

        RegistryFile? registryFile;
        try
        {
            registryFile = JsonSerializer.Deserialize<RegistryFile>(registry.Json, _jsonOptions);
        }
        catch (JsonException e)
        {
            return new LoadResult([], $"The list of community extensions is damaged: {e.Message}");
        }

        var extensions = new List<ExtensionCatalog.Extension>();
        foreach (var entry in registryFile?.Extensions ?? [])
        {
            if (entry == null)
                continue;

            try
            {
                var extension = await ResolveAsync(entry, registry.Source!, allowFiles: isOverridden, bypassCaches);
                if (extension != null)
                    extensions.Add(extension);
            }
            catch (Exception e)
            {
                Log.Warning($"Extensions: skipping {entry.Id}: {e.Message}");
            }
        }

        return new LoadResult(extensions, registry.Note);
    }

    private static async Task<ExtensionCatalog.Extension?> ResolveAsync(RegistryEntry entry, Uri registryUri, bool allowFiles, bool bypassCaches)
    {
        if (string.IsNullOrWhiteSpace(entry.Id) || !entry.Id.Contains('.') || entry.Id.StartsWith(OfficialIdPrefix, StringComparison.OrdinalIgnoreCase))
        {
            Log.Warning($"Extensions: skipping registry entry '{entry.Id}': ids look like <owner>.<Name>, and {OfficialIdPrefix} is reserved in any letter case.");
            return null;
        }

        if (entry.Kind is { } kind && kind != SourceKind)
        {
            Log.Debug($"Extensions: skipping {entry.Id}: this TiXL can't install '{kind}' extensions.");
            return null;
        }

        List<VersionEntry> versions;
        Uri versionsBaseUri;
        if (entry.Track is { Length: > 0 } track)
        {
            var trackUri = new Uri(registryUri, track);
            if (!IsAllowed(trackUri, allowFiles))
                throw new InvalidDataException($"its track address {trackUri} doesn't use https.");

            var tracked = await FetchWithCacheAsync([trackUri], TrackCacheName(trackUri), bypassCaches);
            if (tracked.Json == null)
                throw new InvalidDataException(tracked.Note ?? "its version list could not be loaded.");

            var trackedFile = JsonSerializer.Deserialize<TrackedFile>(tracked.Json, _jsonOptions)
                              ?? throw new InvalidDataException("its version list is empty.");
            if (trackedFile.Id != entry.Id)
                throw new InvalidDataException($"its version list belongs to '{trackedFile.Id}'.");

            versions = trackedFile.Versions ?? [];
            versionsBaseUri = tracked.Source!;
        }
        else
        {
            versions = entry.Versions ?? [];
            versionsBaseUri = registryUri;
        }

        var chosen = ChooseVersion(versions, entry.MaxTixlVersion, Program.Version);
        if (chosen == null)
        {
            Log.Debug($"Extensions: {entry.Id} has no version for TiXL {Program.Version}.");
            return null;
        }

        var packageUri = new Uri(versionsBaseUri, chosen.Url);
        if (!IsAllowed(packageUri, allowFiles))
            throw new InvalidDataException($"its package address {packageUri} doesn't use https.");

        return new ExtensionCatalog.Extension(entry.Id, entry.Id, entry.Title ?? entry.Id, entry.Description ?? "", entry.Licence ?? "",
                                              entry.Platforms ?? [], chosen.Size, chosen.Sha256.ToLowerInvariant(), chosen.Version, packageUri,
                                              entry.Author, IsCommunity: entry.Tier != OfficialTier);
    }

    /** The newest version that isn't yanked and that this editor version is within the limits of. */
    private static VersionEntry? ChooseVersion(List<VersionEntry> versions, string? maxTixlVersion, Version editorVersion)
    {
        if (maxTixlVersion != null && (!Version.TryParse(maxTixlVersion, out var max) || !IsAtMost(editorVersion, max)))
            return null;

        VersionEntry? chosen = null;
        Version? chosenVersion = null;
        foreach (var candidate in versions)
        {
            if (candidate.Yanked != null || !Version.TryParse(candidate.Version, out var version))
                continue;

            if (candidate.MinTixlVersion != null && (!Version.TryParse(candidate.MinTixlVersion, out var min) || editorVersion < min))
                continue;

            if (chosenVersion != null && version <= chosenVersion)
                continue;

            chosen = candidate;
            chosenVersion = version;
        }

        return chosen;
    }

    /** Compares only the parts the limit names, so a maxTixlVersion of 4.4 includes every 4.4.x.y. */
    private static bool IsAtMost(Version editorVersion, Version max)
    {
        int[] editorParts = [editorVersion.Major, editorVersion.Minor, editorVersion.Build, editorVersion.Revision];
        int[] maxParts = [max.Major, max.Minor, max.Build, max.Revision];
        for (var index = 0; index < maxParts.Length && maxParts[index] >= 0; index++)
        {
            var editorPart = Math.Max(editorParts[index], 0);
            if (editorPart != maxParts[index])
                return editorPart < maxParts[index];
        }

        return true;
    }

    /// <summary>
    /// Tries the locations in order and caches the first answer. If none answers, returns the cached copy with a
    /// note saying how old it is.
    /// </summary>
    private static async Task<(string? Json, Uri? Source, string? Note)> FetchWithCacheAsync(IReadOnlyList<Uri> locations, string cacheName,
                                                                                            bool bypassCaches)
    {
        string? lastError = null;
        foreach (var location in locations)
        {
            try
            {
                var json = location.IsFile
                               ? await File.ReadAllTextAsync(location.LocalPath)
                               : await DownloadTextAsync(location, bypassCaches);
                WriteCache(cacheName, location, json);
                return (json, location, null);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException)
            {
                lastError = e.Message;
            }
        }

        var cachePath = Path.Combine(CacheDirectory, cacheName + ".json");
        var sourcePath = Path.Combine(CacheDirectory, cacheName + ".url");
        try
        {
            if (File.Exists(cachePath) && File.Exists(sourcePath))
            {
                var source = new Uri(await File.ReadAllTextAsync(sourcePath));
                return (await File.ReadAllTextAsync(cachePath), source,
                        $"Offline: showing the community extensions from {File.GetLastWriteTime(cachePath):g}.");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or UriFormatException)
        {
            lastError ??= e.Message;
        }

        return (null, null, $"Could not load the list of community extensions: {lastError}");
    }

    /// <summary>
    /// Downloads a list without accepting cached copies from proxies. raw.githubusercontent.com keeps files on its CDN
    /// for five minutes regardless of the request, so a refresh the user asked for reads such files through the GitHub
    /// API instead (at most a minute old, 60 requests per hour without sign-in) and falls back to the normal address.
    /// </summary>
    private static async Task<string> DownloadTextAsync(Uri location, bool bypassCaches)
    {
        if (bypassCaches && GitHubRawAddress().Match(location.AbsoluteUri) is { Success: true } raw)
        {
            var apiAddress = $"https://api.github.com/repos/{raw.Groups[1].Value}/{raw.Groups[2].Value}/contents/{raw.Groups[4].Value}?ref={raw.Groups[3].Value}";
            try
            {
                return await GetTextAsync(new Uri(apiAddress), "application/vnd.github.raw");
            }
            catch (HttpRequestException e)
            {
                Log.Debug($"Extensions: GitHub API unavailable ({e.Message}), using {location}");
            }
        }

        return await GetTextAsync(location, null);
    }

    private static async Task<string> GetTextAsync(Uri address, string? accept)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.Headers.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoCache = true };
        if (accept != null)
            request.Headers.Accept.ParseAdd(accept);

        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^https://raw\.githubusercontent\.com/([^/]+)/([^/]+)/([^/]+)/(.+)$")]
    private static partial System.Text.RegularExpressions.Regex GitHubRawAddress();

    private static void WriteCache(string cacheName, Uri source, string json)
    {
        try
        {
            Directory.CreateDirectory(CacheDirectory);
            File.WriteAllText(Path.Combine(CacheDirectory, cacheName + ".json"), json);
            File.WriteAllText(Path.Combine(CacheDirectory, cacheName + ".url"), source.AbsoluteUri);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Debug($"Extensions: could not cache {source}: {e.Message}");
        }
    }

    private static string TrackCacheName(Uri trackUri)
        => "track-" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(trackUri.AbsoluteUri)))[..16];

    /** Packages run code in the editor, so they come over https; local files only from a registry set for testing. */
    private static bool IsAllowed(Uri uri, bool allowFiles) => uri.Scheme == Uri.UriSchemeHttps || (allowFiles && uri.IsFile);

    private static Uri ToUri(string location)
    {
        if (Uri.TryCreate(location, UriKind.Absolute, out var uri) && !uri.IsFile)
            return uri;

        var path = Path.GetFullPath(location);
        if (Directory.Exists(path))
            path = Path.Combine(path, "registry.json");
        return new Uri(path);
    }

    private sealed record RegistryFile(int FormatVersion, List<RegistryEntry>? Extensions);

    private sealed record RegistryEntry(
        string Id,
        string? Title,
        string? Description,
        string? Author,
        string? Licence,
        string? Kind,
        string? Tier,
        string? Source,
        string[]? Platforms,
        string? Track,
        List<VersionEntry>? Versions,
        string? MaxTixlVersion);

    private sealed record TrackedFile(string Id, List<VersionEntry>? Versions);

    private sealed record VersionEntry(
        string Version,
        string? MinTixlVersion,
        string Url,
        long Size,
        string Sha256,
        string? Published,
        string? Notes,
        string? Yanked);

    /** Mirrors can be added here; they are tried in order. */
    private static readonly string[] DefaultLocations = ["https://raw.githubusercontent.com/tixl3d/extensions/main/registry.json"];

    private static string CacheDirectory => Path.Combine(InstalledExtensions.Directory, ".cache");

    private const string RegistryCacheName = "registry";
    private const string SourceKind = "source";
    private const string OfficialTier = "official";
    private const string OfficialIdPrefix = "TiXL.";

    /** The GitHub API rejects requests without a User-Agent; a generic one names no user. */
    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(20), DefaultRequestHeaders = { { "User-Agent", "TiXL" } } };

    private static readonly JsonSerializerOptions _jsonOptions = new()
                                                                     {
                                                                         PropertyNameCaseInsensitive = true,
                                                                         NumberHandling = JsonNumberHandling.AllowReadingFromString,
                                                                     };
}
