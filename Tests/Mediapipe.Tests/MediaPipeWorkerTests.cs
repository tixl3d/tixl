using System.Collections.Concurrent;
using Lib.io.video.mediapipe;
using Xunit;

namespace Mediapipe.Tests;

// Only the background worker blocks. Test failures must also release it.
internal sealed class WorkerPause : IDisposable
{
    private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _resume = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Entered => _entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
    public void Block()
    {
        _entered.SetResult();
        _resume.Task.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
    }

    public void Resume() => _resume.TrySetResult();
    public void Dispose() => Resume();
}

public sealed class MediaPipeWorkerTests
{
    private sealed class Detector(int id, Action<int> onDispose) : IDisposable
    {
        public int Id { get; } = id;
        void IDisposable.Dispose() => onDispose(Id);
    }

    [Fact]
    public async Task DisposeDuringInferenceReturnsBeforeCleanupAndReleasesBothFramesOnce()
    {
        using var worker = new MediaPipeWorker<string, int>();
        var events = new ConcurrentQueue<string>();
        using var pause = new WorkerPause();
        worker.Start(() => new Detector(1, _ => events.Enqueue("disposed")),
                     (detector, frame) =>
                     {
                         pause.Block();
                         events.Enqueue("returned");
                         return detector.Id;
                     }, events.Enqueue, ex => events.Enqueue(ex.Message), id => events.Enqueue($"released result {id}"));
        var run = Ready(worker);
        run.Submit("in-flight");
        await pause.Entered;
        run.Submit("pending");
        worker.Dispose();
        worker.Dispose();
        Assert.Null(worker.Current);
        Assert.Empty(events);
        pause.Resume();
        await worker.Stop().WaitAsync(Timeout);
        Assert.Equal(["returned", "released result 1", "in-flight", "pending", "disposed"], events);
        Assert.Empty(run.Results);
    }

    [Fact]
    public async Task CancelDuringCreationDisposesLateDetectorWithoutRunningInference()
    {
        using var worker = new MediaPipeWorker<string, int>();
        var events = new ConcurrentQueue<string>();
        using var pause = new WorkerPause();
        worker.Start(() =>
                     {
                         pause.Block();
                         return new Detector(1, _ => events.Enqueue("disposed"));
                     }, (detector, frame) =>
                     {
                         events.Enqueue("inference");
                         return detector.Id;
                     }, events.Enqueue, ex => events.Enqueue(ex.Message));
        await pause.Entered;
        var run = worker.Current!;
        Assert.False(run.CanSubmit);
        run.Submit("queued");
        var stopped = worker.Stop();
        pause.Resume();
        await stopped.WaitAsync(Timeout);
        Assert.Equal(["queued", "disposed"], events);
        run.Submit("late");
        Assert.Equal(["queued", "disposed", "late"], events);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RestartsAllowOneReplacementAndCoalesceWaitingStarts(bool stopWhileWaiting)
    {
        using var worker = new MediaPipeWorker<string, int>();
        var closed = new ConcurrentQueue<int>();
        var errors = new ConcurrentQueue<Exception>();
        using var pause = new WorkerPause();
        var created = new ConcurrentQueue<int>();
        Detector Create(int id)
        {
            created.Enqueue(id);
            return new Detector(id, closed.Enqueue);
        }

        worker.Start(() => Create(0), (detector, frame) =>
                     {
                         pause.Block();
                         return detector.Id;
                     }, _ => { }, errors.Enqueue);
        Ready(worker).Submit("first");
        await pause.Entered;
        var released = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        worker.Start(() => Create(1), (detector, _) => detector.Id, released.SetResult, errors.Enqueue);
        var replacement = Ready(worker);
        replacement.Submit("second");
        Assert.Equal("second", await released.Task.WaitAsync(Timeout));
        Assert.Equal(1, Assert.Single(replacement.Results));

        for (var i = 2; i <= 20; i++)
        {
            var id = i;
            worker.Start(() => Create(id), (detector, _) => detector.Id, _ => { }, errors.Enqueue);
            Assert.False(worker.Current!.CanSubmit);
        }

        Assert.Equal([0, 1], created);
        Assert.Empty(closed);
        if (stopWhileWaiting)
            _ = worker.Stop();
        pause.Resume();

        if (!stopWhileWaiting)
        {
            var latest = Ready(worker);
            latest.Submit("latest");
            Assert.True(SpinWait.SpinUntil(() => !latest.Results.IsEmpty, Timeout));
            Assert.Equal(20, Assert.Single(latest.Results));
        }
        await worker.Stop().WaitAsync(Timeout);
        Assert.Null(worker.Current);
        Assert.Empty(errors);
        int[] expected = stopWhileWaiting ? [0, 1] : [0, 1, 20];
        Assert.Equal(expected, created);
        Assert.Equal(expected, closed);
    }

    [Fact]
    public async Task WorkerAndDisposalFailuresDoNotPreventLaterTeardowns()
    {
        using var worker = new MediaPipeWorker<string, int>();
        var closed = new ConcurrentQueue<int>();
        var errors = new ConcurrentQueue<string>();
        var failed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        worker.Start(() => new Detector(1, id =>
                     {
                         closed.Enqueue(id);
                         throw new InvalidOperationException("dispose");
                     }), (_, _) => throw new InvalidOperationException("inference"),
                     _ => throw new InvalidOperationException("release"),
                     ex =>
                     {
                         errors.Enqueue(ex.Message);
                         if (ex.Message == "release")
                             failed.SetResult();
                     });
        Ready(worker).Submit("bad frame");
        await failed.Task.WaitAsync(Timeout);

        var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        worker.Start(() => new Detector(2, closed.Enqueue), (detector, _) => detector.Id,
                     _ => released.SetResult(), ex => errors.Enqueue(ex.Message));
        Ready(worker).Submit("good frame");
        await released.Task.WaitAsync(Timeout);
        await worker.Stop().WaitAsync(Timeout);
        Assert.Equal(["inference", "release", "dispose"], errors);
        Assert.Equal([1, 2], closed);
    }

    [Fact]
    public async Task FailedCreationNeverRequestsAFrameAndCanBeRetried()
    {
        using var worker = new MediaPipeWorker<string, int>();
        var error = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        worker.Start<Detector>(() => throw new InvalidOperationException("model unavailable"),
                               (detector, _) => detector.Id, _ => { }, error.SetResult);
        Assert.False(worker.Current?.CanSubmit ?? false);
        Assert.Equal("model unavailable", (await error.Task.WaitAsync(Timeout)).Message);
        Assert.True(SpinWait.SpinUntil(() => worker.Current == null, Timeout));

        var released = new ConcurrentQueue<string>();
        var unconsumed = new ConcurrentQueue<int>();
        worker.Start(() => new Detector(2, _ => { }), (detector, _) => detector.Id, released.Enqueue, error.SetResult, unconsumed.Enqueue);
        var run = Ready(worker);
        run.Submit(null);
        Assert.True(run.CanSubmit);
        run.Submit("retry");
        Assert.True(SpinWait.SpinUntil(() => !run.Results.IsEmpty, Timeout));
        await worker.Stop().WaitAsync(Timeout);
        Assert.Equal(2, Assert.Single(unconsumed));
        Assert.Empty(run.Results);
        Assert.Equal(["retry"], released);
    }

    [Fact]
    public void RentedPixelDataKeepsItsAddressDuringCompactingCollection()
    {
        var pool = new MediaPipePixelBufferPool();
        var pixels = pool.Rent(1024);
        var address = System.Runtime.InteropServices.Marshal.UnsafeAddrOfPinnedArrayElement(pixels, 0);
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
        Assert.Equal(address, System.Runtime.InteropServices.Marshal.UnsafeAddrOfPinnedArrayElement(pixels, 0));
        pool.Return(pixels);
        Assert.Same(pixels, pool.Rent(1024));
    }

    [Fact]
    public async Task IdleWorkerWakesOnSubmissionAndStopsWithoutAnotherFrame()
    {
        using var worker = new MediaPipeWorker<string, string>();
        var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var closed = new ConcurrentQueue<int>();
        worker.Start(() => new Detector(1, closed.Enqueue), (_, frame) => frame,
                     _ => released.SetResult(), ex => released.TrySetException(ex));
        var run = Ready(worker);
        run.Submit("wake");
        await released.Task.WaitAsync(Timeout);
        await worker.Stop().WaitAsync(Timeout);
        Assert.Equal("wake", Assert.Single(run.Results));
        Assert.Equal(1, Assert.Single(closed));
    }

    private static MediaPipeWorker<string, TResult>.Run Ready<TResult>(MediaPipeWorker<string, TResult> worker)
    {
        var run = worker.Current!;
        Assert.True(SpinWait.SpinUntil(() => run.CanSubmit, Timeout));
        return run;
    }

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
}
