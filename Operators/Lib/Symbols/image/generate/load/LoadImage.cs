using Lib.Utils;
using T3.Core.Operator.Interfaces;
using T3.Core.Stats;

namespace Lib.image.generate.load;

[Guid("0b3436db-e283-436e-ba85-2f3a1de76a9d")]
internal sealed class LoadImage : Instance<LoadImage>, IDescriptiveFilename, IStatusProvider, IReleasableGpuResources
{
    [Output(Guid = "E0C4FEDD-5C2F-46C8-B67D-5667435FB037")]
    public readonly Slot<Texture2D> Texture = new();

    public LoadImage()
    {
        _allocationRetry = new GpuAllocationRetry(Texture);
        ReleasableGpuResources.Register(this);

        Texture.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var cached = CacheResources.GetValue(context);
        var previous = cached ? Texture.Value : null;
        if (cached)
            UpdateCached(context);
        else
            UpdateUncached(context);

        if (Texture.Value == null && !_allocationRetry.IsPending && !string.IsNullOrWhiteSpace(Path.Value))
        {
            _status.ReportFailure(this, Path.Value);
            if (previous is { IsDisposed: false })
                Texture.Value = previous;
        }
        else
            _status.Clear(this);

        if (cached && _pruneCache)
            PruneCache(previous);
    }

    private void PruneCache(Texture2D previous)
    {
        _pruneCache = false;
        foreach (var (path, image) in _cache)
        {
            if (path == Path.Value || image.Texture is not { IsDisposed: true })
                continue;

            // Refresh the displayed fallback only if the selected image still failed.
            if (image.Texture == previous && _status.FailedPath != null)
            {
                var fallback = image.Resource.Value;
                if (fallback is { IsAllocated: true })
                {
                    image.Texture = fallback;
                    Texture.Value = fallback;
                    continue;
                }

                // A failed fallback decode can overwrite the selected file's diagnostic.
                this.LogErrorState(_status.Message);
            }

            _cache.Remove(path);
            image.Resource.Dispose();
        }
    }

    private void UpdateUncached(EvaluationContext context)
    {
        if (_textureResource == null)
        {
            DisposeCache();
            _textureResource = ResourceManager.CreateTextureResource(Path);
            _textureResource.AddDependentSlots(Texture);
        }

        var texture = _textureResource.GetValue(context);
        if (texture is { IsAllocated: false } && _allocationRetry.TryBeginAttempt(GpuTextureMemory.GetRequiredBytes(texture)))
        {
            _textureResource.MarkFileAsChanged();
            texture = _textureResource.GetValue(context);
        }

        Texture.Value = texture;
        if (texture is { IsAllocated: false })
            ReportOutOfMemory(Path.Value);
        else
            _allocationRetry.Reset();
    }

    private void UpdateCached(EvaluationContext context)
    {
        if (_textureResource != null)
        {
            _textureResource.Dispose();
            _textureResource = null;
            _allocationRetry.Reset();
        }

        // A reload can dispose the previous image while we wait for GPU memory.
        if (Texture.Value is { IsDisposed: true })
            Texture.Value = null;

        var filePath = Path.GetValue(context);


        // Keep the failed image subscribed for repairs only while selected.
        if (_status.FailedPath is { } failedPath && filePath != failedPath && _cache.Remove(failedPath, out var failed))
            failed.Resource.Dispose();

        if (string.IsNullOrWhiteSpace(filePath))
        {
            _allocationRetry.Reset();
            Texture.Value = null;
            return;
        }

        if (_cache.TryGetValue(filePath, out var cached))
        {
            Show(cached);
            return;
        }

        var isWaitingForMemory = _allocationRetry.IsPending && filePath == _allocationPath;
        if (isWaitingForMemory && !_allocationRetry.TryBeginAttempt(_failedBytes))
            return;

        var bytesOverLimit = GpuTextureMemory.GetBytesOverLimit();
        if (bytesOverLimit > 0)
            ReleaseLeastRecentlyUsed(bytesOverLimit);

        LoadAndCache(filePath);
    }

    private void LoadAndCache(string filePath)
    {
        var resource = ResourceManager.CreateTextureResource(filePath, this);
        resource.Changed += () =>
        {
            _pruneCache = true;
            // Resource<T> disposes the stale texture before raising Changed.
            if (Texture.Value is { IsDisposed: true } || filePath == _status.FailedPath)
                Texture.DirtyFlag.ForceInvalidate();
        };
        var added = new CachedImage(resource);
        _cache[filePath] = added;
        Show(added);
    }

    private void Show(CachedImage image)
    {
        var filePath = Path.Value;
        var texture = image.Resource.Value;
        if (texture is { IsAllocated: false })
        {
            _cache.Remove(filePath);
            _failedBytes = GpuTextureMemory.GetRequiredBytes(texture);
            ReportOutOfMemory(filePath);

            // Freed only after the frames in flight, so the image has to wait for the retry.
            ReleaseLeastRecentlyUsed(_failedBytes);
            image.Resource.Dispose();
            return;
        }

        _allocationRetry.Reset();
        image.LastUse = ++_useCounter;
        image.Texture = texture;
        Texture.Value = image.Texture;
    }

    private void ReportOutOfMemory(string filePath)
    {
        if (!_allocationRetry.IsPending || _allocationPath != filePath)
            _memoryWarning = "Not enough GPU memory to load " + filePath;
        _allocationPath = filePath;
        _allocationRetry.ReportFailure();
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
                if (image.Texture is not { IsDisposed: false } || image.Texture == Texture.Value || (oldest != null && image.LastUse >= oldest.LastUse))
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
                if (image.Texture is { IsDisposed: false } && image.Texture != Texture.Value)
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
        _allocationRetry.Reset();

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
    private string _allocationPath;
    private long _failedBytes;

    public InputSlot<string> SourcePathSlot => Path;

    private Resource<Texture2D> _textureResource;

    IStatusProvider.StatusLevel IStatusProvider.GetStatusLevel() => _allocationRetry.IsPending ? IStatusProvider.StatusLevel.Warning : _status.Level;
    string IStatusProvider.GetStatusMessage() => _allocationRetry.IsPending ? _memoryWarning : _status.Message;

    private string _memoryWarning;
    private FileLoadStatus _status;
}