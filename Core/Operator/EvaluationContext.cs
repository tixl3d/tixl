using System;
using System.Collections.Generic;
using T3.Core.Animation;
using T3.Core.DataTypes;
using T3.Core.DataTypes.Vector;
using T3.Core.Operator.Interfaces;
using T3.Core.Output.Rendering;
using T3.Core.Rendering;
using T3.Core.Rendering.Material;
using T3.Core.Utils;
using T3.Core.Utils.Math3d;
using Buffer = T3.Graphics.Compat.Buffer;
using Texture2D = T3.Core.DataTypes.Texture2D;

namespace T3.Core.Operator;

public enum GizmoVisibility
{
    Inherit = -1,
    Off = 0,
    On = 1,
    IfSelected = 2,
}

public enum TransformGizmoModes
{
    None = 0,
    Select = 1,
    Move = 2,
    Rotate = 3,
    Scale = 4,
}

public sealed class EvaluationContext
{
    public EvaluationContext()
    {
        Reset();
    }
        
    /// <summary>
    /// note: generally requires setting <see cref="RequestedResolution"/> afterwards
    /// </summary>
    public void Reset()
    {
        // TODO: this should be replaced with a solution that supports multiple playback sources 
        Playback = Playback.Current;
            
        LocalTime = Playback.TimeInBars;
        LocalFxTime = Playback.FxTimeInBars;
        Lights.Clear();
        FloatVariables.Clear();
        BoolVariables.Clear();
        IntVariables.Clear();
        ObjectVariables.Clear();
        StringVariables.Clear();
        RenderPass = default;
        PreviewOverlay = default;
        ShadowMap = null;
        ShadowParameters = ShadowSettings.DefaultParameterBuffer;
            
        PbrContextSettings.SetDefaultToContext(this);
    }

    /// <summary>
    /// This should be used for testing if operators need update.
    /// It's in bars.
    /// </summary>
    public const float TimeResolutionInBars = 0.001f;
    
    public bool HasTimeChanged(ref double lastUpdateTime)
    {
        if (Math.Abs(LocalFxTime - lastUpdateTime) < TimeResolutionInBars)
            return false;

        lastUpdateTime = LocalFxTime;
        return true;
    }

    /// <summary>
    /// Renders through the editor's viewer camera (or another <see cref="ICamera"/>) with its roll and field of view,
    /// built like <see cref="CameraDefinition.BuildProjectionMatrices"/> so the view matches the scene camera it took
    /// over from.
    /// </summary>
    public void SetViewFromCamera(ICamera camera)
    {
        var fov = camera is ViewCamera viewCamera ? viewCamera.FieldOfView : camera.CameraDefinition.FieldOfView;
        if (!(fov > 0))
            fov = GraphicsMath.DefaultCamFovDegrees.ToRadians();

        var aspectRatio = (float)RequestedResolution.Width / RequestedResolution.Height;
        if (camera is ViewCamera { IsOrthographic: true })
        {
            var distance = Vector3.Distance(camera.CameraPosition, camera.CameraTarget);
            var height = MathF.Max(2 * distance * MathF.Tan(fov * 0.5f), 0.0001f);
            CameraToClipSpace = Matrix4x4.CreateOrthographic(height * aspectRatio, height, OrthographicViewNear, 1000);
        }
        else
        {
            CameraToClipSpace = GraphicsMath.PerspectiveFovRH(fov, aspectRatio, 0.01f, 1000);
        }

        WorldToCamera = ComputeWorldToCamera(camera);

        ObjectToWorld = Matrix4x4.Identity;
    }

    /// <summary>The view matrix from position, target and roll, without the offsets some camera operators add.</summary>
    public static Matrix4x4 ComputeWorldToCamera(ICamera camera)
    {
        var rollRotation = Matrix4x4.CreateFromAxisAngle(Vector3.UnitZ, -camera.CameraRoll * MathUtils.ToRad);
        return GraphicsMath.LookAtRH(camera.CameraPosition, camera.CameraTarget, VectorT3.Up) * rollRotation;
    }

    public void SetDefaultCamera()
    {
        ObjectToWorld = Matrix4x4.Identity;
        WorldToCamera = GraphicsMath.LookAtRH(new Vector3(0, 0, GraphicsMath.DefaultCameraDistance), Vector3.Zero, VectorT3.Up);
        var fov =  GraphicsMath.DefaultCamFovDegrees.ToRadians();
        float aspectRatio = (float)RequestedResolution.Width / RequestedResolution.Height;
        CameraToClipSpace = GraphicsMath.PerspectiveFovRH(fov, aspectRatio, 0.01f, 1000);
    }

    private static ICamera _defaultCamera = new ViewCamera();

    /// <summary>
    /// Behind the camera, because zooming in moves it closer and would otherwise cut off what lies in front of the
    /// target. Not further, because ray-marched fields start their rays at the near plane.
    /// </summary>
    private const float OrthographicViewNear = -100;

        
    #region timing
    public Playback Playback { get; private set; }

    /// <summary>
    /// The primary time used for user interactions and keyframe manipulation.
    /// This is where there time marker in the timeline is displayed unless overridden by operators.
    ///
    /// While evaluating the graph it can be overridden for sub graphs by <see cref="SetCommandTime"/>.
    /// </summary>
    /// <remarks>Also see <see cref="EvaluationContext"/>.<see cref="GlobalTimeForEffects"/> and .<see cref="GlobalTimeInSecs"/></remarks>
    public double LocalTime { get; set; }
        
    /// <summary>
    /// Although similar to KeyframeTime, this one keeps running in pause mode, if Keep Running is active.
    /// While evaluating the graph it can be overridden for sub graphs by <see cref="SetCommandTime"/>.
    /// </summary>
    public double LocalFxTime { get; set; }
        
    #endregion
        
    public Int2 RequestedResolution { get; set; }

    /// <summary>
    /// Raised when the requested resolution changes for a pull or for an op's subgraph. [RequestedResolution] ops
    /// cache their outputs and re-evaluate only after this, so whoever sets a resolution reports it through
    /// <see cref="NotifyPullResolution"/> or <see cref="NotifyResolutionWrite"/>.
    /// </summary>
    public static event Action RequestedResolutionChanged;

    /// <summary>
    /// Call before invalidating a graph that this context pulls from outside (an output window, a preview).
    /// </summary>
    public void NotifyPullResolution()
    {
        NotifyPullResolution(ref _lastPulledResolution, ref _lastPullFrame, RequestedResolution);
    }

    /// <summary>
    /// For code that pulls graphs from outside, with one state per view (or per graph, when one context pulls
    /// several at different sizes). A view pulling every frame reports a change only when its own size changes, even
    /// while other views pull at other sizes; an op instance they share notices the alternating sizes itself.
    /// A view resuming after a frame without a pull (a hover preview, a reappearing window) can't know at which size
    /// shared ops were cached meanwhile: it reports a change if any view pulled at another size in this or the
    /// previous frame, or if no view pulled at all.
    /// </summary>
    public static void NotifyPullResolution(ref Int2 lastResolution, ref int lastPullFrame, Int2 resolution)
    {
        var frame = OutputFrame.Index;
        var isResumed = frame - lastPullFrame > 1;
        lastPullFrame = frame;

        RollRecentPulls(frame);
        var isChanged = isResumed
                            ? !RecentPullsAllMatch(resolution)
                            : resolution != lastResolution;
        RecordRecentPull(resolution);
        lastResolution = resolution;

        if (isChanged)
            RequestedResolutionChanged?.Invoke();
    }

    /// <summary>
    /// For an op that sets the resolution for its subgraph. Restoring the outer resolution afterwards is not
    /// reported, only a size that differs from what this op set last time. On a change it returns true, and the
    /// caller invalidates its subgraph again before pulling it, because this frame's invalidation pass already ran.
    /// Each writer reports at most once per frame: an instance pulled at several sizes within one frame (previews,
    /// test warm-ups) would otherwise invalidate its whole subgraph and every resolution reader on every pull.
    /// Resizes only need to be noticed once per frame.
    /// </summary>
    public static bool NotifyResolutionWrite(ref Int2 lastWritten, ref int lastWriteFrame, Int2 resolution)
    {
        var frame = OutputFrame.Index;
        if (frame == lastWriteFrame)
            return false;

        lastWriteFrame = frame;
        if (resolution == lastWritten)
            return false;

        lastWritten = resolution;
        RequestedResolutionChanged?.Invoke();
        return true;
    }

    private static void RollRecentPulls(int frame)
    {
        if (frame == _recentPullsFrame)
            return;

        if (frame == _recentPullsFrame + 1)
        {
            Array.Copy(_currentFramePulls, _previousFramePulls, _currentFramePullCount);
            _previousFramePullCount = _currentFramePullCount;
            _previousFramePullsOverflowed = _currentFramePullsOverflowed;
        }
        else
        {
            _previousFramePullCount = 0;
            _previousFramePullsOverflowed = false;
        }

        _currentFramePullCount = 0;
        _currentFramePullsOverflowed = false;
        _recentPullsFrame = frame;
    }

    /** False when nothing was pulled recently or a size was dropped, because then the cached size is unknown. */
    private static bool RecentPullsAllMatch(Int2 resolution)
    {
        if (_previousFramePullsOverflowed || _currentFramePullsOverflowed)
            return false;

        if (_previousFramePullCount + _currentFramePullCount == 0)
            return false;

        for (var index = 0; index < _previousFramePullCount; index++)
        {
            if (_previousFramePulls[index] != resolution)
                return false;
        }

        for (var index = 0; index < _currentFramePullCount; index++)
        {
            if (_currentFramePulls[index] != resolution)
                return false;
        }

        return true;
    }

    private static void RecordRecentPull(Int2 resolution)
    {
        for (var index = 0; index < _currentFramePullCount; index++)
        {
            if (_currentFramePulls[index] == resolution)
                return;
        }

        if (_currentFramePullCount == _currentFramePulls.Length)
        {
            _currentFramePullsOverflowed = true;
            return;
        }

        _currentFramePulls[_currentFramePullCount++] = resolution;
    }

    private const int MaxDistinctPullSizesPerFrame = 8;
    private static readonly Int2[] _currentFramePulls = new Int2[MaxDistinctPullSizesPerFrame];
    private static readonly Int2[] _previousFramePulls = new Int2[MaxDistinctPullSizesPerFrame];
    private static int _currentFramePullCount;
    private static int _previousFramePullCount;
    private static bool _currentFramePullsOverflowed;
    private static bool _previousFramePullsOverflowed;
    private static int _recentPullsFrame = int.MinValue / 2;

    private Int2 _lastPulledResolution;
    private int _lastPullFrame = int.MinValue / 2;

    public Matrix4x4 CameraToClipSpace { get; set; } = Matrix4x4.Identity;
    public Matrix4x4 WorldToCamera { get; set; } = Matrix4x4.Identity;
    public Matrix4x4 ObjectToWorld { get; set; } = Matrix4x4.Identity;
        
        
    // Render settings
    public Buffer FogParameters { get; set; } = FogSettings.DefaultSettingsBuffer;

    /// <summary>Shadow map of the enclosing [SetShadow] for draws that receive shadows; null outside one.</summary>
    public T3.Graphics.Compat.ShaderResourceView ShadowMap { get; set; }

    /// <summary>Constant buffer with the <see cref="ShadowSettings.ShadowParameters"/> that belong to <see cref="ShadowMap"/>.</summary>
    public Buffer ShadowParameters { get; set; } = ShadowSettings.DefaultParameterBuffer;
        
    //public PbrMaterialTextures PbrMaterialTextures { get; set; } = new();
    public PbrMaterial PbrMaterial { get; set; }
    public List<PbrMaterial> Materials { get; set; } = new(8);
        
    /// <summary>
    /// A structure that is used by SetTexture  
    /// </summary>
    public Dictionary<string, Texture2D> ContextTextures { get; set; } = new(10);
    // public Texture2D PrbPrefilteredSpecular { get; set; }
    public LightStack Lights { get; } = new();
        
    /// <summary>
    /// This should be set by RenderTargets and other ops can could be directly used by SetFog.
    /// </summary>
    public System.Numerics.Vector4 BackgroundColor { get; set; } = new(0.1f, 0.1f, 0.1f, 1.0f);
        
    /// <summary>
    /// Can be set by [SetMaterial] [Group] and other ops to fade out groups  
    /// </summary>
    public System.Numerics.Vector4 ForegroundColor { get; set; } = Vector4.One;
        
    public GizmoVisibility ShowGizmos { get; set; }
    public TransformGizmoModes TransformGizmoMode { get; set; } = TransformGizmoModes.Move;
    
    #region context variables
    public Dictionary<string, bool> BoolVariables { get; } = new();
    public Dictionary<string, int> IntVariables { get; } = new();
    public Dictionary<string, float> FloatVariables { get; } = new();
    
    /// <summary>
    /// Used to store objects different from float and int
    /// </summary>
    public Dictionary<string, object> ObjectVariables { get; } = new();
    
    /// <summary>
    /// Used to store string vars
    /// </summary>
    public Dictionary<string, string> StringVariables { get; } = new();
    #endregion
    
    
    public StructuredList IteratedList { get; set; }
    public int IteratedListIndex { get; set; }
    public bool BypassCameras { get; set; }

    /// <summary>
    /// State of the render pass being evaluated. A field, so writers can change one member in place; they save the
    /// whole struct before and restore it after their subtree. See <see cref="RenderPassState"/>.
    /// </summary>
    public RenderPassState RenderPass;

    /// <summary>Overlays and the selected or hovered elements an output window asks its preview to draw; see [GetPreviewState].</summary>
    public PreviewOverlayState PreviewOverlay;

    public LegacyParticleSystem LegacyParticleSystem;
    public ParticleSystem ParticleSystem;
}