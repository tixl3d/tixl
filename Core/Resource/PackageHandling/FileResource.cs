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
    internal bool IsRegistered => _registered;
    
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
            if(_registered)
                Unregister(this);
        }
    }
    
    private void OnFileResourceChanged(WatcherChangeTypes changeTypes, string absolutePath)
    {
        if (changeTypes.WasMoved())
            FileMoved?.Invoke(this, absolutePath);
        else if (changeTypes.WasDeleted())
        {
            Log.Debug($"Resource {GetType().BaseType} deleted: \"{AbsolutePath}\"");
            FileDeleted?.Invoke(this, EventArgs.Empty);
        }
        
        FileChanged?.Invoke(this, changeTypes);
    }

    internal void Claim(IResource owner)
    {
        lock (CollectionLock)
        {
            Debug.Assert(!_instantiatedResources.Contains(owner));
            _instantiatedResources.Add(owner);
            
            if(owner.OwningPackage is SymbolPackage symbolPackage)
                symbolPackage.AddResourceDependencyOn(this);
            
            if (_instantiatedResources.Count == 1)
                Register(this);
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
            
            if (_instantiatedResources.Count == 0)
            {
                Unregister(this);
            }
        }
    }

    internal static void InvalidateLinkMount(Guid mountId)
    {
        if (mountId == Guid.Empty)
            return;

        // Relinking preserves asset IDs. Retire the old bindings before any callback can reclaim an ID.
        List<FileResource> affected = [];
        lock (CollectionLock)
        {
            foreach (var resource in FileResourcesByAssetId.Values)
            {
                if (resource.Asset.FolderLinkMountId == mountId)
                    affected.Add(resource);
            }

            foreach (var resource in affected)
                Unregister(resource);
        }

        foreach (var resource in affected)
            resource.FileChanged?.Invoke(resource, WatcherChangeTypes.Changed);
    }

    /// <summary>Checks a previously missing, slash-normalized address without resolving it again.</summary>
    internal static bool CanRetryMissingFile(string? normalizedAddress)
    {
        if (string.IsNullOrWhiteSpace(normalizedAddress))
            return false;

        return IsPackageAddress(normalizedAddress) ? AssetRegistry.TryGetAsset(normalizedAddress, out _) : File.Exists(normalizedAddress);
    }

    private static bool IsPackageAddress(string path) => path.IndexOf(AssetRegistry.PackageSeparator) > 1 && !Path.IsPathRooted(path);

    public static bool TryGetFileResource(string? address, IResourceConsumer? owner, [NotNullWhen(true)] out FileResource? resource)
    {
        resource = null;
        if (string.IsNullOrWhiteSpace(address))
            return false;

        // 1. Strict Registry Lookup: If it was registered on startup, use it.
        if (!AssetRegistry.TryGetAsset(address, out var asset) || asset.Package == AssetRegistry.ExternalAssetsPackage)
        {
            // 2. Check disk for external files and files not yet indexed by the watcher.
            // We normalize to forward slashes to match AssetRegistry conventions.
            var diskPath = address.ToForwardSlashes();

            if (File.Exists(diskPath))
            {
                asset = AssetRegistry.GetFileAsset(diskPath);
            }
            else if (IsPackageAddress(diskPath) && !diskPath.Contains("../", StringComparison.Ordinal)
                     && AssetRegistry.TryResolveAddress(diskPath, owner, out var absolutePath, out var package) && package != null)
            {
                asset = AssetRegistry.RegisterNewFile(new FileInfo(absolutePath), package);
            }
            else
            {
                asset = null;
            }
        }

        // 3. Final Check: If we still don't have an asset, it's a "File Not Found" state.
        if (asset == null)
        {
            #if DEBUG
            Log.Warning($"Resource not found: '{address}'", owner!);
            #endif
            return false;
        }

        // 4. Use Asset.Id to deduplicate the live FileResource instance.
        lock (CollectionLock)
        {
            if (FileResourcesByAssetId.TryGetValue(asset.Id, out resource))
                return true;

            resource = new FileResource(asset);
        }

        return true;
    }
    
    
    private static void Register(FileResource resource)
    {
        var asset = resource.Asset;
        var assetId = asset.Id;

        lock (CollectionLock)
        {
            if (!FileResourcesByAssetId.TryAdd(assetId, resource))
            {
                return;
            }
        }

        // Use the absolute path from the Asset for the OS-level file watcher hook
        var path = asset.FullPath;
        if (asset.FolderLinkMountId == Guid.Empty && !string.IsNullOrEmpty(path))
        {
            resource.ResourcePackage?.FileWatcher?.AddFileHook(path, resource._onResourceChanged);
        }
    
        resource._registered = true;
    }

    private static void Unregister(FileResource resource)
    {
        var asset = resource.Asset;
        var assetId = asset.Id;

        lock (CollectionLock)
        {
            if (!resource._registered || !FileResourcesByAssetId.Remove(assetId, out _))
            {
                return;
            }
        }

        var path = asset.FullPath.ToForwardSlashes();
        if (asset.FolderLinkMountId == Guid.Empty && !string.IsNullOrEmpty(path))
        {
            resource.ResourcePackage?.FileWatcher?.RemoveFileHook(path, resource._onResourceChanged);
        }
    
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
    private bool _registered;
    
    private static readonly Dictionary<Guid, FileResource> FileResourcesByAssetId = new();
    
    //private static readonly Dictionary<string, FileResource> FileResources = new();
    //public static readonly IReadOnlyCollection<FileResource> AllFileResources = FileResources.Values;
    private readonly List<IResource> _instantiatedResources = new();
    private static readonly object CollectionLock = new();
}
