using System.Collections.Concurrent;

namespace Lib.io.video.mediapipe;

/// <summary>
/// One replacement can start while its predecessor finishes. Further restarts replace the
/// waiting configuration, never the detector of an in-flight call.
/// </summary>
internal sealed class MediaPipeWorker<TRequest, TResult> : IDisposable where TRequest : class
{
    internal sealed class Run(Action<TRequest> release, Action<Exception> report)
    {
        internal readonly ConcurrentQueue<TResult> Results = new();
        internal bool CanSubmit => IsReady && Volatile.Read(ref _pending) == null;
        internal bool IsReady => _initialized && !IsStopped;
        internal volatile bool IsStopped;

        /// <summary>Queues one frame from the evaluation thread. A failed readback produces no request.</summary>
        internal void Submit(TRequest? request)
        {
            if (request == null)
                return;

            if (!IsReady || Interlocked.CompareExchange(ref _pending, request, null) != null)
            {
                release(request);
                return;
            }

            if (IsStopped)
                Drain();
        }

        internal async Task ExecuteAsync<TDetector>(Task previous, Func<TDetector> create, Func<TDetector, TRequest, TResult> process)
            where TDetector : class, IDisposable
        {
            TDetector? detector = null;
            try
            {
                if (IsStopped)
                    return;

                detector = create();
                _initialized = true;
                Process(detector, process);
            }
            catch (Exception ex)
            {
                report(ex);
            }
            finally
            {
                IsStopped = true;
                try
                {
                    Drain();
                }
                finally
                {
                    // Keep disposal ordered even across cancelled starts (Banidu, banidu-512/tixl-extensions-banidu).
                    await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                    DisposeDetector(detector);
                }
            }
        }

        private void Process<TDetector>(TDetector detector, Func<TDetector, TRequest, TResult> process)
        {
            while (!IsStopped)
            {
                var request = Interlocked.Exchange(ref _pending, null);
                if (request == null)
                {
                    Thread.Sleep(1);
                    continue;
                }

                try
                {
                    if (IsStopped)
                        return;

                    var result = process(detector, request);
                    if (!IsStopped)
                        Results.Enqueue(result);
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

        private void Drain()
        {
            if (Interlocked.Exchange(ref _pending, null) is { } pending)
                release(pending);
        }

        private void DisposeDetector(IDisposable? detector)
        {
            try
            {
                // Close alone leaks the native TaskRunner.
                detector?.Dispose();
            }
            catch (Exception ex)
            {
                report(ex);
            }
        }

        private volatile bool _initialized;
        private TRequest? _pending;
    }

    internal Run? Current => _current is { IsStopped: false } run ? run : null;

    internal void Start<TDetector>(Func<TDetector> create, Func<TDetector, TRequest, TResult> process,
                                   Action<TRequest> release, Action<Exception> report) where TDetector : class, IDisposable
    {
        lock (_gate)
        {
            if (_disposed)
                return;

            StopCurrent();
            var run = new Run(release, report);
            _current = run;
            _pendingStart = previous => run.ExecuteAsync(previous, create, process);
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

    /** Called under _gate. Count a detector until native disposal has returned. */
    private void StartNext()
    {
        if (_running == 2 || _pendingStart is not { } start)
            return;

        _pendingStart = null;
        _running++;
        var previous = _completion;
        _completion = Task.Run(async () =>
        {
            try
            {
                await start(previous).ConfigureAwait(false);
            }
            finally
            {
                lock (_gate)
                {
                    _running--;
                    StartNext();
                }
            }
        });
    }

    private Task StopCurrent()
    {
        if (_current is { } run)
        {
            run.IsStopped = true;
            _pendingStart = null;
            _current = null;
        }

        return _completion;
    }

    private readonly object _gate = new();
    private volatile Run? _current;
    private int _running;
    private Func<Task, Task>? _pendingStart;
    private Task _completion = Task.CompletedTask;
    private bool _disposed;
}
