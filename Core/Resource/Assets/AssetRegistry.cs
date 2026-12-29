#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using T3.Core.Logging;
using T3.Core.Model;
using T3.Core.Operator;
using T3.Core.Operator.Slots;
using T3.Core.Resource.ShaderCompiling;
using T3.Core.Settings;
using T3.Core.Utils;

namespace T3.Core.Resource.Assets;

public static class AssetRegistry
{
    public static bool TryGetAsset(string? address, [NotNullWhen(true)] out Asset? asset)
    {
        if (address != null) 
            return _assetsByAddress.TryGetValue(address, out asset);
        
        asset = null;
        return false;
    }

    public static bool TryResolveAddress(string? address,
                                         IResourceConsumer? consumer,
                                         out string absolutePath,
                                         [NotNullWhen(true)] out IResourcePackage? resourcePackage,
                                         bool isFolder = false,
                                         bool logWarnings = false)
    {
        resourcePackage = null;
        absolutePath = string.Empty;

        if (string.IsNullOrWhiteSpace(address))
            return false;

        // 1. High-performance registry lookup
        if (TryGetAsset(address, out var asset))
        {
            if (asset.FileSystemInfo != null && asset.IsDirectory == isFolder)
            {
                absolutePath = asset.FullPath;
                resourcePackage = null;

                foreach (var c in ResourcePackageManager.SharedResourcePackages)
                {
                    if (c.Id != asset.PackageId) continue;
                    resourcePackage = c;
                    break;
                }

                return resourcePackage != null;
            }
        }

        address.ToForwardSlashesUnsafe();
        var span = address.AsSpan();

        // 2. Fallback for internal editor resources
        if (span.StartsWith("./"))
        {
            absolutePath = Path.GetFullPath(address);
            if (!logWarnings)
                return false;

            if (consumer is Instance instance)
            {
                Log.Warning($"Can't resolve relative asset '{address}'", instance);
            }
            else
                Log.Warning($"Can't relative resolve asset '{address}'");

            return false;
        }

        var projectSeparator = address.IndexOf(PackageSeparator);

        // 3. Legacy windows absolute paths (e.g. C:/...)
        if (projectSeparator == 1)
        {
            absolutePath = address;
            return isFolder
                       ? Directory.Exists(absolutePath)
                       : File.Exists(absolutePath);
        }
        
        // 4. Unix absolute paths (e.g. /home/user/file.png)
        if (address.Length > 0 && address[0] == '/')
        {
            absolutePath = address;
            return isFolder
                       ? Directory.Exists(absolutePath)
                       : File.Exists(absolutePath);
        }
        
        if (projectSeparator == -1)
        {
            if (logWarnings)
                Log.Warning($"Can't resolve asset '{address}'");

            return false;
        }

        // 4. Fallback search through packages
        var packageName = span[..projectSeparator];
        var localPath = span[(projectSeparator + 1)..];

        var packages = consumer?.AvailableResourcePackages ?? ResourcePackageManager.SharedResourcePackages;
        if (packages.Count == 0)
        {
            if (logWarnings)
                Log.Warning($"Can't resolve asset '{address}' (no packages found)");

            return false;
        }

        foreach (var package in packages)
        {
            if (!package.Name.AsSpan().Equals(packageName, StringComparison.Ordinal))
                continue;

            resourcePackage = package;
            absolutePath = $"{package.AssetsFolder}/{localPath}";
            if (isFolder ? Directory.Exists(absolutePath) : File.Exists(absolutePath))
                return true;

            // The path may live below a linked external folder mounted into this package
            if (AssetLinkFolders.TryGetAbsolutePathInMount(package, localPath, out var mountedPath))
            {
                absolutePath = mountedPath;
                return isFolder
                           ? Directory.Exists(absolutePath)
                           : File.Exists(absolutePath);
            }

            return false;
        }

        return false;
    }

    /// <summary>
    /// Resolves an address to an absolute path for <b>writing</b>: the target does not have to exist yet.
    /// Accepts legacy absolute paths and package addresses into packages the consumer can see that are not
    /// read-only (project packages and their linked folders). The caller creates missing directories.
    /// </summary>
    public static bool TryResolveAddressForWriting(string? address,
                                                   IResourceConsumer? consumer,
                                                   out string absolutePath,
                                                   out string failureReason)
    {
        absolutePath = string.Empty;
        failureReason = string.Empty;

        if (string.IsNullOrWhiteSpace(address))
        {
            failureReason = "No file path set";
            return false;
        }

        address.ToForwardSlashesUnsafe();
        var projectSeparator = address.IndexOf(PackageSeparator);

        // Legacy windows absolute paths (e.g. C:/...)
        if (projectSeparator == 1)
        {
            absolutePath = address;
            return true;
        }
        
        // Unix absolute paths (e.g. /home/user/file.png)
        if (address.Length > 0 && address[0] == '/')
        {
            absolutePath = address;
            return true;
        }

        if (projectSeparator == -1)
        {
            failureReason = $"'{address}' is not a package address (expected Project:folder/file.ext)";
            return false;
        }

        var span = address.AsSpan();
        var packageName = span[..projectSeparator];
        var localPath = span[(projectSeparator + 1)..];
        if (localPath.IsEmpty || localPath.EndsWith("/"))
        {
            failureReason = $"'{address}' has no file name";
            return false;
        }

        var packages = consumer?.AvailableResourcePackages ?? ResourcePackageManager.SharedResourcePackages;
        foreach (var package in packages)
        {
            if (!package.Name.AsSpan().Equals(packageName, StringComparison.Ordinal))
                continue;

            if (AssetLinkFolders.TryGetAbsolutePathInMount(package, localPath, out var mountedPath))
            {
                absolutePath = mountedPath;
                return true;
            }

            if (package.IsReadOnly)
            {
                failureReason = $"Package '{package.Name}' is read-only. Write into a project or a linked folder instead.";
                return false;
            }

            absolutePath = $"{package.AssetsFolder}/{localPath}";
            return true;
        }

        failureReason = $"Unknown package '{packageName}' in '{address}'";
        return false;
    }

    public static bool TryToGetAssetFromFilepath(string absolutePath, bool isFolder, [NotNullWhen(true)] out Asset? asset)
    {
        asset = null;
        return TryConvertFilepathToAddress(absolutePath, isFolder, out var address, out var package)
               && _assetsByAddress.TryGetValue(address, out asset);
    }

    /// <summary>
    /// Tries to convert an absolute filepath into a relative package address.
    /// </summary>
    /// <returns>true if path could be matched to a package. </returns>
    internal static bool TryConvertFilepathToAddress(string absolutePath, bool isFolder, 
                                                     [NotNullWhen(true)] out string? relativeAddress, 
                                                     [NotNullWhen(true)] out IResourcePackage? matchingPackage)
    {
        absolutePath.ToForwardSlashesUnsafe();
        foreach (var package in SymbolPackage.AllPackages)
        {
            var folder = package.AssetsFolder;
            if (absolutePath.StartsWith(folder, StringComparison.OrdinalIgnoreCase))
            {
                var dirSuffix = isFolder ? "/" : string.Empty;
                    
                // Trim the folder length AND the following slash if it exists
                var relativePart = absolutePath[folder.Length..].TrimStart('/');
                relativeAddress = $"{package.Name}{PackageSeparator}{relativePart}{dirSuffix}";
                matchingPackage = package;
                return true;
            }
        }

        if (AssetLinkFolders.TryGetMountForAbsolutePath(absolutePath, out var mount, out var mountRelativePart))
        {
            var dirSuffix = isFolder ? "/" : string.Empty;
            var separator = mountRelativePart.Length == 0 ? string.Empty : "/";
            relativeAddress = $"{mount.Package.Name}{PackageSeparator}{mount.VirtualDir}{separator}{mountRelativePart}{dirSuffix}";
            matchingPackage = mount.Package;
            return true;
        }

        relativeAddress = null;
        matchingPackage = null;
        return false;
    }

    public static void RegisterAssetsFromPackage(SymbolPackage package)
    {
        var root = package.AssetsFolder;
        if (!Directory.Exists(root)) return;

        var di = new DirectoryInfo(root);

        RegisterPackageEntry(di, package, isDirectory: true);

        // Register all files
        foreach (var fileInfo in di.EnumerateFiles("*.*", SearchOption.AllDirectories))
        {
            if (FileLocations.IgnoredFiles.Contains(fileInfo.Name))
                continue;

            // Link marker files define virtual folders and are mounted below, not listed as assets
            if (AssetLinkFolders.HasLinkExtension(fileInfo.Name))
                continue;

            var asset = RegisterPackageEntry(fileInfo, package, false);

            // Collect all possible addresses for this filename
            var list = _assetsMatchingFilenames.GetOrAdd(fileInfo.Name, _ => []);
            lock (list)
            {
                if (!list.Contains(asset)) list.Add(asset);
            }
        }

        // Register all directories
        foreach (var dirInfo in di.EnumerateDirectories("*", SearchOption.AllDirectories))
        {
            if (FileLocations.IgnoredFiles.Contains(dirInfo.Name))
                continue;

            RegisterPackageEntry(new FileInfo(dirInfo.FullName), package, true);
        }

        AssetLinkFolders.MountAllForPackage(package);
    }

    public static Asset RegisterPackageEntry(FileSystemInfo info, IResourcePackage package, bool isDirectory)
    {
        info.Refresh();

        // If the info is the root itself, relative path is empty string
        var relativePath = Path.GetRelativePath(package.AssetsFolder, info.FullName).Replace("\\", "/");

        var isPackageFolder = relativePath == "."; 
        if (isPackageFolder) 
            relativePath = string.Empty;

        var dirSuffix = (isDirectory && !isPackageFolder) ? "/" : string.Empty; 
        
        var address = $"{package.Name}{PackageSeparator}{relativePath}{dirSuffix}";

        // Pre-calculate path parts
        var parts = relativePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var pathParts = new List<string>(parts.Length + 1) { package.Name };

        // Logic for folder structure
        var partCount = isDirectory ? parts.Length : parts.Length - 1;
        for (var i = 0; i < partCount; i++)
        {
            pathParts.Add(parts[i]);
        }

        AssetType.TryGetForFilePath(info.Name, out var assetType, out var extensionId);

        var asset = new Asset(address)
                        {
                            PackageId = package.Id,
                            FileSystemInfo = info,
                            AssetType = assetType,
                            IsDirectory = isDirectory,
                            FullPath = info.FullName.ToForwardSlashes(),
                            PathParts = pathParts.ToArray(),
                            ExtensionId = extensionId,
                            Package = package,
                        };

        _assetsByAddress[address] = asset;
        return asset;
    }

    /// <summary>
    /// Registers a file or folder below a linked external folder under its virtual package address
    /// (e.g. <c>Project:Footage/clip.mp4</c>) while <see cref="Asset.FullPath"/> keeps pointing at
    /// the real external location.
    /// </summary>
    internal static Asset RegisterLinkedEntry(FileSystemInfo info, AssetLinkFolder mount, string virtualRelativePath, bool isDirectory, bool isMountRoot = false)
    {
        var package = mount.Package;
        var dirSuffix = isDirectory ? "/" : string.Empty;
        var address = $"{package.Name}{PackageSeparator}{virtualRelativePath}{dirSuffix}";

        var parts = virtualRelativePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var pathParts = new List<string>(parts.Length + 1) { package.Name };
        var partCount = isDirectory ? parts.Length : parts.Length - 1;
        for (var i = 0; i < partCount; i++)
        {
            pathParts.Add(parts[i]);
        }

        AssetType.TryGetForFilePath(info.Name, out var assetType, out var extensionId);

        var asset = new Asset(address)
                        {
                            PackageId = package.Id,
                            FileSystemInfo = info,
                            AssetType = assetType,
                            IsDirectory = isDirectory,
                            FullPath = info.FullName.ToForwardSlashes(),
                            PathParts = pathParts.ToArray(),
                            ExtensionId = extensionId,
                            Package = package,
                            FolderLinkMountId = mount.Id,
                            IsLinkMountRoot = isMountRoot,
                            LinkTargetMissing = isMountRoot && !mount.IsResolved,
                        };

        _assetsByAddress[address] = asset;

        if (!isDirectory)
        {
            var list = _assetsMatchingFilenames.GetOrAdd(info.Name, _ => []);
            lock (list)
            {
                if (!list.Contains(asset)) list.Add(asset);
            }
        }

        return asset;
    }

    /// <summary>
    /// Registers a file that was just written into a package's asset tree. Files below one of the
    /// package's linked folders need their virtual mount address, since their real path is external.
    /// </summary>
    public static Asset RegisterNewFile(FileInfo fileInfo, IResourcePackage package)
    {
        if (AssetLinkFolders.TryGetMountForAbsolutePath(fileInfo.FullName.ToForwardSlashes(), out var mount, out var relativePart)
            && relativePart.Length > 0)
        {
            return RegisterLinkedEntry(fileInfo, mount, $"{mount.VirtualDir}/{relativePart}", isDirectory: false);
        }

        return RegisterPackageEntry(fileInfo, package, isDirectory: false);
    }

    /// <summary>
    /// Drops all assets of a link mount from the registry. Operator references are kept:
    /// <see cref="Asset.Id"/> derives from the address, so a remount under the same address
    /// re-binds them automatically.
    /// </summary>
    internal static void RemoveAssetsForLinkMount(Guid mountId)
    {
        foreach (var asset in _assetsByAddress.Values)
        {
            if (asset.FolderLinkMountId != mountId)
                continue;

            _assetsByAddress.TryRemove(asset.Address, out _);

            if (asset.IsDirectory || asset.FileSystemInfo == null)
                continue;

            if (_assetsMatchingFilenames.TryGetValue(asset.FileSystemInfo.Name, out var list))
            {
                lock (list)
                {
                    list.Remove(asset);
                }
            }
        }
    }

    // Registry addresses ignore case, but physical paths may refer to different files.
    internal static StringComparison PathComparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    public static Asset GetOrRegisterExternalFileAsset(string absolutePath)
    {
        // 1. Normalize the path to ensure consistent IDs
        absolutePath.ToForwardSlashesUnsafe();
    
        // 2. If it's already registered (e.g. by another address), return the existing one
        if (TryToGetAssetFromFilepath(absolutePath, false, out var existingAsset))
        {
            return existingAsset;
        }
        
        // 3. Create a new Ad-hoc Asset
        // For external files, the Address IS the absolute path
        var asset = new Asset(absolutePath)
                        {
                            PackageId = ExternalAssetsPackage.Id, // Use Empty if no package owns it
                            FileSystemInfo = new FileInfo(absolutePath),
                            FullPath = absolutePath,
                            IsDirectory = false,
                            Package = ExternalAssetsPackage,
                        };

        // 4. Determine AssetType for the UI/Compiler
        AssetType.TryGetForFilePath(asset.FileSystemInfo.Name, out asset.AssetType, out asset.ExtensionId);

        // 5. Register in the lookup dictionary
        _assetsByAddress[absolutePath] = asset;
    
        // Also add to filename lookup for quick searches
        var list = _assetsMatchingFilenames.GetOrAdd(asset.FileSystemInfo.Name, _ => []);
        lock (list)
        {
            if (!list.Contains(asset)) list.Add(asset);
        }

        return asset;
    }

    
    
    internal static void UnregisterPackage(Guid packageId)
    {
        AssetLinkFolders.RemoveMountsForPackage(packageId);

        var addressesToRemove = _assetsByAddress.Values
                                                .Where(a => a.PackageId == packageId)
                                                .ToList();

        foreach (var asset in addressesToRemove)
        {
            _assetsByAddress.TryRemove(asset.Address, out _);
            ReferencesForAssetId.Remove(asset.Id, out _);
        }
    }

    /// <summary>
    /// This will try to first create a localUrl, then a packageUrl,
    /// and finally fall back to an absolute path.
    ///
    /// This method is useful to test if path would be valid before before dropping and external file
    /// into the editor the asset is being registered...
    /// </summary>
    public static bool TryConstructAddressFromFilePath(string absolutePath,
                                                       Instance composition,
                                                       [NotNullWhen(true)] out string? address,
                                                       [NotNullWhen(true)] out IResourcePackage? package)
    {
        address = null;
        package = null;
        if (string.IsNullOrWhiteSpace(absolutePath)) return false;

        var normalizedPath = absolutePath.Replace("\\", "/");

        var localPackage = composition.Symbol.SymbolPackage;

        // Disable localUris for now
        var localRoot = localPackage.AssetsFolder.TrimEnd('/') + "/";
        if (normalizedPath.StartsWith(localRoot, StringComparison.OrdinalIgnoreCase))
        {
            // Dropping the root folder gives us the local relative path
            address = localPackage.Name + ":" + normalizedPath[localRoot.Length..];
            package = localPackage;
            return true;
        }

        // 3. Check other packages
        foreach (var p in composition.AvailableResourcePackages)
        {
            if (p == localPackage) continue;

            var packageRoot = p.AssetsFolder.TrimEnd('/') + "/";
            if (normalizedPath.StartsWith(packageRoot, StringComparison.OrdinalIgnoreCase))
            {
                address = $"{p.Name}:{normalizedPath[packageRoot.Length..]}";
                package = p;
                return true;
            }
        }

        // 4. Fallback to Absolute
        address = normalizedPath;
        return false;
    }

    /// <summary>
    /// Re-registers a file or folder after it moved on disk, possibly into another package, and rewrites every
    /// input of a loaded symbol whose value is the old address; for a folder, everything below it too. Inputs are
    /// found by scanning the symbols, not through <see cref="ReferencesForAssetId"/>, which only knows the paths
    /// of startup and goes stale when paths are edited. Raises <see cref="SymbolReferencesRewritten"/> for each
    /// symbol whose inputs changed. A move that was already applied (the file watcher reports moves the editor
    /// made itself) is ignored.
    /// </summary>
    public static Asset? UpdateMovedAsset(string oldPath, string newPath)
    {
        var isDir = IsDirectoryMove(oldPath, newPath);

        if (!TryConvertFilepathToAddress(new string(oldPath), isDir, out var oldAddress, out _)
            || !_assetsByAddress.TryGetValue(oldAddress, out var oldAsset))
        {
            if (TryToGetAssetFromFilepath(new string(newPath), isDir, out var alreadyMoved))
                return alreadyMoved;

            Log.Warning($"Can't resolve moved asset {oldPath}");
            return null;
        }

        if (!TryConvertFilepathToAddress(new string(newPath), isDir, out _, out var targetPackage))
        {
            Log.Warning($"{newPath} is not inside a package's assets folder");
            return null;
        }

        var movedAssets = new Dictionary<string, Asset>(_assetsByAddress.Comparer);
        var newAsset = MoveRegisteredAsset(oldAsset, oldAddress, newPath, isDir, targetPackage, movedAssets);

        if (isDir)
        {
            var oldFolderPrefix = oldPath.ToForwardSlashes().TrimEnd('/') + "/";
            var containedAssets = new List<Asset>();
            foreach (var asset in _assetsByAddress.Values)
            {
                if (asset.FullPath.StartsWith(oldFolderPrefix, PathComparison))
                    containedAssets.Add(asset);
            }

            var newFolderPrefix = newPath.ToForwardSlashes().TrimEnd('/') + "/";
            foreach (var asset in containedAssets)
            {
                var movedPath = newFolderPrefix + asset.FullPath[oldFolderPrefix.Length..];
                MoveRegisteredAsset(asset, asset.Address, movedPath, asset.IsDirectory, targetPackage, movedAssets);
            }
        }

        ResourceFileWatcher.FileStateChangeCounter++;

        var rewrittenSymbolIds = new HashSet<Guid>();
        RewriteMovedAddresses(movedAssets, rewrittenSymbolIds, oldAsset.Package.AssetsFolder);
        foreach (var symbolId in rewrittenSymbolIds)
        {
            SymbolReferencesRewritten?.Invoke(symbolId);
        }

        return newAsset;
    }

    /// <summary>
    /// Raised with the id of a symbol whose input values were rewritten because an asset moved, so the editor can
    /// mark it for saving.
    /// </summary>
    public static event Action<Guid>? SymbolReferencesRewritten;

    internal static bool IsDirectoryMove(string oldPath, string newPath)
    {
        // A second rename can remove the destination before the watcher dispatches the first.
        if (File.Exists(newPath))
            return false;

        oldPath = oldPath.ToForwardSlashes();
        return Directory.Exists(newPath) || (TryToGetAssetFromFilepath(oldPath, true, out var folder) && folder.FullPath.Equals(oldPath, PathComparison));
    }

    private static Asset MoveRegisteredAsset(Asset oldAsset, string oldAddress, string newPath, bool isDir, IResourcePackage targetPackage,
                                             Dictionary<string, Asset> movedAssets)
    {
        // The case-insensitive registry may have returned a different sibling.
        if (oldAsset.Address.Equals(oldAddress, PathComparison))
        {
            _assetsByAddress.TryRemove(oldAddress, out _);
            ReferencesForAssetId.Remove(oldAsset.Id);
        }

        // Paths below a linked folder need their virtual mount address
        FileSystemInfo info = isDir ? new DirectoryInfo(newPath) : new FileInfo(newPath);
        var newAsset = AssetLinkFolders.TryGetMountForAbsolutePath(newPath.ToForwardSlashes(), out var mount, out var mountRelativePart)
                           ? RegisterLinkedEntry(info, mount, $"{mount.VirtualDir}/{mountRelativePart}", isDir)
                           : RegisterPackageEntry(info, targetPackage, isDir);

        movedAssets[oldAddress] = newAsset;
        return newAsset;
    }

    private static void RewriteMovedAddresses(Dictionary<string, Asset> movedAssets, HashSet<Guid> rewrittenSymbolIds, string sourceRoot)
    {
        foreach (var package in SymbolPackage.AllPackages)
        {
            foreach (var symbol in package.Symbols.Values)
            {
                foreach (var inputDefinition in symbol.InputDefinitions)
                {
                    if (inputDefinition.DefaultValue is not InputValue<string> defaultValue
                        || !TryGetMovedAddress(movedAssets, sourceRoot, defaultValue.Value, out var newAsset, out var newAddress))
                        continue;

                    defaultValue.Value = newAddress;
                    AddAssetReference(newAsset, symbol.Id, Guid.Empty, inputDefinition.Id);
                    InvalidateMovedInput(symbol.InstancesOfSelf, inputDefinition.Id, isDefault: true);
                    rewrittenSymbolIds.Add(symbol.Id);
                }

                foreach (var child in symbol.Children.Values)
                {
                    foreach (var input in child.Inputs.Values)
                    {
                        if (input.IsDefault
                            || input.Value is not InputValue<string> stringValue
                            || !TryGetMovedAddress(movedAssets, sourceRoot, stringValue.Value, out var newAsset, out var newAddress))
                            continue;

                        stringValue.Value = newAddress;
                        AddAssetReference(newAsset, symbol.Id, child.Id, input.Id);
                        InvalidateMovedInput(child.Instances, input.Id, isDefault: false);
                        rewrittenSymbolIds.Add(symbol.Id);
                    }
                }
            }
        }
    }

    private static void InvalidateMovedInput(IEnumerable<Instance> instances, Guid inputId, bool isDefault)
    {
        // A watcher can rewrite the path after the graph already visited this input this tick.
        foreach (var instance in instances)
        foreach (var slot in instance.Inputs)
        {
            if (slot.Id == inputId && slot.Input.IsDefault == isDefault)
                slot.DirtyFlag.ForceInvalidate();
        }
    }

    /** Folder inputs may omit the trailing slash the registry uses for folders; the rewritten value keeps that style. */
    private static bool TryGetMovedAddress(Dictionary<string, Asset> movedAssets, string sourceRoot, string? address,
                                           [NotNullWhen(true)] out Asset? newAsset, [NotNullWhen(true)] out string? newAddress)
    {
        newAddress = null;
        newAsset = null;
        if (string.IsNullOrEmpty(address))
            return false;

        address = address.ToForwardSlashes();
        var lookup = movedAssets.GetAlternateLookup<ReadOnlySpan<char>>();
        if (!lookup.TryGetValue(address, out var original, out newAsset)
            && (address.EndsWith('/') || !lookup.TryGetValue(address + "/", out original, out newAsset)))
            return false;

        // An alias follows the move unless its spelling still names a distinct sibling on disk.
        var pathStart = address.IndexOf(PackageSeparator) + 1;
        var relativePath = address.AsSpan(pathStart);
        if (!OperatingSystem.IsWindows() && !original.AsSpan(pathStart, relativePath.Length).SequenceEqual(relativePath)
            && Path.Exists(Path.Join(sourceRoot, relativePath)))
            return false;

        newAddress = original.Length == address.Length ? newAsset.Address : newAsset.Address.TrimEnd('/');
        return true;
    }

    public static void UnregisterAbsoluteFilePath(string absolutePath, SymbolPackage package)
    {
        // Convert the absolute disk path back to our conformed "Alias:Path"
        var root = package.AssetsFolder;
        if (!absolutePath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            return;

        var relativePath = Path.GetRelativePath(root, absolutePath).Replace("\\", "/");
        if (relativePath.Equals(".", StringComparison.Ordinal))
            relativePath = string.Empty;

        var address = $"{package.Name}{PackageSeparator}{relativePath}";

        var wasDirectory = false;
        if (_assetsByAddress.TryRemove(address, out var asset))
        {
            Log.Debug($"Removed {address} from registry.");
        }
        else if (_assetsByAddress.TryRemove(address + "/", out asset))
        {
            Log.Debug($"Removed {address}/ from registry.");
            wasDirectory = true;
        }

        if (!wasDirectory)
        {
            var lastSlash = relativePath.LastIndexOf('/');
            var filename = lastSlash == -1
                               ? relativePath
                               : relativePath[lastSlash..];

            if (_assetsMatchingFilenames.TryRemove(filename, out _))
            {
                Log.Debug($"Removed {address} from file matches.");
            }
        }

        if (asset != null && ReferencesForAssetId.Remove(asset.Id))
        {
            Log.Debug($"Removed {address} from file matches.");
        }
    }

    public static void RemoveObsoleteAsset(Asset? asset)
    {
        if (asset == null)
            return;
        
        Log.Debug("Remove obsolete asset definition " + asset);
        
        _assetsByAddress.Remove(asset.Address, out _);
        if (!asset.IsDirectory && asset.TryGetFileName(out var filename))
        {
            _assetsMatchingFilenames.TryRemove(filename.ToString(), out _);
        }

        ReferencesForAssetId.Remove(asset.Id);
        ResourceFileWatcher.FileStateChangeCounter++;
    }
    

    public static void AddAssetReference(Asset asset, Guid symbolId, Guid symbolChildId, Guid stringUiId)
    {
        if (!ReferencesForAssetId.TryGetValue(asset.Id, out var list))
        {
            list = [];
            ReferencesForAssetId[asset.Id] = list;
        }

        foreach (var reference in list)
        {
            var alreadyExists = reference.SymbolId == symbolId
                    && reference.SymbolChildId == symbolChildId
                    && reference.InputId == stringUiId;
            
            if (alreadyExists)
                return;
        }

        list.Add(new AssetReference
                     {
                         Asset = asset,
                         SymbolId = symbolId,
                         SymbolChildId = symbolChildId,
                         InputId = stringUiId
                     });
    }

    public static bool TryGetAssetsForFilename(string filename, [NotNullWhen(true)] out List<Asset>? matches)
        => _assetsMatchingFilenames.TryGetValue(filename, out matches);

    public const char PathSeparator = '/';
    public const char PackageSeparator = ':';

    public static readonly Dictionary<Guid, List<AssetReference>> ReferencesForAssetId = new(512);
    public static ICollection<Asset> AllAssets => _assetsByAddress.Values;

    private static readonly ConcurrentDictionary<string, Asset> _assetsByAddress = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, List<Asset>> _assetsMatchingFilenames = new(StringComparer.OrdinalIgnoreCase);

    public static readonly ExternalAssetsPackage ExternalAssetsPackage = new();
}

public sealed class ExternalAssetsPackage : IResourcePackage
{
    public string DisplayName => "ExternalFiles";
    public string Name => "ExternalFiles";
    public Guid Id { get; } = new Guid("00000000-e283-436e-ba85-2f3a1de76a9d");
    public string AssetsFolder => ".";
    public string Folder => ".";
    public string? RootNamespace => string.Empty;
    public ResourceFileWatcher? FileWatcher => null;
    public bool IsReadOnly => true;
    public IReadOnlyCollection<DependencyCounter> Dependencies  => [];
}