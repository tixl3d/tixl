#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using T3.Core.Logging;
using T3.Core.Model;

using T3.Core.Resource.Assets;
using T3.Core.Utils;

namespace T3.Core.Resource;

public sealed class FileResource: IResource
{
    public Asset Asset { get; private set; }
    
    // Delegate to the asset for convenience
    public string AbsolutePath => Asset.FullPath;
    public IResourcePackage? ResourcePackage => Asset.Package; // Resolved via Registry
    
    IResourcePackage? IResource.OwningPackage => ResourcePackage;
    private FileResource(Asset asset)
    {
        Asset = asset;
        _onResourceChanged = OnFileResourceChanged;
    }
    
    ~FileResource()
    {
        lock (CollectionLock)
        {
            if (_registered)
                Unregister(this);
        }
    }
    
    private void OnFileResourceChanged(WatcherChangeTypes changeTypes, string absolutePath)
    {
        // todo - do we need to dispatch this to the main thread?
        if (changeTypes.WasMoved())
        {
            ChangeFilePath(absolutePath);
            FileMoved?.Invoke(this, absolutePath);
        }
        else if (changeTypes.WasDeleted())
        {
            Log.Debug($"Resource {GetType().BaseType} deleted: \"{AbsolutePath}\"");
            FileDeleted?.Invoke(this, EventArgs.Empty);
        }
        
        NotifyFileChanged(changeTypes);
    }

    private void NotifyFileChanged(WatcherChangeTypes changeTypes)
    {
        foreach (var notify in Delegate.EnumerateInvocationList(FileChanged))
        {
            try
            {
                notify(this, changeTypes);
            }
            catch (Exception e)
            {
                Log.Error($"Error notifying file change for '{Asset.Address}': {e}");
            }
        }
    }
    
    private void ChangeFilePath(string absolutePath)
    {
        Log.Warning($"FileResource.ChangeFilePath({absolutePath}) currently not implemented.");
        // TODO: Check
        // if (!_registered)
        // {
        //     AbsolutePath = absolutePath;
        //     return;
        // }
        //
        // // todo - packages should pre-load resources to manage them themselves? what about resources not owned by a package?
        // // todo - check to see if owning package has changed
        // // todo - adjust dependencies if owning package did change
        //
        // lock (CollectionLock)
        // {
        //     Unregister(this);
        //     
        //     AbsolutePath = absolutePath;
        //     _fileInfo = null;
        //     Register(this);
        // }
    }
    
    internal void Claim(IResource owner)
    {
        lock (CollectionLock)
        {
            Debug.Assert(!_instantiatedResources.Contains(owner));
            _instantiatedResources.Add(owner);
            
            if(owner.OwningPackage is SymbolPackage symbolPackage)
                symbolPackage.AddResourceDependencyOn(this);
            
            var firstClaim = _instantiatedResources.Count == 1;
            if (firstClaim)
            {
                _registered = FileResourcesByAssetId.TryAdd(Asset.Id, this);
            }
            else if (Asset.Package is not ExternalAssetsPackage)
            {
                return;
            }

            if (!_registered || string.IsNullOrEmpty(AbsolutePath))
                return;

            var watcher = GetOrCreateWatcher(Asset);
            if (watcher == null || watcher == _watcher)
                return;

            _watcher?.RemoveFileHook(AbsolutePath, _onResourceChanged);
            _watcher = watcher;
            watcher.AddFileHook(AbsolutePath, _onResourceChanged);

            // Existing consumers may have missed saves while the directory was unwatched.
            if (!firstClaim)
                watcher.InvalidateFile(AbsolutePath);
        }
    }
    
    internal void Release(IResource owner)
    {
        lock (CollectionLock)
        {
            var removed = _instantiatedResources.Remove(owner);
            Debug.Assert(removed);
            
            if(owner.OwningPackage is SymbolPackage symbolPackage)
                symbolPackage.RemoveResourceDependencyOn(this);
            
            if (_instantiatedResources.Count == 0 && _registered)
            {
                Unregister(this);
            }
        }
    }
    
    
    public static bool TryGetFileResource(string? address, IResourceConsumer? owner, [NotNullWhen(true)] out FileResource? resource)
        => TryGetFileResource(address, owner, out resource, watchMissing: false);

    internal static bool TryGetFileResource(string? address, IResourceConsumer? owner, [NotNullWhen(true)] out FileResource? resource, bool watchMissing)
    {
        resource = null;
        if (string.IsNullOrWhiteSpace(address))
            return false;

        if (!AssetRegistry.TryGetAsset(address, out var asset))
        {
            var diskPath = address.ToForwardSlashes();
            if (File.Exists(diskPath) || (watchMissing && Path.IsPathFullyQualified(diskPath)
                                         && !diskPath.Contains('\0') && Directory.Exists(Path.GetDirectoryName(diskPath))))
            {
                // Standalone files belong to the live resource, not the asset library.
                if (!AssetRegistry.TryToGetAssetFromFilepath(diskPath, false, out asset))
                    asset = AssetRegistry.CreateExternalFileAsset(diskPath);
            }
            else if (watchMissing && diskPath.Contains(AssetRegistry.PackageSeparator))
            {
                asset = AssetRegistry.GetMissingLinkedFile(diskPath);
            }
        }

        if (asset == null)
        {
            #if DEBUG
            Log.Warning($"Resource not found: '{address}'", owner!);
            #endif
            return false;
        }

        lock (CollectionLock)
        {
            if (FileResourcesByAssetId.TryGetValue(asset.Id, out resource))
                return true;

            resource = new FileResource(asset);
        }

        return true;
    }
    
    
    internal static void InvalidateLinkedFiles(Asset root)
    {
        List<FileResource>? obsolete = null;
        lock (CollectionLock)
        {
            foreach (var file in FileResourcesByAssetId.Values)
            {
                var asset = file.Asset;
                if (asset.FolderLinkMountId == Guid.Empty || asset.PackageId != root.PackageId
                    || !asset.Address.StartsWith(root.Address, StringComparison.OrdinalIgnoreCase))
                    continue;

                // A change handler may immediately claim the same address on the replacement mount.
                file.IsSuperseded = true;
                Unregister(file);
                (obsolete ??= []).Add(file);
            }
        }

        if (obsolete == null)
            return;

        foreach (var file in obsolete)
            file.NotifyFileChanged(WatcherChangeTypes.Changed);
    }

    private static ResourceFileWatcher? GetOrCreateWatcher(Asset asset)
    {
        if (asset.FolderLinkMountId != Guid.Empty)
            return AssetLinkFolders.TryGetMountById(asset.FolderLinkMountId, out var mount) ? mount.Watcher : null;

        return asset.Package is ExternalAssetsPackage
                   ? ResourcePackageManager.GetOrCreateExternalWatcher(asset.FullPath)
                   : asset.Package.FileWatcher;
    }

    private static void Unregister(FileResource resource)
    {
        var asset = resource.Asset;
        if (!FileResourcesByAssetId.Remove(asset.Id))
            return;

        resource._watcher?.RemoveFileHook(asset.FullPath, resource._onResourceChanged);
        resource._watcher = null;
    
        resource._registered = false;
    }
    
    //public string AbsolutePath { get; private set; }
    public string? FileExtension => FileInfo?.Extension;
    //public IResourcePackage? ResourcePackage { get; private set; }
    
    private FileInfo? _fileInfo;
    public FileInfo? FileInfo
    {
        get
        {
            if (Asset.LinkTargetMissing)
                return null;

            if (_fileInfo == null)
            {
                try
                {
                    return _fileInfo = new FileInfo(AbsolutePath);
                }
                catch (Exception e)
                {
                    Log.Error($"Failed to create file info for {AbsolutePath}: {e}");
                    return null;
                }
            }
            
            try
            {
                _fileInfo.Refresh();
            }
            catch (Exception e)
            {
                Log.Error($"Failed to refresh file info for {AbsolutePath}: {e}");
            }
            
            return _fileInfo;
        }
    }
    
    public bool TryOpenFileStream([NotNullWhen(true)] out FileStream? fileStream, [NotNullWhen(false)] out string? reason, FileAccess access,
                                  FileMode mode = FileMode.Open)
    {
        try
        {
            fileStream = new FileStream(AbsolutePath, mode, access);
            reason = null;
            return true;
        }
        catch (Exception e)
        {
            reason = e.ToString();
            fileStream = null;
            return false;
        }
    }
    
    public event EventHandler? FileDeleted;
    public event EventHandler<string>? FileMoved;
    public event EventHandler<WatcherChangeTypes>? FileChanged;
    
    private readonly FileWatcherAction _onResourceChanged;
    private ResourceFileWatcher? _watcher;
    private bool _registered;
    internal bool IsSuperseded { get; private set; }
    
    private static readonly Dictionary<Guid, FileResource> FileResourcesByAssetId = new();
    
    //private static readonly Dictionary<string, FileResource> FileResources = new();
    //public static readonly IReadOnlyCollection<FileResource> AllFileResources = FileResources.Values;
    private readonly List<IResource> _instantiatedResources = new();
    private static readonly object CollectionLock = new();
}
