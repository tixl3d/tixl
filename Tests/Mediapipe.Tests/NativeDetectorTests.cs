using System.Collections.Concurrent;
using Lib.io.video.mediapipe;
using Mediapipe.Framework.Formats;
using Mediapipe.Tasks.Core;
using Mediapipe.Tasks.Vision.Core;
using Mediapipe.Tasks.Vision.FaceDetector;
using Xunit;

namespace Mediapipe.Tests;

public sealed class NativeDetectorTests
{
    [Fact]
    public async Task RestartKeepsBothNativeDetectorsAliveUntilTheirLastInference()
    {
        var model = Path.Combine(AppContext.BaseDirectory, "blaze_face_short_range.tflite");
        var timeout = TimeSpan.FromSeconds(30);
        var errors = new ConcurrentQueue<Exception>();
        var detectors = new ConcurrentQueue<FaceDetector>();
        var firstFrame = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var resume = new ManualResetEventSlim();
        using var worker = new MediaPipeWorker<byte[], int>();

        FaceDetector Create()
        {
            var options = new FaceDetectorOptions(new CoreBaseOptions(modelAssetPath: model), VisionRunningMode.VIDEO);
            var detector = FaceDetector.CreateFromOptions(options);
            detectors.Enqueue(detector);
            return detector;
        }

        void Start(bool hold)
        {
            worker.Start(Create, (detector, pixels) =>
            {
                using var image = new Image(ImageFormat.Types.Format.Srgb, 128, 128, 128 * 3, pixels);
                var result = detector.DetectForVideo(image, 1);
                if (hold)
                {
                    firstFrame.SetResult();
                    if (!resume.Wait(timeout))
                        throw new TimeoutException();
                    using var next = new Image(ImageFormat.Types.Format.Srgb, 128, 128, 128 * 3, pixels);
                    result = detector.DetectForVideo(next, 2);
                }
                return result.Detections?.Count ?? 0;
            }, _ => { }, errors.Enqueue);

            Assert.True(SpinWait.SpinUntil(() => worker.Current?.CanSubmit == true || !errors.IsEmpty, timeout));
            Assert.Empty(errors);
            worker.Current!.Submit(GC.AllocateArray<byte>(128 * 128 * 3, pinned: true));
        }

        try
        {
            Start(true);
            await firstFrame.Task.WaitAsync(timeout);
            Start(false);
            var replacement = worker.Current!;
            Assert.True(SpinWait.SpinUntil(() => !replacement.Results.IsEmpty || !errors.IsEmpty, timeout));
            Assert.Empty(errors);
            Assert.Equal(0, Assert.Single(replacement.Results));
        }
        finally
        {
            resume.Set();
            await worker.Stop().WaitAsync(timeout);
        }

        Assert.Empty(errors);
        Assert.Equal(2, detectors.Count);
        foreach (var detector in detectors)
            Assert.Throws<ObjectDisposedException>(() => detector.GetGraphConfig());
    }
}
