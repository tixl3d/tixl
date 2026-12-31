#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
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
    internal enum WatcherKinds { Project, Linked, External }

    public ResourceFileWatcher(string watchedFolder) : this(watchedFolder, WatcherKinds.Project) { }

    internal string? ExternalDirectory => _kind == WatcherKinds.External ? _watchedDirectory : null;

    internal static ResourceFileWatcher? TryCreate(string folder, WatcherKinds kind)
    {
        try
        {
            return new ResourceFileWatcher(folder, kind);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or System.ComponentModel.Win32Exception)
        {
            Log.Warning($"Cannot watch '{folder}': {e.Message}");
            return null;
        }
    }

    private ResourceFileWatcher(string watchedFolder, WatcherKinds kind)
    {
        _kind = kind;
        if (kind == WatcherKinds.Project)
            Directory.CreateDirectory(watchedFolder);
        _watchedDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(watchedFolder)).ToForwardSlashes();

        // Watch unconditionally (not only while file hooks exist): external changes to the
        // assets folder must keep the AssetRegistry and asset library in sync.
        _fsWatcher = CreateFsWatcher();
        ResourcePackageManager.RegisterWatcher(this);
    }

    public void Dispose()
    {
        lock (_watcherLock)
            DisposeFileWatcher(ref _fsWatcher);

        _fileChangeActions.Clear();
        ResourcePackageManager.UnregisterWatcher(this);
    }

    internal void AddFileHook(string filepath, FileWatcherAction action)
    {
        if (string.IsNullOrWhiteSpace(filepath))
            return;

        ArgumentNullException.ThrowIfNull(action);

        if (!CanWatch(filepath))
        {
            Log.Error($"Cannot watch file outside of watched directory: \"{filepath}\" is not in \"{_watchedDirectory}\"");
            return;
        }

        _fileChangeActions.GetOrAdd(filepath, static _ => []).Add(action);
    }

    internal bool CanWatch(string absolutePath)
    {
        var path = absolutePath.ToForwardSlashes();
        if (_kind == WatcherKinds.External)
            return Path.GetDirectoryName(path.AsSpan()).Equals(_watchedDirectory, AssetRegistry.PathComparison);

        return AssetRegistry.IsPathInDirectory(path, _watchedDirectory);
    }

    internal void RemoveFileHook(string absolutePathFs, FileWatcherAction onResourceChanged)
    {
        if (!_fileChangeActions.TryGetValue(absolutePathFs, out var actions))
            return;

        actions.Remove(onResourceChanged);
        if (actions.Count != 0)
            return;

        _fileChangeActions.Remove(absolutePathFs, out _);
        if (_kind == WatcherKinds.External && _fileChangeActions.IsEmpty)
            Dispose();
    }

    internal void RaiseQueuedFileChanges()
    {
        var currentTime = DateTime.UtcNow.Ticks;
        const long thresholdTicks = 394 * TimeSpan.TicksPerMillisecond;

        lock (_eventLock)
        {
            if (_newFileEvents.Count == 0)
                return;

            _readyEvents.Clear();
            foreach (var (key, details) in _newFileEvents)
            {
                if (currentTime - details.TimeTicks < thresholdTicks)
                    continue;

                _readyEvents.Add((key, details, _readyEvents.Count));
                _newFileEvents.Remove(key);
            }
        }

        if (_readyEvents.Count != 0)
        {
            // Preserve event order when several notifications share a clock tick.
            _readyEvents.Sort(static (a, b) => (a.Details.TimeTicks, a.Order).CompareTo((b.Details.TimeTicks, b.Order)));
            foreach (var (fileKey, details, _) in _readyEvents)
            {
                var path = fileKey.Path;

                // 1. Synchronize the AssetRegistry
                if (_kind != WatcherKinds.Project && details.Rename is { } replacement)
                {
                    FileRenamed?.Invoke(replacement.OldFullPath.ToForwardSlashes(), path);
                    FileStateChangeCounter++;
                }
                else if (details.Rename is { } renamedArgs)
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
                else if (_kind == WatcherKinds.Project && AssetLinkFolders.HasLinkExtension(path)
                         && AssetLinkFolders.TryGetMountForLinkFile(path, out var link))
                {
                    AssetLinkFolders.TryMount(path, link.Package);
                }

                // 2. Dispatch hooks to Resources/Operators
                if (_fileChangeActions.TryGetValue(path, out var actions))
                {
                    foreach (var action in actions)
                    {
                        _queuedActions.Enqueue(new FileWatchQueuedAction(fileKey.ChangeType, path, action));
                    }
                    FileStateChangeCounter++;
                }
            }
            _readyEvents.Clear();
        }

        // Process the actions outside the lock
        while (_queuedActions.TryDequeue(out var queuedAction))
        {
            try
            {
                // Replacing a linked or external file is a save, not a change to the selected address.
                var change = _kind != WatcherKinds.Project && queuedAction.ChangeType.WasMoved()
                                 ? WatcherChangeTypes.Changed
                                 : queuedAction.ChangeType;
                queuedAction.Action(change, queuedAction.FullPath);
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
        e.FullPath.ToForwardSlashesUnsafe();
        if (_kind != WatcherKinds.Project && e is RenamedEventArgs rename)
        {
            var oldPath = rename.OldFullPath.ToForwardSlashes();
            if (!oldPath.Equals(e.FullPath, AssetRegistry.PathComparison))
                InvalidateFile(oldPath);
        }

        if (_kind == WatcherKinds.External && !_fileChangeActions.ContainsKey(e.FullPath))
            return;

        if(CoreSettings.Config.LogFileEvents)
            Log.Debug($"FileEvent(change) [{e.ChangeType}] {e.FullPath}");
        
        QueueFileChange(new FileKey(e.FullPath, e.ChangeType), e as RenamedEventArgs);
    }

    internal void InvalidateFile(string path)
    {
        if (_fileChangeActions.ContainsKey(path))
            QueueFileChange(new FileKey(path, WatcherChangeTypes.Changed), null);
    }

    private void QueueFileChange(FileKey fileKey, RenamedEventArgs? rename)
    {
        lock (_eventLock)
        {
            _newFileEvents[fileKey] = new FileWatchDetails(DateTime.UtcNow.Ticks, rename);
            FileStateChangeCounter++;
        }
    }

    private void OnError(object sender, ErrorEventArgs e)
    {
        if(CoreSettings.Config.LogFileEvents)
            Log.Error($"FileEvent(error): {e.GetException()}");

        // Runs on a thread-pool thread - an escaping exception would kill the process.
        lock (_watcherLock)
        {
            if (sender != _fsWatcher)
                return;
            DisposeFileWatcher(ref _fsWatcher);
            try
            {
                _fsWatcher = CreateFsWatcher();
                return;
            }
            catch (Exception exception)
            {
                Log.Warning($"Failed to restart file watcher for '{_watchedDirectory}': {exception.Message}");
            }
        }
        ResourcePackageManager.UnregisterWatcher(this);
    }

    private FileSystemWatcher CreateFsWatcher()
    {
        var fsWatcher = new FileSystemWatcher(_watchedDirectory)
                            {
                                IncludeSubdirectories = _kind != WatcherKinds.External,
                                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.DirectoryName
                            };

        fsWatcher.Changed += OnFileChanged;
        fsWatcher.Renamed += OnFileChanged;
        fsWatcher.Created += OnFileCreated;
        fsWatcher.Deleted += OnFileDeleted;
        // Linux reports inotify_add_watch failures synchronously through Error.
        Exception? startupError = null;
        void CaptureError(object sender, ErrorEventArgs args) => startupError = args.GetException();
        if (_kind == WatcherKinds.External)
            fsWatcher.Error += CaptureError;
        try
        {
            fsWatcher.EnableRaisingEvents = true;
            if (startupError != null)
                throw new IOException(startupError.Message, startupError);
        }
        catch
        {
            fsWatcher.Dispose();
            throw;
        }
        if (_kind == WatcherKinds.External)
            fsWatcher.Error -= CaptureError;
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

    private record struct FileKey(string Path, WatcherChangeTypes ChangeType);

    private record struct FileWatchDetails(long TimeTicks, RenamedEventArgs? Rename);

    private record struct FileWatchQueuedAction(WatcherChangeTypes ChangeType, string FullPath, FileWatcherAction Action);

    private readonly Dictionary<FileKey, FileWatchDetails> _newFileEvents = new();
    private readonly List<(FileKey Key, FileWatchDetails Details, int Order)> _readyEvents = [];
    private readonly Lock _eventLock = new();
    private readonly Lock _watcherLock = new();
    private readonly WatcherKinds _kind;
    private readonly string _watchedDirectory;
    private FileSystemWatcher? _fsWatcher;

    private readonly ConcurrentDictionary<string, List<FileWatcherAction>> _fileChangeActions = new(StringComparer.FromComparison(AssetRegistry.PathComparison));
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