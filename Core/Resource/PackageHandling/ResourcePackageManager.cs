#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using T3.Core.Logging;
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

    internal static ResourceFileWatcher? GetExternalWatcher(string path)
    {
        var folder = Path.GetDirectoryName(path);
        if (string.IsNullOrEmpty(folder))
            return null;

        lock (_fileWatchers)
        {
            foreach (var watcher in _fileWatchers)
            {
                if (watcher.WatchesExternalFolder(folder))
                    return watcher;
            }

            try
            {
                return Directory.Exists(folder) ? new ResourceFileWatcher(folder, isExternal: true) : null;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or PlatformNotSupportedException)
            {
                Log.Warning($"Cannot watch external folder '{folder}': {e.Message}");
                return null;
            }
        }
    }

    internal static void UnregisterWatcher(ResourceFileWatcher resourceFileWatcher)
    {
        lock (_fileWatchers)
            _fileWatchers.Remove(resourceFileWatcher);
    }

    internal static void RegisterWatcher(ResourceFileWatcher resourceFileWatcher)
    {
        lock (_fileWatchers)
            _fileWatchers.Add(resourceFileWatcher);
    }

    private static readonly List<ResourceFileWatcher> _fileWatchers = [];
    private static readonly List<ResourceFileWatcher> _dispatchBuffer = [];
}