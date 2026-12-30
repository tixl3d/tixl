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
        var run = worker.Current!;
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
        run.Submit("queued");
        var stopped = worker.Stop();
        finish.Set();
        await stopped.WaitAsync(Timeout);
        Assert.Equal(["queued", "disposed"], events);
        run.Submit("late");
        Assert.Equal(["queued", "disposed", "late"], events);
    }

    [Fact]
    public async Task ReplacementsProcessTheirOwnFramesWhileDisposalsStayInStartOrder()
    {
        using var worker = new MediaPipeWorker<string, int>();
        var closed = new ConcurrentQueue<int>();
        var errors = new ConcurrentQueue<Exception>();
        using var finish = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        worker.Start(() => new Detector(0, closed.Enqueue), (detector, frame) =>
                     {
                         entered.SetResult();
                         if (!finish.Wait(Timeout))
                             throw new TimeoutException();
                         return detector.Id;
                     }, _ => { }, errors.Enqueue);
        worker.Current!.Submit("first");
        await entered.Task.WaitAsync(Timeout);
        try
        {
            for (var i = 1; i <= 8; i++)
            {
                var id = i;
                var released = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                worker.Start(() => new Detector(id, closed.Enqueue), (detector, _) => detector.Id, released.SetResult, errors.Enqueue);
                var run = worker.Current!;
                run.Submit($"frame {id}");
                Assert.Equal($"frame {id}", await released.Task.WaitAsync(Timeout));
                Assert.Equal(id, Assert.Single(run.Results));
                Assert.Empty(closed);
            }
        }
        finally
        {
            finish.Set();
        }

        await worker.Stop().WaitAsync(Timeout);
        Assert.Empty(errors);
        Assert.Equal(Enumerable.Range(0, 9), closed);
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
        worker.Current!.Submit("bad frame");
        await failed.Task.WaitAsync(Timeout);

        var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        worker.Start(() => new Detector(2, closed.Enqueue), (detector, _) => detector.Id,
                     _ => released.SetResult(), ex => errors.Enqueue(ex.Message));
        worker.Current!.Submit("good frame");
        await released.Task.WaitAsync(Timeout);
        await worker.Stop().WaitAsync(Timeout);
        Assert.Equal(["inference", "release", "dispose"], errors);
        Assert.Equal([1, 2], closed);
    }

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
}
