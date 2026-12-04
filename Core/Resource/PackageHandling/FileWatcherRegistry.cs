#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using T3.Core.Logging;
using T3.Core.Resource.Assets;
using T3.Core.Utils;

namespace T3.Core.Resource;

/// <summary>
/// Resolves which <see cref="ResourceFileWatcher"/> covers a file and owns the ad-hoc watchers for folders that no
/// package or linked asset folder watches — render outputs, downloads, fonts on another drive. Resource hooks go
/// through here because a package's own watcher only ever sees files below its assets folder.
/// </summary>
internal static class FileWatcherRegistry
{
    public static void AddHook(string absolutePath, FileWatcherAction action)
    {
        if (string.IsNullOrWhiteSpace(absolutePath))
            return;

        ArgumentNullException.ThrowIfNull(action);
        var path = NormalizePath(absolutePath);

        lock (_lock)
        {
            if (TryGetContainingWatcher(path, out var watcher))
            {
                watcher.AddFileHook(path, action);
                return;
            }

            // Nothing watches the file's folder yet: watch that folder directly. Files that belong together
            // (one render output folder, one asset drop folder) share the watcher.
            var directory = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            {
                Log.Warning($"Can't watch '{absolutePath}' because its folder does not exist.");
                return;
            }

            var entry = GetOrCreateExternalWatcher(directory);
            entry.Watcher.AddFileHook(path, action);
            entry.HookCount++;
        }
    }

    public static void RemoveHook(string absolutePath, FileWatcherAction action)
    {
        if (string.IsNullOrWhiteSpace(absolutePath))
            return;

        var path = NormalizePath(absolutePath);

        lock (_lock)
        {
            if (TryGetContainingWatcher(path, out var watcher) && watcher.RemoveFileHook(path, action))
                return;

            // The hook of a moved file stays with the watcher of the folder it came from.
            ExternalWatcher? matchedEntry = null;
            foreach (var entry in _externalWatchers.Values)
            {
                if (!entry.Watcher.RemoveFileHook(path, action))
                    continue;

                matchedEntry = entry;
                break;
            }

            if (matchedEntry != null)
            {
                ReleaseExternalWatcherHook(matchedEntry.Watcher);
                return;
            }

            foreach (var package in ResourcePackageManager.SharedResourcePackages)
            {
                package.FileWatcher?.RemoveFileHook(path, action);
            }
        }
    }

    /// <summary>
    /// Re-homes a hook after its file moved. Cross-folder moves need this because the new folder's watcher never
    /// saw the rename; the old watcher still holds the entry under the new path.
    /// </summary>
    public static void Rehook(string absolutePath, FileWatcherAction action)
    {
        RemoveHook(absolutePath, action);
        AddHook(absolutePath, action);
    }

    private static bool TryGetContainingWatcher(string path, [NotNullWhen(true)] out ResourceFileWatcher? watcher)
    {
        foreach (var mount in AssetLinkFolders.Mounts)
        {
            var mountWatcher = mount.Watcher;
            if (mountWatcher == null || !mountWatcher.CanWatch(path))
                continue;

            watcher = mountWatcher;
            return true;
        }

        foreach (var package in ResourcePackageManager.SharedResourcePackages)
        {
            var packageWatcher = package.FileWatcher;
            if (packageWatcher == null || !packageWatcher.CanWatch(path))
                continue;

            watcher = packageWatcher;
            return true;
        }

        watcher = null;
        return false;
    }

    private static ExternalWatcher GetOrCreateExternalWatcher(string directory)
    {
        if (_externalWatchers.TryGetValue(directory, out var existing))
            return existing;

        var watcher = new ResourceFileWatcher(directory, includeSubdirectories: false, createDirectory: false);
        var entry = new ExternalWatcher(watcher);
        _externalWatchers[directory] = entry;
        return entry;
    }

    private static void ReleaseExternalWatcherHook(ResourceFileWatcher watcher)
    {
        string? emptyDirectory = null;
        foreach (var (directory, entry) in _externalWatchers)
        {
            if (!ReferenceEquals(entry.Watcher, watcher))
                continue;

            if (--entry.HookCount <= 0)
                emptyDirectory = directory;

            break;
        }

        if (emptyDirectory == null)
            return;

        if (_externalWatchers.Remove(emptyDirectory, out var removed))
            removed.Watcher.Dispose();
    }

    private static string NormalizePath(string path)
    {
        try
        {
            return Path.GetFullPath(path).ToForwardSlashes();
        }
        catch (Exception)
        {
            return path.ToForwardSlashes();
        }
    }

    private sealed class ExternalWatcher(ResourceFileWatcher watcher)
    {
        public readonly ResourceFileWatcher Watcher = watcher;
        public int HookCount;
    }

    private static readonly Lock _lock = new();
    private static readonly Dictionary<string, ExternalWatcher> _externalWatchers =
        new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
}
