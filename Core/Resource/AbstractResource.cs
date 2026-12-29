#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using T3.Core.Logging;
using T3.Core.Operator;
using T3.Core.Operator.Slots;
using T3.Core.Resource.Assets;
using T3.Core.Stats;
using T3.Core.Utils;

namespace T3.Core.Resource;

internal interface IResource
{
    public IResourcePackage? OwningPackage { get; }
}
    
public sealed class Resource<T> : IDisposable, IResource
{
    IResourcePackage? IResource.OwningPackage => _owner?.Package;
        
    #region Constructors
    public Resource(InputSlot<string> slot, 
                    TryGenerate<T> tryGenerate,
                    bool allowDisposal = true, 
                    EqualityComparer<T?>? comparer = null)
        : this(slot.Value, slot.Parent, tryGenerate, allowDisposal, comparer)
    {
        _slot = slot;
        _slotPath = slot.Value;
    }

    internal Resource(string? address, IResourceConsumer? owner, TryGenerate<T> tryGenerate, 
                      bool allowDisposal = true, EqualityComparer<T?>? equalityComparer = null)
    {
        ArgumentNullException.ThrowIfNull(tryGenerate, nameof(tryGenerate));

        _tryGenerate = tryGenerate;
        _equalityComparer = equalityComparer ?? EqualityComparer<T?>.Default;
        _owner = owner;
        _allowDisposal = allowDisposal;

        _onFileChanged = OnFileUpdate;
        _valueFactory = ValueFactory;
        _onDispose = OnOwnerDisposed;

        if (owner != null)
            owner.Disposing += _onDispose;

        SetAddress(address?.ToForwardSlashes());
        _lazyValue = new Lazy<T?>(_valueFactory, ThreadSafetyMode);
    }
    #endregion
    public bool IsDisposed => _isDisposed;

    /// <summary>On reevaluation, check external and linked files that have no package change hook.</summary>
    public bool CheckUnwatchedFilesOnUpdate { get; init; }

    public T? Value
    {
        get
        {
            #if DEBUG
                if (_slot is not null && !_hasWarned)
                {
                    Log.Warning($"[{_owner}] It is recommended to use {nameof(GetValue)} instead of the Value property when using a slot." +
                                $" This is because the Value property will not update the slot value when the file is moved. " +
                                $"Slot: {_slot}", _owner!);
                    _hasWarned = true;
                }
            #endif

            ObjectDisposedException.ThrowIf(_isDisposed, this);

            return GetCachedValue();
        }
    }

    public T? GetValue(EvaluationContext context)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        if (_slot == null)
            return GetCachedValue();

        // SetTypedInputValue can replace the slot value before we evaluate it.
        var newAddress = _slot.IsDirty ? _slot.GetValue(context) : _slot.Value;
        if (newAddress == _slotPath)
            return GetCachedValue();

        _slotPath = newAddress;
        newAddress = newAddress?.ToForwardSlashes();
        if (newAddress == _userPath)
            return GetCachedValue();

        SetAddress(newAddress);
        MarkFileAsChanged();

        return _lazyValue.Value;
    }

    private T? GetCachedValue()
    {
        if (CheckUnwatchedFilesOnUpdate)
            CheckForFileChanges();

        if (_retryReadAtMs != 0 && Environment.TickCount64 >= _retryReadAtMs)
            MarkFileAsChanged();

        return _lazyValue.Value;
    }

    /// <summary>Invalidate a cached result if a missing file appeared or an unwatched file changed.</summary>
    public void CheckForFileChanges()
    {
        if (!_lazyValue.IsValueCreated || _isDisposed)
            return;

        var changed = _fileResource == null
                          ? FileResource.CanRetryMissingFile(_userPath)
                          : (_fileResource.Asset.FolderLinkMountId != Guid.Empty || _fileResource.ResourcePackage == AssetRegistry.ExternalAssetsPackage)
                            && GetFileStamp(_fileResource.FileInfo) != _fileStamp;
        if (changed)
            MarkFileAsChanged();
    }

    private static (DateTime, long) GetFileStamp(FileInfo? file) => file is { Exists: true } ? (file.LastWriteTimeUtc, file.Length) : default;

    public bool TryGetValue(EvaluationContext context, [NotNullWhen(true)] out T? value)
    {
        value = GetValue(context);
        return !_equalityComparer.Equals(value, default);
    }

    public void AddDependentSlots(ISlot outputSlot)
    {
        if (outputSlot is IInputSlot)
        {
            throw new InvalidOperationException("Cannot add an input slot as a dependent slot - only outputs are permitted.");
        }

        _dependentSlots.Add(outputSlot);
    }

    public void AddDependentSlots(params ISlot[] slots)
    {
        foreach (var slot in slots)
        {
            AddDependentSlots(slot);
        }
    }

    #region File Handling
    public void MarkFileAsChanged()
    {
        _retryReadAtMs = 0;
        ResetLazyValue();

        // Watcher callbacks run outside the graph invalidation pass.
        foreach (var slot in _dependentSlots)
            slot.DirtyFlag.ForceInvalidate();

        Changed?.Invoke();
        return;

        void ResetLazyValue()
        {
            if (!_lazyValue.IsValueCreated)
                return;

            DisposeValue();
            _lazyValue = new Lazy<T?>(_valueFactory, ThreadSafetyMode);
        }
    }

    /// <summary>
    /// Replaces the current file path with a new one and ensures we have a FileResource if possible
    /// </summary>
    /// <param name="newAddress">Path to replace the current value of <see cref="_userPath"/></param>
    /// <returns>True if we have a file resource</returns>
    private bool SetAddress(string? newAddress)
    {
        ReleaseFileResource();
        _userPath = newAddress;

        if (!FileResource.TryGetFileResource(newAddress, _owner, out _fileResource))
            return false;

        _fileResource.Claim(this);
        _fileResource.FileChanged += _onFileChanged;
        return true;
    }

    private void ReleaseFileResource()
    {
        if (_fileResource == null) return;

        _fileResource.FileChanged -= _onFileChanged;
        _fileResource.Release(this);
        _fileResource = null;
    }

    private void OnFileUpdate(object? sender, WatcherChangeTypes changeTypes)
    {
        if (_fileResource is { IsRegistered: false })
            ReleaseFileResource();

        // AssetRegistry rewrites moved inputs before the watcher dispatches this callback.
        if (changeTypes.WasMoved() && _slot is { HasInputConnections: false })
            _slot.DirtyFlag.ForceInvalidate();

        MarkFileAsChanged();
    }
    #endregion

    #region Value Evaluation
    private T? ValueFactory()
    {
        string? failureReason;
        bool success;
        T? newValue;
        var hasFileResource = _fileResource != null || SetAddress(_userPath);

        var fileInfo = _fileResource?.FileInfo;
        _fileStamp = GetFileStamp(fileInfo);
        if (hasFileResource && _fileResource != null && fileInfo is { Exists: true })
        {
            try
            {
                // get current value without creating it if it hasn't been created yet
                var currentValue = _lazyValue.IsValueCreated ? _lazyValue.Value : default;
                success = _tryGenerate.Invoke(_fileResource, currentValue, out newValue, out failureReason);
            }
            catch (Exception e)
            {
                // A lock can clear without a file change. Exclude subclasses like EndOfStreamException (truncated data).
                if (e.GetType() == typeof(IOException))
                    _retryReadAtMs = Environment.TickCount64 + ReadRetryDelayMs;

                failureReason = e.Message;
                success = false;
                newValue = default;
            }
        }
        else
        {
            success = false;
            failureReason = "File not found";
            newValue = default;
        }

        if (success || _fileResource == null)
            return newValue;

        var reason = failureReason ?? "Failed";
        var errorLog = $"{reason} '{_userPath}' '{_fileResource.AbsolutePath}' for {typeof(T).Name}";

        if (_owner != null)
        {
            if (_owner is Instance instance)
            {
                instance.LogErrorState(errorLog);
            }
            else
            {
                Log.Error(errorLog, _owner);
            }
        }
        else
        {
            Log.Error(errorLog);
        }

        return newValue;
    }
    #endregion

    #region Value Disposal

    private void OnOwnerDisposed(IResourceConsumer owner)
    {
        if(owner != _owner)
            throw new Exception($"Owner mismatch: {owner} != {_owner}");
        Dispose();
    }
    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;

        ReleaseFileResource();

        if (DisposeValue())
            Changed?.Invoke();

        if (_owner != null)
            _owner.Disposing -= _onDispose;

        Changed = null;
    }

    /// <summary>
    /// Returns true if item was disposed and changed
    /// </summary>
    /// <returns></returns>
    private bool DisposeValue()
    {
        if (!_allowDisposal || !IsDisposableType)
            return false;

        if (_lazyValue is not { IsValueCreated: true })
            return false;

        var value = _lazyValue.Value;
        if (_equalityComparer.Equals(value, default))
            return false;

        ((IDisposable)value!).Dispose();
        return true;
    }
    #endregion

    // type handling
    private static readonly bool IsDisposableType = typeof(IDisposable).IsAssignableFrom(typeof(T));
    private readonly EqualityComparer<T?> _equalityComparer;

    // file handling
    private const int ReadRetryDelayMs = 1000;
    private long _retryReadAtMs;
    private (DateTime LastWriteUtc, long Length) _fileStamp;
    private FileResource? _fileResource; // We keep this for now to handle live hooks
    private readonly EventHandler<WatcherChangeTypes> _onFileChanged;
    private readonly IResourceConsumer? _owner;
    private string? _slotPath;
    private string? _userPath; // Slash-normalized address for lookup and retries.
    private readonly InputSlot<string>? _slot;

    // Value handling
    private Lazy<T?> _lazyValue;
    private readonly Func<T?> _valueFactory;
    private bool _isDisposed;
    private readonly TryGenerate<T> _tryGenerate;
    private readonly Action<IResourceConsumer> _onDispose;
    private readonly bool _allowDisposal;
    private const LazyThreadSafetyMode ThreadSafetyMode = LazyThreadSafetyMode.None;
    public event Action? Changed;
    
    
    private readonly List<ISlot> _dependentSlots = new();

    #if DEBUG
        private bool _hasWarned;
    #endif
}

public delegate bool TryGenerate<T>(FileResource file,
                                    T? currentValue,
                                    [NotNullWhen(true)] out T? newValue,
                                    [NotNullWhen(false)] out string? failureReason);