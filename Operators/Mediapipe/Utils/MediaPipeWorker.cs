using System.Collections.Concurrent;

namespace Lib.io.video.mediapipe;

/// <summary>
/// Each run owns its detector and queues. Only disposal is ordered across restarts, so a slow
/// inference cannot stall evaluation or keep the next detector from processing frames.
/// </summary>
internal sealed class MediaPipeWorker<TRequest, TResult> : IDisposable where TRequest : class
{
    internal sealed class Run(Action<TRequest> release, Action<Exception> report)
    {
        internal readonly ConcurrentQueue<TResult> Results = new();
        internal bool CanSubmit => Volatile.Read(ref _pending) == null && !Stopped;
        internal volatile bool Stopped;

        // Single producer, at most one frame waiting behind the in-flight frame.
        internal void Submit(TRequest request)
        {
            Interlocked.Exchange(ref _pending, request);
            if (Stopped)
                Drain();
        }

        internal async Task ExecuteAsync<TDetector>(Task previous, Func<TDetector> create, Func<TDetector, TRequest, TResult> process)
            where TDetector : class, IDisposable
        {
            TDetector? detector = null;
            try
            {
                if (Stopped)
                    return;

                detector = create();
                Process(detector, process);
            }
            catch (Exception ex)
            {
                report(ex);
            }
            finally
            {
                Stopped = true;
                try
                {
                    Drain();
                }
                finally
                {
                    await DisposeInOrder(previous, detector, report).ConfigureAwait(false);
                }
            }
        }

        private void Process<TDetector>(TDetector detector, Func<TDetector, TRequest, TResult> process)
        {
            while (!Stopped)
            {
                var request = Interlocked.Exchange(ref _pending, null);
                if (request == null)
                {
                    Thread.Sleep(1);
                    continue;
                }

                try
                {
                    if (Stopped)
                        return;

                    var result = process(detector, request);
                    if (!Stopped)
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

        private TRequest? _pending;
    }

    internal Run? Current => _current is { Stopped: false } run ? run : null;

    internal void Start<TDetector>(Func<TDetector> create, Func<TDetector, TRequest, TResult> process,
                                   Action<TRequest> release, Action<Exception> report) where TDetector : class, IDisposable
    {
        lock (_gate)
        {
            if (_disposed)
                return;

            var previous = Stop();
            var run = new Run(release, report);
            _completion = Task.Run(() => run.ExecuteAsync(previous, create, process));
            _current = run;
        }
    }

    internal Task Stop()
    {
        lock (_gate)
        {
            if (_current is { } run)
            {
                run.Stopped = true;
                _current = null;
            }

            return _completion;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            Stop();
        }
    }

    // Adapted from Banidu's MediaPipeWorkerReaper (banidu-512/tixl-extensions-banidu).
    private static async Task DisposeInOrder(Task previous, IDisposable? detector, Action<Exception> report)
    {
        // Even a cancelled start must preserve teardown order. Close alone leaks the native TaskRunner.
        await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        try
        {
            detector?.Dispose();
        }
        catch (Exception ex)
        {
            report(ex);
        }
    }

    private readonly object _gate = new();
    private volatile Run? _current;
    private Task _completion = Task.CompletedTask;
    private bool _disposed;
}
