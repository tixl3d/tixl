#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using T3.Core.Resource.Assets;
using T3.Core.Utils;

namespace T3.Core.Resource;

/// <summary>
/// File handler and GPU resource generator. 
/// </summary>
/// Todo: Should probably be split into multiple classes
public static class ResourcePackageManager
{
    static ResourcePackageManager()
    {
    }

    internal static void AddSharedResourceFolder(IResourcePackage resourcePackage, bool allowSharedNonCodeFiles)
    {
        _sharedResourcePackages.Add(resourcePackage);
        resourcePackage.AssetsFolder.ToForwardSlashesUnsafe();
    }

    internal static void RemoveSharedResourceFolder(IResourcePackage resourcePackage)
    {
        _sharedResourcePackages.Remove(resourcePackage);
    }

    public static IReadOnlyList<IResourcePackage> SharedResourcePackages => _sharedResourcePackages;
    private static readonly List<IResourcePackage> _sharedResourcePackages = new(4);

    public static void EnableExternalFileWatching()
    {
        lock (_externalWatcherLock)
            _externalWatchers ??= new(StringComparer.FromComparison(AssetRegistry.PathComparison));
    }

    public static void DisableExternalFileWatching()
    {
        Dictionary<string, ResourceFileWatcher>? watchers;
        lock (_externalWatcherLock)
        {
            watchers = _externalWatchers;
            _externalWatchers = null;
        }

        if (watchers != null)
            foreach (var watcher in watchers.Values)
                watcher.Dispose();
    }

    internal static ResourceFileWatcher? GetOrCreateExternalWatcher(string absolutePath)
    {
        lock (_externalWatcherLock)
        {
            if (_externalWatchers == null)
                return null;

            var folder = Path.GetDirectoryName(absolutePath)?.ToForwardSlashes();
            if (folder == null)
                return null;
            if (_externalWatchers.TryGetValue(folder, out var watcher))
                return watcher;
            if (!Directory.Exists(folder))
                return null;

            watcher = ResourceFileWatcher.TryCreate(folder, ResourceFileWatcher.WatcherKinds.External);
            if (watcher != null)
                _externalWatchers.Add(folder, watcher);
            return watcher;
        }
    }
    
    /// <summary>
    /// Called at the beginning of each frame.
    /// </summary>
    public static void RaiseFileWatchingEvents()
    {
        // Dispatched to main thread. Iterate over a copy: event handlers may create or dispose
        // watchers (e.g. mounting/unmounting linked asset folders), which mutates _fileWatchers.
        lock (_fileWatchers)
        {
            _dispatchBuffer.Clear();
            _dispatchBuffer.AddRange(_fileWatchers);
        }

        foreach (var fileWatcher in _dispatchBuffer)
        {
            fileWatcher.RaiseQueuedFileChanges();
        }
    }

    internal static void UnregisterWatcher(ResourceFileWatcher resourceFileWatcher)
    {
        if (resourceFileWatcher.ExternalDirectory is { } folder)
        {
            lock (_externalWatcherLock)
            {
                // A failed watcher may be released after a new subscription replaced it.
                if (_externalWatchers != null && _externalWatchers.TryGetValue(folder, out var current) && current == resourceFileWatcher)
                    _externalWatchers.Remove(folder);
            }
        }

        lock (_fileWatchers)
            _fileWatchers.Remove(resourceFileWatcher);
    }

    internal static void RegisterWatcher(ResourceFileWatcher resourceFileWatcher)
    {
        lock (_fileWatchers)
            _fileWatchers.Add(resourceFileWatcher);
    }

    private static readonly Lock _externalWatcherLock = new();
    private static Dictionary<string, ResourceFileWatcher>? _externalWatchers;
    private static readonly List<ResourceFileWatcher> _fileWatchers = [];
    private static readonly List<ResourceFileWatcher> _dispatchBuffer = [];
}