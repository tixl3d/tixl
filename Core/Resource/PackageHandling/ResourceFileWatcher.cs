#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using T3.Core.IO;
using T3.Core.Logging;
using T3.Core.Resource.Assets;
using T3.Core.Settings;
using T3.Core.Utils;

namespace T3.Core.Resource;

/// <summary>
/// Handles events for loaded resources files and forwards them to 
/// </summary>
public sealed class ResourceFileWatcher : IDisposable
{
    /// <param name="watchedFolder">Folder to watch. Stored as an absolute path so OS events compare equal.</param>
    /// <param name="includeSubdirectories">Package folders watch everything below them; ad-hoc folder
    /// watchers for files outside packages stay flat to keep their handle count and event volume low.</param>
    /// <param name="createDirectory">Package asset folders are created on demand; a folder that already hosts
    /// the watched file must not be created by watching it.</param>
    public ResourceFileWatcher(string watchedFolder, bool includeSubdirectories = true, bool createDirectory = true)
    {
        if (createDirectory)
        {
            Directory.CreateDirectory(watchedFolder);
        }

        _watchedDirectory = Path.GetFullPath(watchedFolder);
        _includeSubdirectories = includeSubdirectories;

        // Watch unconditionally (not only while file hooks exist): external changes to the
        // assets folder must keep the AssetRegistry and asset library in sync.
        _fsWatcher = CreateFsWatcher();
        ResourcePackageManager.RegisterWatcher(this);
    }

    public void Dispose()
    {
        DisposeFileWatcher(ref _fsWatcher);

        _fileChangeActions.Clear();
        ResourcePackageManager.UnregisterWatcher(this);
    }

    internal void AddFileHook(string filepath, FileWatcherAction action)
    {
        if (string.IsNullOrWhiteSpace(filepath))
            return;

        ArgumentNullException.ThrowIfNull(action);

        var key = filepath.ToForwardSlashes();
        if (!CanWatch(key))
        {
            Log.Error($"Cannot watch file outside of watched directory: \"{filepath}\" is not in \"{_watchedDirectory}\"");
            return;
        }

        if (!_fileChangeActions.TryGetValue(key, out var existingActions))
        {
            existingActions = new List<FileWatcherAction>();
            _fileChangeActions.TryAdd(key, existingActions);
        }

        existingActions.Add(action);
    }

    /// <summary>True when this watcher receives events for the given file.</summary>
    internal bool CanWatch(string absolutePath)
    {
        var path = absolutePath.ToForwardSlashes();
        var root = _watchedDirectory.ToForwardSlashes();
        if (!path.StartsWith(root, PathComparison))
            return false;

        // "/a/bc" must not count as being below "/a/b".
        return path.Length == root.Length || root.EndsWith('/') || path[root.Length] == '/';
    }

    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static readonly StringComparer PathComparer =
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <returns>True when the hook was registered for this path in this watcher.</returns>
    internal bool RemoveFileHook(string absolutePathFs, FileWatcherAction onResourceChanged)
    {
        var key = absolutePathFs.ToForwardSlashes();
        if (!_fileChangeActions.TryGetValue(key, out var actions))
            return false;

        if (!actions.Remove(onResourceChanged))
            return false;

        if (actions.Count == 0)
            _fileChangeActions.Remove(key, out _);

        return true;
    }

    internal void RaiseQueuedFileChanges()
    {
        var currentTime = DateTime.UtcNow.Ticks;
        const long thresholdTicks = 394 * TimeSpan.TicksPerMillisecond;

        lock (_eventLock)
        {
            if (_newFileEvents.Count == 0)
                return;

            var fileEvents = _newFileEvents.OrderBy(x => x.Value.TimeTicks).ToArray();
            FileKey previous = default;
            HashSet<string>? dispatchedPaths = null;

            foreach (var (fileKey, details) in fileEvents)
            {
                if (currentTime - details.TimeTicks < thresholdTicks)
                    break;

                _newFileEvents.Remove(fileKey);

                if (fileKey == previous)
                    continue;

                previous = fileKey;
                var path = details.Args.FullPath.ToForwardSlashes();

                // 1. Synchronize the AssetRegistry
                if (fileKey.IsRename && details.Args is RenamedEventArgs renamedArgs)
                {
                    var renamedArgsOldFullPath = renamedArgs.OldFullPath.ToForwardSlashes();
                    if (_fileChangeActions.Remove(renamedArgsOldFullPath, out var actions1))
                    {
                        if (_fileChangeActions.TryGetValue(path, out var previousActions))
                        {
                            previousActions.AddRange(actions1);
                        }
                        else
                        {
                            _fileChangeActions.TryAdd(path, actions1);
                        }
                    }

                    FileRenamed?.Invoke(renamedArgsOldFullPath, renamedArgs.FullPath);
                    FileStateChangeCounter++;
                }
                else if (fileKey.ChangeType == WatcherChangeTypes.Deleted)
                {
                    FileDeleted?.Invoke(this, path);
                    FileStateChangeCounter++;
                }
                else if (fileKey.ChangeType == WatcherChangeTypes.Created)
                {
                    // Only register if it's a file we care about
                    if (!FileLocations.IgnoredFiles.Contains(Path.GetFileName(path)))
                    {
                        // This will invoke an AssetRegistry Update for editable projects
                        FileCreated?.Invoke(this, path);
                    }
                    FileStateChangeCounter++;
                }

                // 2. Dispatch hooks. A save can raise several events for the same path (Created + Changed);
                // reloading once per path avoids dropping the freshly loaded value again.
                if (_fileChangeActions.TryGetValue(path, out var actions)
                    && (dispatchedPaths ??= new HashSet<string>(PathComparer)).Add(path))
                {
                    foreach (var action in actions)
                    {
                        _queuedActions.Enqueue(new FileWatchQueuedAction(details.Args.ChangeType, path, action));
                    }
                    FileStateChangeCounter++;
                }
            }
        }

        // Process the actions outside the lock
        while (_queuedActions.TryDequeue(out var queuedAction))
        {
            try
            {
                queuedAction.Action(queuedAction.ChangeType, queuedAction.FullPath);
            }
            catch (Exception exception)
            {
                Log.Error($"Error in file change action: {exception}");
            }
        }
    }

    private void OnFileCreated(object sender, FileSystemEventArgs e)
    {
        if(CoreSettings.Config.LogFileEvents)
            Log.Debug($"FileEvent(create): {e.FullPath}");

        // FileCreated is raised from the debounced queue in RaiseQueuedFileChanges,
        // on the main thread and with IgnoredFiles filtered out.
        OnFileChanged(this, e);
    }

    private void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        if(CoreSettings.Config.LogFileEvents)
            Log.Debug($"FileEvent(change) [{e.ChangeType}] {e.FullPath}");
        
        var isRenamed = e is RenamedEventArgs;

        var fileKey = new FileKey(e.FullPath, e.ChangeType, isRenamed);
        lock (_eventLock)
        {
            _newFileEvents[fileKey] = new FileWatchDetails(DateTime.UtcNow.Ticks, e);
            FileStateChangeCounter++;
        }
    }

    private void OnError(object sender, ErrorEventArgs e)
    {
        if(CoreSettings.Config.LogFileEvents)
            Log.Error($"FileEvent(error): {e.GetException()}");

        // Runs on a thread-pool thread - an escaping exception would kill the process.
        DisposeFileWatcher(ref _fsWatcher);
        try
        {
            if (Directory.Exists(_watchedDirectory))
            {
                _fsWatcher = CreateFsWatcher();
            }
            else
            {
                // The watched folder was deleted or renamed (e.g. the user removed the project
                // while it was loaded). Recreating it would be wrong - stop watching instead.
                Log.Warning($"Watched directory '{_watchedDirectory}' no longer exists - stopping file watcher.");
            }
        }
        catch (Exception exception)
        {
            Log.Warning($"Failed to restart file watcher for '{_watchedDirectory}': {exception.Message}");
        }
    }

    private FileSystemWatcher CreateFsWatcher()
    {
        var fsWatcher = new FileSystemWatcher(_watchedDirectory)
                            {
                                IncludeSubdirectories = _includeSubdirectories,
                                EnableRaisingEvents = true,
                                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.DirectoryName
                            };

        fsWatcher.Changed += OnFileChanged;
        fsWatcher.Renamed += OnFileChanged;
        fsWatcher.Created += OnFileCreated;
        fsWatcher.Deleted += OnFileDeleted;
        fsWatcher.Error += OnError;
        return fsWatcher;
    }

    private void OnFileDeleted(object sender, FileSystemEventArgs e)
    {
        OnFileChanged(sender, e);
        if(CoreSettings.Config.LogFileEvents)
            Log.Debug($"FileEvent(delete): {e.FullPath}");
    }

    private static void DisposeFileWatcher(ref FileSystemWatcher? watcher)
    {
        if (watcher == null)
            return;

        watcher.EnableRaisingEvents = false;
        watcher.Dispose();
        watcher = null;
    }

    private record struct FileKey(string Path, WatcherChangeTypes ChangeType, bool IsRename);

    private record struct FileWatchDetails(long TimeTicks, FileSystemEventArgs Args);

    private record struct FileWatchQueuedAction(WatcherChangeTypes ChangeType, string FullPath, FileWatcherAction Action);

    private readonly Dictionary<FileKey, FileWatchDetails> _newFileEvents = new();
    private readonly Lock _eventLock = new();
    private readonly string _watchedDirectory;
    private readonly bool _includeSubdirectories;
    private FileSystemWatcher? _fsWatcher;

    private readonly ConcurrentDictionary<string, List<FileWatcherAction>> _fileChangeActions = new(PathComparer);
    private readonly Queue<FileWatchQueuedAction> _queuedActions = new();
    public event EventHandler<string>? FileCreated;
    public event EventHandler<string>? FileDeleted;
    public event Action<string, string>? FileRenamed; // OldPath, NewPath

    /// <summary>
    /// This is incremented on every file change event and can be used for cache invalidation (e.g. for complex FileLists)
    /// </summary>
    public static int FileStateChangeCounter { get; set; }
}

internal delegate void FileWatcherAction(WatcherChangeTypes changeTypes, string absolutePath);

internal static class WatcherChangeTypesExtensions
{
    public static bool WasDeleted(this WatcherChangeTypes changeTypes)
    {
        return (changeTypes & WatcherChangeTypes.Deleted) == WatcherChangeTypes.Deleted;
    }

    public static bool WasMoved(this WatcherChangeTypes changeTypes)
    {
        return (changeTypes & WatcherChangeTypes.Renamed) == WatcherChangeTypes.Renamed;
    }

    public static bool WasCreated(this WatcherChangeTypes changeTypes)
    {
        return (changeTypes & WatcherChangeTypes.Created) == WatcherChangeTypes.Created;
    }

    public static bool WasChanged(this WatcherChangeTypes changeTypes)
    {
        return (changeTypes & WatcherChangeTypes.Changed) == WatcherChangeTypes.Changed;
    }
}