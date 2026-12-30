using System.Collections.Concurrent;
using Lib.io.video.mediapipe;
using Xunit;

namespace Mediapipe.Tests;

public sealed class MediaPipeWorkerTests
{
    private sealed class Detector(int id, Action<int> onDispose) : IDisposable
    {
        public int Id { get; } = id;
        void IDisposable.Dispose() => onDispose(Id);
    }

    private sealed class Clock : TimeProvider
    {
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Milliseconds;
        public long Milliseconds;
    }

    [Fact]
    public async Task DisposeDuringInferenceReturnsBeforeCleanupAndReleasesBothFramesOnce()
    {
        using var worker = new MediaPipeWorker<string, int>();
        var events = new ConcurrentQueue<string>();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var finish = new ManualResetEventSlim();
        worker.Start(() => new Detector(1, _ => events.Enqueue("disposed")),
                     (detector, frame) =>
                     {
                         entered.SetResult();
                         if (!finish.Wait(Timeout))
                             throw new TimeoutException();
                         events.Enqueue("returned");
                         return detector.Id;
                     }, events.Enqueue, ex => events.Enqueue(ex.Message));
        var run = Ready(worker);
        run.Submit("in-flight");
        await entered.Task.WaitAsync(Timeout);
        run.Submit("pending");
        try
        {
            worker.Dispose();
            worker.Dispose();
            Assert.Null(worker.Current);
            Assert.Empty(events);
        }
        finally
        {
            finish.Set();
        }

        await worker.Stop().WaitAsync(Timeout);
        Assert.Equal(["returned", "in-flight", "pending", "disposed"], events);
        Assert.Empty(run.Results);
    }

    [Fact]
    public async Task CancelDuringCreationDisposesLateDetectorWithoutRunningInference()
    {
        using var worker = new MediaPipeWorker<string, int>();
        var events = new ConcurrentQueue<string>();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var finish = new ManualResetEventSlim();
        worker.Start(() =>
                     {
                         entered.SetResult();
                         if (!finish.Wait(Timeout))
                             throw new TimeoutException();
                         return new Detector(1, _ => events.Enqueue("disposed"));
                     }, (detector, frame) =>
                     {
                         events.Enqueue("inference");
                         return detector.Id;
                     }, events.Enqueue, ex => events.Enqueue(ex.Message));
        await entered.Task.WaitAsync(Timeout);
        var run = worker.Current!;
        Assert.False(run.CanSubmit);
        run.Submit("queued");
        var stopped = worker.Stop();
        finish.Set();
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
        using var finish = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var created = new ConcurrentQueue<int>();
        Detector Create(int id)
        {
            created.Enqueue(id);
            return new Detector(id, closed.Enqueue);
        }

        worker.Start(() => Create(0), (detector, frame) =>
                     {
                         entered.SetResult();
                         if (!finish.Wait(Timeout))
                             throw new TimeoutException();
                         return detector.Id;
                     }, _ => { }, errors.Enqueue);
        Ready(worker).Submit("first");
        await entered.Task.WaitAsync(Timeout);
        try
        {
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
        }
        finally
        {
            finish.Set();
        }

        if (stopWhileWaiting)
        {
            await worker.Stop().WaitAsync(Timeout);
            Assert.Null(worker.Current);
            Assert.Empty(errors);
            Assert.Equal([0, 1], created);
            Assert.Equal([0, 1], closed);
            return;
        }

        var latest = Ready(worker);
        latest.Submit("latest");
        Assert.True(SpinWait.SpinUntil(() => !latest.Results.IsEmpty, Timeout));
        Assert.Equal(20, Assert.Single(latest.Results));
        await worker.Stop().WaitAsync(Timeout);
        Assert.Empty(errors);
        Assert.Equal([0, 1, 20], created);
        Assert.Equal([0, 1, 20], closed);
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
        var clock = new Clock();
        using var worker = new MediaPipeWorker<string, int>(clock);
        var error = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        worker.Start<Detector>(() => throw new InvalidOperationException("model unavailable"),
                               (detector, _) => detector.Id, _ => { }, error.SetResult);
        Assert.False(worker.Current?.CanSubmit ?? false);
        Assert.Equal("model unavailable", (await error.Task.WaitAsync(Timeout)).Message);
        Assert.True(SpinWait.SpinUntil(() => worker.Current == null, Timeout));
        clock.Milliseconds = 1999;
        Assert.False(worker.NeedsStart);
        clock.Milliseconds++;
        Assert.True(worker.NeedsStart);

        var released = new ConcurrentQueue<string>();
        worker.Start(() => new Detector(2, _ => { }), (detector, _) => detector.Id, released.Enqueue, error.SetResult);
        var run = Ready(worker);
        run.Submit(null);
        Assert.True(run.CanSubmit);
        run.Submit("retry");
        Assert.True(SpinWait.SpinUntil(() => !run.Results.IsEmpty, Timeout));
        await worker.Stop().WaitAsync(Timeout);
        Assert.Equal(2, Assert.Single(run.Results));
        Assert.Equal(["retry"], released);
    }

    [Fact]
    public async Task MissingModelDefersRepeatedLookupsUntilReenabled()
    {
        using var worker = new MediaPipeWorker<string, int>(new Clock());
        worker.DeferRetry();
        Assert.False(worker.NeedsStart);
        await worker.Stop();
        Assert.True(worker.NeedsStart);
    }

    [Fact]
    public void NoDetectionClearsPreviousResultButPendingInferenceKeepsIt()
    {
        var run = new MediaPipeWorker<string, string?>.Run(_ => { });
        run.Results.Enqueue("face");
        var current = run.TakeLatest(null);
        Assert.Equal("face", run.TakeLatest(current));

        run.Results.Enqueue("face");
        run.Results.Enqueue(null);
        Assert.Null(run.TakeLatest(current));

        run.Results.Enqueue(null);
        run.Results.Enqueue("new face");
        Assert.Equal("new face", run.TakeLatest(null));
    }

    [Fact]
    public async Task IdleWorkerWakesOnSubmissionAndStopsWithoutAnotherFrame()
    {
        using var worker = new MediaPipeWorker<string, string>();
        var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var closed = new ConcurrentQueue<int>();
        worker.Start(() => new Detector(1, closed.Enqueue), (_, frame) => frame,
                     _ => released.SetResult(), ex => released.TrySetException(ex));
        var run = worker.Current!;
        Assert.True(SpinWait.SpinUntil(() => run.CanSubmit, Timeout));
        run.Submit("wake");
        await released.Task.WaitAsync(Timeout);
        await worker.Stop().WaitAsync(Timeout);
        Assert.Equal("wake", Assert.Single(run.Results));
        Assert.Equal(1, Assert.Single(closed));
    }

    private static MediaPipeWorker<string, int>.Run Ready(MediaPipeWorker<string, int> worker)
    {
        var run = worker.Current!;
        Assert.True(SpinWait.SpinUntil(() => run.CanSubmit, Timeout));
        return run;
    }

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
}
