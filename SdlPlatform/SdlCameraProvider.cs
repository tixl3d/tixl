using SDL;
using T3.Core.Logging;
using T3.SystemUi;
using static SDL.SDL3;

namespace T3.SdlPlatform;

/// <summary>Cameras through SDL, which picks the native API of each platform and converts frames on its own thread.</summary>
public sealed unsafe class SdlCameraProvider : ICameraProvider
{
    public void EnsureStarted()
    {
        if (_isStarted)
            return;

        _isStarted = true;
        if (!SDL_InitSubSystem(SDL_InitFlags.SDL_INIT_CAMERA))
            Log.Warning($"Could not start camera support: {SDL_GetError()}");
    }

    public IReadOnlyList<CameraInfo> GetCameras()
    {
        lock (_stateLock)
        {
            if (_isShutDown)
                return [];

            RefreshCamerasLocked();
            return _cameraInfos;
        }
    }

    public ICameraStream? TryOpen(string cameraName, CameraMode requestedMode, out string? error)
    {
        error = null;
        SDL_CameraID cameraId;
        CameraInfo cameraInfo;
        lock (_stateLock)
        {
            if (_isShutDown)
            {
                error = ShutDownError;
                return null;
            }

            RefreshCamerasLocked();
            if (_cameraInfos.Length == 0)
            {
                error = "No camera found.";
                return null;
            }

            var cameraIndex = string.IsNullOrEmpty(cameraName) ? 0 : Array.FindIndex(_cameraInfos, camera => camera.Name == cameraName);
            if (cameraIndex < 0)
            {
                error = $"Camera '{cameraName}' not found.";
                return null;
            }

            cameraId = _cameras[cameraIndex].Id;
            cameraInfo = _cameraInfos[cameraIndex];
        }

        if (OperatingSystem.IsMacOS())
        {
            switch (MacCameraPermission.Check())
            {
                case MacCameraPermission.State.Pending:
                    error = "Waiting for camera permission. Allow TiXL in the system dialog.";
                    return null;

                case MacCameraPermission.State.Denied:
                    error = "Camera access is denied. Allow TiXL in System Settings > Privacy & Security > Camera, then restart TiXL.";
                    return null;
            }
        }

        var mode = CompleteMode(requestedMode, cameraInfo.Modes);
        var spec = new SDL_CameraSpec
                       {
                           format = SDL_PIXELFORMAT_RGBA32,
                           colorspace = SDL_Colorspace.SDL_COLORSPACE_SRGB,
                           width = mode.Width,
                           height = mode.Height,
                           framerate_numerator = mode.Fps,
                           framerate_denominator = 1,
                       };

        lock (_stateLock)
        {
            if (_isShutDown)
            {
                error = ShutDownError;
                return null;
            }

            _camerasInUseCount++;
        }

        var camera = SDL_OpenCamera(cameraId, &spec);
        if (camera == null)
        {
            error = $"Could not open camera '{cameraInfo.Name}': {SDL_GetError()}";
            lock (_stateLock)
            {
                _camerasInUseCount--;
            }

            return null;
        }

        var stream = new Stream(this, camera, cameraId);
        bool wasShutDownWhileOpening;
        lock (_stateLock)
        {
            wasShutDownWhileOpening = _isShutDown;
            if (!wasShutDownWhileOpening)
                _openStreams.Add(stream);
        }

        if (!wasShutDownWhileOpening)
            return stream;

        stream.Dispose();
        error = ShutDownError;
        return null;
    }

    /// <summary>
    /// Closes every open camera. Call before SDL_Quit: capture threads outlive the operators at exit, and SDL
    /// frees a camera out from under whichever thread is still reading it.
    /// </summary>
    /// <returns>False if a camera driver did not respond. SDL_Quit would then wait for it forever, so skip it.</returns>
    public bool Shutdown()
    {
        Stream[] openStreams;
        lock (_stateLock)
        {
            _isShutDown = true;
            openStreams = _openStreams.ToArray();
        }

        foreach (var stream in openStreams)
        {
            new Thread(stream.Dispose) { IsBackground = true, Name = "Camera Shutdown" }.Start();
        }

        var deadline = Environment.TickCount64 + ShutdownTimeoutMs;
        while (true)
        {
            lock (_stateLock)
            {
                if (_camerasInUseCount == 0)
                    return true;
            }

            if (Environment.TickCount64 >= deadline)
                return false;

            Thread.Sleep(ShutdownPollIntervalMs);
        }
    }

    /** Fills in what a request leaves open: the largest size that is cheap to convert, then that size's fastest rate. */
    private static CameraMode CompleteMode(CameraMode requested, IReadOnlyList<CameraMode> modes)
    {
        var width = requested.Width;
        var height = requested.Height;
        if (width <= 0 || height <= 0)
        {
            width = FallbackWidth;
            height = FallbackHeight;
            var bestPixelCount = 0;
            foreach (var mode in modes)
            {
                var pixelCount = mode.Width * mode.Height;
                if (mode.Height <= MaxDefaultHeight && pixelCount > bestPixelCount)
                {
                    width = mode.Width;
                    height = mode.Height;
                    bestPixelCount = pixelCount;
                }
            }
        }

        var fps = requested.Fps;
        if (fps <= 0)
        {
            foreach (var mode in modes)
            {
                if (mode.Width == width && mode.Height == height && mode.Fps > fps)
                    fps = mode.Fps;
            }

            if (fps <= 0)
                fps = FallbackFps;
        }

        return new CameraMode(width, height, fps);
    }

    /**
     * Reads names and modes only from newly connected cameras. SDL locks a camera while opening it, so asking again
     * could block the UI thread on an unresponsive driver.
     */
    private void RefreshCamerasLocked()
    {
        int count;
        var ids = SDL_GetCameras(&count);
        if (ids == null)
        {
            _cameras = [];
            _cameraInfos = [];
            return;
        }

        var hasChanged = count != _cameras.Length;
        for (var index = 0; index < count && !hasChanged; index++)
        {
            hasChanged = _cameras[index].Id != ids[index];
        }

        if (hasChanged)
        {
            var cameras = new ConnectedCamera[count];
            var cameraInfos = new CameraInfo[count];
            var seenNames = new Dictionary<string, int>();
            for (var index = 0; index < count; index++)
            {
                var id = ids[index];
                var knownIndex = Array.FindIndex(_cameras, known => known.Id == id);
                var camera = knownIndex >= 0
                                 ? _cameras[knownIndex]
                                 : new ConnectedCamera(id, SDL_GetCameraName(id) ?? "Camera", ReadModes(id));
                cameras[index] = camera;

                seenNames.TryGetValue(camera.DeviceName, out var seenCount);
                seenNames[camera.DeviceName] = ++seenCount;

                // Identical webcams report identical names, and the name is all a project stores.
                cameraInfos[index] = new CameraInfo(seenCount == 1 ? camera.DeviceName : $"{camera.DeviceName} ({seenCount})", camera.Modes);
            }

            _cameras = cameras;
            _cameraInfos = cameraInfos;
        }

        SDL_free(ids);
    }

    private static List<CameraMode> ReadModes(SDL_CameraID cameraId)
    {
        var result = new List<CameraMode>();
        int count;
        var specs = SDL_GetCameraSupportedFormats(cameraId, &count);
        if (specs == null)
            return result;

        for (var index = 0; index < count; index++)
        {
            var spec = specs[index];
            var fps = spec->framerate_denominator > 0 ? spec->framerate_numerator / spec->framerate_denominator : 0;
            var mode = new CameraMode(spec->width, spec->height, fps);
            if (!result.Contains(mode))
                result.Add(mode);
        }

        SDL_free(specs);
        return result;
    }

    private sealed class Stream(SdlCameraProvider provider, SDL_Camera* camera, SDL_CameraID cameraId) : ICameraStream
    {
        public CameraStreamState State { get; private set; } = CameraStreamState.Open;

        public bool TryReadFrame(ref byte[] rgbaPixels, out int width, out int height)
        {
            width = 0;
            height = 0;

            lock (_readLock)
            {
                if (_isClosed)
                {
                    State = CameraStreamState.Disconnected;
                    return false;
                }

                UpdateState();
                if (State != CameraStreamState.Open)
                    return false;

                ulong timestampNs;
                var frame = SDL_AcquireCameraFrame(camera, &timestampNs);
                if (frame == null)
                    return false;

                width = frame->w;
                height = frame->h;
                var rowByteCount = width * BytesPerPixel;
                var byteCount = rowByteCount * height;
                if (rgbaPixels.Length < byteCount)
                    rgbaPixels = new byte[byteCount];

                fixed (byte* destination = rgbaPixels)
                {
                    var source = (byte*)frame->pixels;
                    for (var row = 0; row < height; row++)
                    {
                        Buffer.MemoryCopy(source + row * frame->pitch, destination + row * rowByteCount, rowByteCount, rowByteCount);
                    }
                }

                SDL_ReleaseCameraFrame(camera, frame);
                return true;
            }
        }

        /// <summary>Blocks until the driver delivers its current frame, which may never happen. Don't call it on the main thread.</summary>
        public void Dispose()
        {
            lock (_readLock)
            {
                if (_isClosed)
                    return;

                _isClosed = true;
            }

            SDL_CloseCamera(camera);

            lock (provider._stateLock)
            {
                provider._openStreams.Remove(this);
                provider._camerasInUseCount--;
            }
        }

        /** Checked regardless of frames arriving, because SDL keeps delivering blank frames from an unplugged camera. */
        private void UpdateState()
        {
            var now = Environment.TickCount64;
            if (now - _lastStateCheckMs < StateCheckIntervalMs)
                return;

            _lastStateCheckMs = now;

            if (SDL_GetCameraPermissionState(camera) == SDL_CameraPermissionState.SDL_CAMERA_PERMISSION_STATE_DENIED)
            {
                State = CameraStreamState.Denied;
                return;
            }

            int count;
            var ids = SDL_GetCameras(&count);
            if (ids == null)
                return;

            var isConnected = false;
            for (var index = 0; index < count && !isConnected; index++)
            {
                isConnected = ids[index] == cameraId;
            }

            SDL_free(ids);
            if (!isConnected)
                State = CameraStreamState.Disconnected;
        }

        private readonly Lock _readLock = new();
        private long _lastStateCheckMs = Environment.TickCount64;
        private bool _isClosed;
    }

    private readonly record struct ConnectedCamera(SDL_CameraID Id, string DeviceName, IReadOnlyList<CameraMode> Modes);

    private const int BytesPerPixel = 4;
    private const int FallbackWidth = 640;
    private const int FallbackHeight = 480;
    private const int FallbackFps = 30;

    /** Frames are converted and uploaded on the CPU, which sensor-sized modes can't sustain for every user by default. */
    private const int MaxDefaultHeight = 1080;

    private const int StateCheckIntervalMs = 1000;

    private const int ShutdownTimeoutMs = 2000;
    private const int ShutdownPollIntervalMs = 5;
    private const string ShutDownError = "Camera support has shut down.";

    /** The UI thread takes this, so never hold it while opening or closing a camera: a driver can block both forever. */
    private readonly Lock _stateLock = new();
    private readonly List<Stream> _openStreams = [];
    private ConnectedCamera[] _cameras = [];
    private CameraInfo[] _cameraInfos = [];

    /** Includes cameras that are still opening or closing. */
    private int _camerasInUseCount;
    private bool _isStarted;
    private bool _isShutDown;
}
