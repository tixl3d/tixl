#nullable enable
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using T3.Editor.Compilation;

namespace T3.Editor.UiModel.Exporting;

/// <summary>
/// Turns an exported project package into a release of a community extension: the registry entry (version, size,
/// SHA-256, download URL) in a local clone of the extension registry, and the commands that publish both. TiXL never
/// runs the publishing commands itself; they are shown for copying.
/// </summary>
internal static partial class ExtensionPublishing
{
    internal enum VersionPart
    {
        Patch,
        Minor,
        Major,
    }

    internal enum RegistryState
    {
        NoRegistryFolder,
        RegistryFileMissing,
        NotListed,
        ListedWithoutVersion,
        VersionAlreadyListed,
        Tracked,
    }

    /// <summary>Everything a release needs, gathered once after a successful export.</summary>
    internal sealed record Release(
        string ExtensionId,
        string Version,
        string Title,
        string Description,
        string Licence,
        string Author,
        string PackagePath,
        long Size,
        string Sha256,
        string? Repository,
        string Branch,
        string Tag,
        string? DownloadUrl,
        string MinTixlVersion);

    /// <summary>The version with one part raised and the parts below it reset, e.g. 1.2.3 + Minor = 1.3.0.</summary>
    public static string RaiseVersion(string version, VersionPart part)
    {
        var parsed = Version.TryParse(version, out var v) ? v : new Version(1, 0, 0);
        var build = Math.Max(parsed.Build, 0);
        return part switch
                   {
                       VersionPart.Major => $"{parsed.Major + 1}.0.0",
                       VersionPart.Minor => $"{parsed.Major}.{parsed.Minor + 1}.0",
                       _                 => $"{parsed.Major}.{parsed.Minor}.{build + 1}",
                   };
    }

    /// <summary>
    /// Collects the release data for an exported package. The repository and branch come from the git checkout the
    /// project folder is in; without a GitHub remote there is no download URL and the file has to be uploaded by hand.
    /// </summary>
    public static Release DescribeRelease(EditableSymbolProject project, string packagePath)
    {
        var projectFile = project.CsProjectFile;
        var extensionId = projectFile.ExtensionId;
        var version = projectFile.VersionString;
        string sha256;
        using (var stream = File.OpenRead(packagePath))
            sha256 = Convert.ToHexStringLower(SHA256.HashData(stream));

        var repository = TryGetGitHubRepository(project.Folder, out var slug, out var branch) ? slug : null;
        var tag = $"{projectFile.Name}-v{version}";
        var fileName = Path.GetFileName(packagePath);
        var downloadUrl = repository != null ? $"https://github.com/{repository}/releases/download/{tag}/{fileName}" : null;

        return new Release(extensionId, version,
                           projectFile.GetPackageProperty(PropertyType.Title) ?? projectFile.Name,
                           projectFile.GetPackageProperty(PropertyType.Description) ?? string.Empty,
                           projectFile.GetPackageProperty(PropertyType.PackageLicenseExpression) ?? string.Empty,
                           extensionId.Split('.')[0],
                           packagePath, new FileInfo(packagePath).Length, sha256,
                           repository, branch ?? "main", tag, downloadUrl,
                           Program.Version.ToString());
    }

    /** Where the registry stands for this extension and version, read from the local clone. */
    public static RegistryState CheckRegistry(string registryFolder, string extensionId, string version)
    {
        if (string.IsNullOrWhiteSpace(registryFolder))
            return RegistryState.NoRegistryFolder;

        var path = Path.Combine(registryFolder, RegistryFileName);
        if (!File.Exists(path))
            return RegistryState.RegistryFileMissing;

        try
        {
            var entry = FindEntry(JsonNode.Parse(File.ReadAllText(path)), extensionId);
            if (entry == null)
                return RegistryState.NotListed;

            if (entry["track"] != null)
                return RegistryState.Tracked;

            if (entry["versions"] is JsonArray versions)
            {
                foreach (var listed in versions)
                {
                    if ((string?)listed?["version"] == version)
                        return RegistryState.VersionAlreadyListed;
                }
            }

            return RegistryState.ListedWithoutVersion;
        }
        catch (Exception e) when (e is JsonException or IOException or InvalidOperationException)
        {
            Log.Warning($"Could not read {path}: {e.Message}");
            return RegistryState.RegistryFileMissing;
        }
    }

    /// <summary>
    /// Adds the release as the newest version of its registry entry, creating the entry if the extension isn't
    /// listed yet. Refuses tracked entries (they publish through their own extension.json) and versions that are
    /// already listed, since a published file must never change.
    /// </summary>
    public static bool TryAddToRegistry(string registryFolder, Release release, out string message)
    {
        if (release.DownloadUrl == null)
        {
            message = "The project isn't in a GitHub repository, so there is no download address for the registry.";
            return false;
        }

        var state = CheckRegistry(registryFolder, release.ExtensionId, release.Version);
        switch (state)
        {
            case RegistryState.NoRegistryFolder:
            case RegistryState.RegistryFileMissing:
                message = $"No {RegistryFileName} in the registry folder \"{registryFolder}\".";
                return false;
            case RegistryState.Tracked:
                message = $"{release.ExtensionId} is tracked: publish it by updating its extension.json, not the registry.";
                return false;
            case RegistryState.VersionAlreadyListed:
                message = $"Version {release.Version} of {release.ExtensionId} is already in the registry. Raise the version and export again.";
                return false;
        }

        var path = Path.Combine(registryFolder, RegistryFileName);
        try
        {
            if (JsonNode.Parse(File.ReadAllText(path)) is not JsonObject root)
            {
                message = $"Could not update {path}: it doesn't hold a JSON object.";
                return false;
            }

            if (root["extensions"] is not JsonArray extensions)
                root["extensions"] = extensions = new JsonArray();

            var entry = FindEntry(root, release.ExtensionId);
            if (entry == null)
            {
                entry = new JsonObject
                            {
                                ["id"] = release.ExtensionId,
                                ["title"] = release.Title,
                                ["description"] = release.Description,
                                ["author"] = release.Author,
                                ["licence"] = release.Licence,
                                ["kind"] = "source",
                                ["source"] = $"https://github.com/{release.Repository}",
                                ["versions"] = new JsonArray(),
                            };
                extensions.Add(entry);
            }

            if (entry["versions"] is not JsonArray versions)
                entry["versions"] = versions = new JsonArray();

            versions.Insert(0, new JsonObject
                                   {
                                       ["version"] = release.Version,
                                       ["minTixlVersion"] = release.MinTixlVersion,
                                       ["url"] = release.DownloadUrl,
                                       ["size"] = release.Size,
                                       ["sha256"] = release.Sha256,
                                       ["published"] = DateTime.Now.ToString("yyyy-MM-dd"),
                                   });

            File.WriteAllText(path, root.ToJsonString(_jsonOptions) + "\n");
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            message = $"Could not update {path}: {e.Message}";
            return false;
        }

        message = $"Added version {release.Version} of {release.ExtensionId} to {path}.";
        return true;
    }

    /// <summary>
    /// The commands that publish the release: create the tagged GitHub release with the package, then commit and push
    /// the registry. One command per line, runnable in bash and PowerShell.
    /// </summary>
    public static string BuildCommands(Release release, string registryFolder)
    {
        var lines = new List<string>();
        if (release.Repository != null)
        {
            lines.Add($"gh release create {release.Tag} -R {release.Repository} --target {release.Branch} "
                      + $"--title \"{release.Title} {release.Version}\" "
                      + $"--notes \"Install from TiXL {release.MinTixlVersion}+: Settings > Extensions.\" \"{release.PackagePath}\"");
        }
        else
        {
            lines.Add($"# Upload \"{release.PackagePath}\" and put its download address into the registry entry.");
        }

        if (!string.IsNullOrWhiteSpace(registryFolder))
            lines.Add($"cd \"{registryFolder}\" && git add {RegistryFileName} && git commit -m \"{release.ExtensionId} {release.Version}\" && git push");

        return string.Join('\n', lines);
    }

    /// <summary>
    /// True if the project folder has changes git doesn't have committed; the release tag would then point at
    /// sources that differ from the package. False if git isn't available.
    /// </summary>
    public static bool HasUncommittedChanges(string projectFolder)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("git", ["status", "--porcelain", "--", "."])
                                                  {
                                                      WorkingDirectory = projectFolder,
                                                      RedirectStandardOutput = true,
                                                      RedirectStandardError = true,
                                                      UseShellExecute = false,
                                                      CreateNoWindow = true,
                                                  });
            if (process == null)
                return false;

            // Both pipes are drained in the background, so a slow git or a full stderr pipe can't outlast the timeout
            var outputTask = process.StandardOutput.ReadToEndAsync();
            _ = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(GitTimeoutMs))
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException)
                {
                    // Exited meanwhile
                }

                return false;
            }

            var output = outputTask.GetAwaiter().GetResult();

            // Build output and editor state in .temp are local and never part of a package
            foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                if (!line.Contains("/.temp/", StringComparison.Ordinal) && !line.EndsWith("/.temp", StringComparison.Ordinal))
                    return true;
            }

            return false;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            return false;
        }
    }

    /** Reads owner/repository of the "origin" remote and the checked-out branch from the git checkout containing the folder. */
    private static bool TryGetGitHubRepository(string folder, out string? repository, out string? branch)
    {
        repository = null;
        branch = null;
        for (var current = new DirectoryInfo(folder); current != null; current = current.Parent)
        {
            var gitFolder = Path.Combine(current.FullName, ".git");
            if (!Directory.Exists(gitFolder))
                continue;

            try
            {
                var config = File.ReadAllText(Path.Combine(gitFolder, "config"));
                var origin = OriginUrl().Match(config);
                if (origin.Success && GitHubSlug().Match(origin.Groups[1].Value) is { Success: true } slug)
                    repository = slug.Groups[1].Value;

                var head = File.ReadAllText(Path.Combine(gitFolder, "HEAD")).Trim();
                if (head.StartsWith("ref: refs/heads/", StringComparison.Ordinal))
                    branch = head["ref: refs/heads/".Length..];
            }
            catch (IOException)
            {
                return false;
            }

            return repository != null;
        }

        return false;
    }

    private static JsonObject? FindEntry(JsonNode? root, string extensionId)
    {
        if (root?["extensions"] is not JsonArray extensions)
            return null;

        foreach (var entry in extensions)
        {
            if (entry is JsonObject entryObject && string.Equals((string?)entryObject["id"], extensionId, StringComparison.OrdinalIgnoreCase))
                return entryObject;
        }

        return null;
    }

    [GeneratedRegex(@"\[remote ""origin""\][^\[]*?url\s*=\s*(\S+)", RegexOptions.Singleline)]
    private static partial Regex OriginUrl();

    [GeneratedRegex(@"github\.com[:/]([\w.-]+/[\w.-]+?)(?:\.git)?/?$")]
    private static partial Regex GitHubSlug();

    private const string RegistryFileName = "registry.json";
    private const int GitTimeoutMs = 3000;

    private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
}
