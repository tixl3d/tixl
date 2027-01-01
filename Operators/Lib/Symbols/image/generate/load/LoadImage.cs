using Lib.Utils;
using T3.Core.Operator.Interfaces;

namespace Lib.image.generate.load;

[Guid("0b3436db-e283-436e-ba85-2f3a1de76a9d")]
internal sealed class LoadImage : Instance<LoadImage>, IDescriptiveFilename, IStatusProvider, IReleasableGpuResources
{
    [Output(Guid = "E0C4FEDD-5C2F-46C8-B67D-5667435FB037")]
    public readonly Slot<Texture2D> Texture = new();

    public LoadImage()
    {
        _textureResource = ResourceManager.CreateTextureResource(Path);
        _textureResource.AddDependentSlots(Texture);
        _allocationRetry = new GpuAllocationRetry(Texture);
        ReleasableGpuResources.Register(this);

        Texture.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        if (CacheResources.GetValue(context))
        {
            UpdateCached(context);
        }
        else
        {
            UpdateUncached(context);
        }
    }

    private void UpdateUncached(EvaluationContext context)
    {
        DisposeCache();

        var texture = _textureResource.GetValue(context);
        if (texture is { IsAllocated: false } && _allocationRetry.TryBeginAttempt(GpuTextureMemory.GetRequiredBytes(texture)))
        {
            _textureResource.MarkFileAsChanged();
            texture = _textureResource.GetValue(context);
        }

        Texture.Value = texture;
        Texture.DirtyFlag.Clear();

        if (texture == null)
        {
            _allocationRetry.Reset();
            _lastErrorMessage = "Failed to load texture: " + Path.Value;

            if (!string.IsNullOrEmpty(Path.Value))
                Log.Warning(_lastErrorMessage, this);

            return;
        }

        if (!texture.IsAllocated)
        {
            ReportOutOfMemory(Path.Value);
            return;
        }

        _allocationRetry.Reset();
        _lastErrorMessage = string.Empty;
        GenerateMips(texture, Path.Value);
    }

    private void UpdateCached(EvaluationContext context)
    {
        // A reload can dispose the previous image while we wait for GPU memory.
        if (Texture.Value is { IsDisposed: true })
            Texture.Value = null;

        var filePath = Path.GetValue(context);

        // A rename can leave a disposed texture and its watcher under the old path.
        if (_pruneCache)
        {
            _pruneCache = false;
            foreach (var (path, image) in _cache)
            {
                if (path != filePath && image.Texture is { IsDisposed: true })
                {
                    _cache.Remove(path);
                    image.Resource.Dispose();
                }
            }
        }

        if (string.IsNullOrEmpty(filePath))
        {
            _allocationRetry.Reset();
            Texture.Value = null;
            _lastErrorMessage = "Failed to load texture: no path";
            return;
        }

        if (_cache.TryGetValue(filePath, out var cached))
        {
            // Reloads here if the file has changed on disk.
            var cachedTexture = cached.Resource.Value;
            if (cachedTexture is { IsAllocated: true })
            {
                cached.Texture = cachedTexture;
                Show(cached);
                return;
            }

            _cache.Remove(filePath);
            cached.Resource.Dispose();
        }

        var isWaitingForMemory = _allocationRetry.IsPending && filePath == _failedPath;
        if (isWaitingForMemory && !_allocationRetry.TryBeginAttempt(_failedBytes))
            return;

        var bytesOverLimit = GpuTextureMemory.GetBytesOverLimit();
        if (bytesOverLimit > 0)
            ReleaseLeastRecentlyUsed(bytesOverLimit);

        var resource = ResourceManager.CreateTextureResource(filePath, this);
        resource.Changed += OnCachedImageChanged;
        var texture = resource.Value;
        if (texture is { IsAllocated: true })
        {
            var added = new CachedImage(resource) { Texture = texture };
            _cache[filePath] = added;
            GenerateMips(texture, filePath);
            Show(added);
            return;
        }

        if (texture == null)
        {
            _allocationRetry.Reset();
            _lastErrorMessage = "Failed to load texture: " + filePath;
        }
        else
        {
            _failedPath = filePath;
            _failedBytes = GpuTextureMemory.GetRequiredBytes(texture);
            ReportOutOfMemory(filePath);

            // Freed only after the frames in flight, so the image has to wait for the retry.
            ReleaseLeastRecentlyUsed(_failedBytes);
        }

        resource.Dispose();
    }

    private void OnCachedImageChanged()
    {
        _pruneCache = true;
        // Resource<T> disposes the stale texture before raising Changed.
        if (Texture.Value is { IsDisposed: true })
            Texture.DirtyFlag.ForceInvalidate();
    }

    private void Show(CachedImage image)
    {
        _allocationRetry.Reset();
        _lastErrorMessage = string.Empty;
        image.LastUse = ++_useCounter;
        Texture.Value = image.Texture;
    }

    private void ReportOutOfMemory(string filePath)
    {
        _lastErrorMessage = "Not enough GPU memory to load " + filePath;
        _allocationRetry.ReportFailure();
    }

    private void GenerateMips(Texture2D texture, string filePath)
    {
        var srv = SrvManager.GetSrvForTexture(texture);
        if (srv == null || srv.IsDisposed)
            return;

        try
        {
            ResourceManager.Device.ImmediateContext.GenerateMips(srv);
        }
        catch (Exception exception)
        {
            Log.Error($"Failed to generate mipmaps for texture {filePath}:" + exception);
        }
    }

    /// <summary>Keeps the image that is currently shown. Returns false if there was nothing else.</summary>
    private bool ReleaseLeastRecentlyUsed(long bytesWanted)
    {
        var releasedBytes = 0L;
        while (releasedBytes < bytesWanted)
        {
            string oldestPath = null;
            CachedImage oldest = null;
            foreach (var (path, image) in _cache)
            {
                if (image.Texture == Texture.Value || (oldest != null && image.LastUse >= oldest.LastUse))
                    continue;

                oldestPath = path;
                oldest = image;
            }

            if (oldest == null)
                break;

            releasedBytes += GpuTextureMemory.GetAllocatedBytes(oldest.Texture);
            _cache.Remove(oldestPath);
            oldest.Resource.Dispose();
        }

        return releasedBytes > 0;
    }

    /// <summary>The shown image isn't counted: reloading it from disk would stall the frame that needs it again.</summary>
    public long ReleasableBytes
    {
        get
        {
            var bytes = 0L;
            foreach (var image in _cache.Values)
            {
                if (image.Texture != Texture.Value)
                    bytes += GpuTextureMemory.GetAllocatedBytes(image.Texture);
            }

            return bytes;
        }
    }

    public bool TryReleaseGpuResources() => ReleaseLeastRecentlyUsed(long.MaxValue);

    protected override void Dispose(bool isDisposing)
    {
        if (!isDisposing)
            return;

        ReleasableGpuResources.Unregister(this);
        DisposeCache();
    }

    private void DisposeCache()
    {
        if (_cache.Count == 0)
            return;

        foreach (var image in _cache.Values)
        {
            image.Resource.Dispose();
        }

        _cache.Clear();
    }

    private sealed class CachedImage(Resource<Texture2D> resource)
    {
        public readonly Resource<Texture2D> Resource = resource;
        public Texture2D Texture;
        public long LastUse;
    }

    [Input(Guid = "76CC3811-4AE0-48B2-A119-890DB5A4EEB2")]
    public readonly InputSlot<string> Path = new();


    [Input(Guid = "96044C6C-D005-4D61-B605-7A6896E98CB6")]
    public readonly InputSlot<bool> CacheResources = new();
    
    
    private readonly Dictionary<string, CachedImage> _cache = new();
    private long _useCounter;
    private bool _pruneCache;

    private readonly GpuAllocationRetry _allocationRetry;
    private string _failedPath;
    private long _failedBytes;
    
    public InputSlot<string> SourcePathSlot => Path;

    private readonly Resource<Texture2D> _textureResource;

    IStatusProvider.StatusLevel IStatusProvider.GetStatusLevel() =>
        string.IsNullOrEmpty(_lastErrorMessage) 
            ? IStatusProvider.StatusLevel.Success 
            : IStatusProvider.StatusLevel.Warning;

    string IStatusProvider.GetStatusMessage() => _lastErrorMessage;

    private string _lastErrorMessage = string.Empty;
}