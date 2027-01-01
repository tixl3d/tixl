using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Lib.io.video.mediapipe;

/** MediaPipe wraps the pixel pointer without copying it. Keep it stable through inference, not just image construction. */
internal sealed class MediaPipePixelBufferPool
{
    internal byte[] Rent(int size) => _buffers.TryTake(out var buffer) && buffer.Length == size
                                            ? buffer
                                            : GC.AllocateUninitializedArray<byte>(size, pinned: true);

    internal void Return(byte[]? buffer)
    {
        if (buffer != null)
            _buffers.Add(buffer);
    }

    internal void Clear() => _buffers.Clear();

    private readonly ConcurrentBag<byte[]> _buffers = new();
}

/// <summary>
/// One detector can start while its predecessor retires. Further restarts replace only the
/// waiting configuration. Native calls and ordered disposal never run on the evaluation thread.
/// </summary>
internal sealed class MediaPipeWorker<TRequest, TResult> : IDisposable where TRequest : class
{
    internal sealed class Run(Action<TRequest> release, Action<TResult>? releaseResult = null)
    {
        internal readonly ConcurrentQueue<TResult> Results = new();
        internal bool CanSubmit => IsReady && !_frames.Reader.TryPeek(out _);
        internal bool IsReady => _initialized && !IsStopped;
        internal bool IsStopped => _stopped;

        internal void Submit(TRequest? request)
        {
            if (request != null && (!IsReady || !_frames.Writer.TryWrite(request)))
                release(request);
        }

        internal void Stop()
        {
            _stopped = true;
            _frames.Writer.TryComplete();
        }

        internal async Task ProcessAsync<TDetector>(TDetector detector, Func<TDetector, TRequest, TResult> process, Action<Exception> report)
        {
            _initialized = true;
            await foreach (var request in _frames.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                try
                {
                    if (IsStopped)
                        continue;

                    var result = process(detector, request);
                    if (!IsStopped)
                        Results.Enqueue(result);
                    else if (result != null)
                        releaseResult?.Invoke(result);
                }
                catch (Exception ex)
                {
                    report(ex);
                }
                finally
                {
                    release(request);
                }
            }
        }

        internal void Drain()
        {
            if (releaseResult != null)
            {
                while (Results.TryDequeue(out var result))
                {
                    if (result != null)
                        releaseResult(result);
                }
            }

            if (_frames.Reader.TryRead(out var request))
                release(request);
        }

        /** Default asynchronous continuations keep inference off the thread calling Submit or Stop. */
        private readonly Channel<TRequest> _frames = Channel.CreateBounded<TRequest>(1);
        private volatile bool _initialized;
        private volatile bool _stopped;
    }

    internal Run? Current => _current is { IsStopped: false } run ? run : null;

    internal void Start<TDetector>(Func<TDetector> create, Func<TDetector, TRequest, TResult> process,
                                   Action<TRequest> release, Action<Exception> report,
                                   Action<TResult>? releaseResult = null) where TDetector : class, IDisposable
    {
        lock (_gate)
        {
            if (_disposed)
                return;

            StopCurrent();
            var run = new Run(release, releaseResult);
            _current = run;
            _pendingStart = previous => ExecuteAsync(run, previous, create, process, report);
            StartNext();
        }
    }

    internal Task Stop()
    {
        lock (_gate)
            return StopCurrent();
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            StopCurrent();
        }
    }

    private async Task ExecuteAsync<TDetector>(Run run, Task previous, Func<TDetector> create,
                                               Func<TDetector, TRequest, TResult> process, Action<Exception> report)
        where TDetector : class, IDisposable
    {
        TDetector? detector = null;
        try
        {
            if (run.IsStopped)
                return;

            detector = create();
            await run.ProcessAsync(detector, process, report).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            report(ex);
        }
        finally
        {
            run.Stop();
            try
            {
                run.Drain();
            }
            finally
            {
                await RetireAsync(previous, detector, report).ConfigureAwait(false);
            }
        }
    }

    // Ordered teardown adapted from Banidu's MediaPipeWorkerReaper (banidu-512/tixl-extensions-banidu).
    private async Task RetireAsync(Task previous, IDisposable? detector, Action<Exception> report)
    {
        await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        try
        {
            detector?.Dispose();
        }
        catch (Exception ex)
        {
            report(ex);
        }
        finally
        {
            lock (_gate)
            {
                _running--;
                StartNext();
            }
        }
    }

    private void StartNext()
    {
        if (_running == 2 || _pendingStart is not { } start)
            return;

        _pendingStart = null;
        _running++;
        var previous = _completion;
        _completion = Task.Run(() => start(previous));
    }

    private Task StopCurrent()
    {
        _current?.Stop();
        _current = null;
        _pendingStart = null;
        return _completion;
    }

    private readonly object _gate = new();
    private volatile Run? _current;
    private int _running;
    private Func<Task, Task>? _pendingStart;
    private Task _completion = Task.CompletedTask;
    private bool _disposed;
}
