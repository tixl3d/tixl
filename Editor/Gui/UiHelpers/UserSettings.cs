#nullable enable
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using T3.Core.Animation;
using T3.Core.IO;
using T3.Core.Settings;
using T3.Core.Utils;
using T3.Editor.Compilation;
using T3.Editor.Gui.Hub;
using T3.Editor.Gui.Windows;
using T3.Editor.Gui.Windows.RenderExport;
using T3.Editor.Gui.Windows.TimeLine;
using T3.Editor.UiModel.Helpers;

using T3.Editor.Gui.Windows.OutputSetup;
using T3.Editor.Gui.Interaction.Camera;
using T3.Serialization;

namespace T3.Editor.Gui.UiHelpers;

/// <summary>
/// Saves view layout, currently open node and other user settings 
/// </summary>
///  todo - make internal, make extendable by external packages
public sealed class UserSettings : Settings<UserSettings.ConfigData>
{
    /** Below or above this range the editor becomes unreadable or unusable, and a hand-edited settings file could lock users out. */
    internal const float MinUiScaleFactor = 0.5f;
    internal const float MaxUiScaleFactor = 3f;

    internal UserSettings(bool saveOnQuit) : base("userSettings.json", saveOnQuit: saveOnQuit)
    {
        RemoveDuplicateProjectDirectories();
        ClampUiScaleFactor();
    }

    internal static void ClampUiScaleFactor()
    {
        Config.UiScaleFactor = Math.Clamp(Config.UiScaleFactor, MinUiScaleFactor, MaxUiScaleFactor);
    }

    protected override void OnBeforeSave()
    {
        RemoveDuplicateProjectDirectories();
    }

    /// Duplicated entries make project loading fail on the next start, so they are stripped on load and save.
    private static void RemoveDuplicateProjectDirectories()
    {
        var directories = Config.ProjectDirectories;
        if (directories == null || directories.Count < 2)
            return;

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var keptCount = 0;
        for (var index = 0; index < directories.Count; index++)
        {
            var path = directories[index].Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!seen.Add(path))
                continue;

            directories[keptCount++] = directories[index];
        }

        directories.RemoveRange(keptCount, directories.Count - keptCount);
    }

    /// <summary>
    /// Initializes gated debug logging based on current user settings configuration.
    /// </summary>
    public static void InitializeGatedLogging()
    {
        Log.Gated.Initialize(
            Config.LogAudioDetails,
            Config.LogAudioRenderingDetails,
            Config.LogVideoRenderingDetails);
    }

    public sealed class ConfigData
    {
        /// <summary>
        /// Last saved user view for symbolChildIds.
        /// </summary>
        /// <remarks>
        /// Note that we are using symbolChildId instead of symbol, because we can assume that
        /// symbolChildIds provide more context, e.g. there are many LayerId instances with different
        /// Ids and the user scope might be different.
        /// </remarks>
        //public readonly Dictionary<Guid, CanvasScope> OperatorViewSettings = new();
        public readonly Dictionary<Guid, ImRect> ViewedCanvasAreaForSymbolChildId = new();

        public readonly Dictionary<string, Guid> LastOpsForWindows = new();

        /// <summary>
        /// Operator bookmarks per project, keyed by the project's root symbol. The index is the digit key; each entry
        /// is an instance path of Guids joined by '/', stored as text because Guid lists don't deserialize reliably.
        /// </summary>
        public readonly Dictionary<Guid, string?[]> OperatorBookmarks = new();

        /// <summary>Views of the output window per project, keyed like <see cref="OperatorBookmarks"/>.</summary>
        public readonly Dictionary<Guid, ViewBookmark?[]> ViewBookmarks = new();

        [JsonConverter(typeof(StringEnumConverter))]
        public GraphHoverModes HoverMode = GraphHoverModes.LastValue;

        // Projects
        public List<string> ProjectDirectories = [];
        public bool EnableUsbProjectDetection = true;
        public bool ReopenLastProjectOnStartup = true;

        /// <summary>Sections of the project list in display order. Projects in none of them are listed first.</summary>
        public List<ProjectGroup> ProjectGroups = [];

        /// <summary>When the user last opened each project (UTC), keyed by package id. The project list shows recently used projects first.</summary>
        public Dictionary<Guid, DateTime> ProjectOpenTimes = new();

        /// <summary>Projects switched away from stay loaded for a quick return; older ones are unloaded.</summary>
        public int KeepLoadedProjectCount = 3;

        /// <summary>
        /// Share of the GPU memory budget the driver grants TiXL. Above it, render targets nothing shows are
        /// released; below it, nothing is, so a show that fits never pays for a rebuild.
        /// </summary>
        public int GpuMemoryLimitPercent = 90;

        /// <summary>0 keeps them for as long as their project is loaded, which avoids rebuild hitches.</summary>
        public int ReleaseUnusedRenderTargetsAfterSeconds = 0;

        /// <summary>Folder of the project that was open when the editor closed; empty if it closed in the project hub.</summary>
        public string LastOpenProjectFolder = string.Empty;

        public readonly ToastSettings Toasts = new();

        // UI-Elements
        public bool ShowThumbnails = true;
        public bool ShowMainMenu = true;
        public bool ShowTitleAndDescription = true;
        public bool ShowToolbar = true;
        public bool ShowTimeline = true;
        public bool TimelineFollowsPlayback = true;
        public bool ShowMiniMap = false;
        public bool ShowInteractionOverlay = false;
        public float LayerHeight = 18;

        /// <summary>When true, the Welcome window opens automatically at startup. Toggled from that window.</summary>
        public bool ShowWelcomeOnStartup = true;

        /// <summary>Whether the next launch offers crashes that were never reported.</summary>
        public bool AskToSendCrashReports = true;

        // UI-State
        public float UiScaleFactor = 1;
        public bool FullScreen = false;
        public int WindowLayoutIndex = 0;
        public bool SaveWindowLayoutsWithProjects = true;
        public bool EnableIdleMotion = true;
        public bool SuspendRenderingWhenHidden = true;
        public bool UseVSync = true;

        /// <summary>Caps the short side of outputs sized by their window ("Fill" and aspect presets), e.g. in focus mode on high-res displays.</summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public WindowFillResolutionLimits MaxWindowFillResolution = WindowFillResolutionLimits.Unlimited;

        /** Frames per second to render at with vsync; 0 renders every refresh of the pacing display. */
        public int TargetFrameRate = 0;

        /** Frames the loop may run ahead of the display: 1 for the lowest input latency, 2 to absorb late frames. */
        public int FrameLatency = 1;

        /** Damping and simulations step by the locked frame duration even when a frame was dropped. */
        public bool UseLockedFrameDuration = true;

        public bool EnableKeyboardShortCuts = true;

        /** Whether a connected game controller drives operators like [Gamepad] or the editor (its camera). */
        [JsonConverter(typeof(StringEnumConverter))]
        public InputDeviceUsages GamepadUsage = InputDeviceUsages.Operators;

        public GraphStyles GraphStyle = GraphStyles.Magnetic;

        // Interaction
        public bool WarnBeforeLibEdit = true;
        public bool SmartGroupDragging = false;

        public readonly bool ShowExplicitTextureFormatInOutputWindow = false;
        public bool UseArcConnections = true;
        public bool ResetTimeAfterPlayback;
        public float SnapStrength = 5;
        public ValueEditMethods ValueEditMethod;
        public int ValueEditSmoothing = 6;
        public float ScrollSmoothing = 0.06f;

        public bool UseTouchPadPanning = false;
        public float PanSpeed = 20;

        /// <summary>Opacity of a surface's content previewed over its photo — on the traced quad and on its Board card.</summary>
        public float OutputSetupContentPreviewOpacity = 0.65f;

        /// <summary>Whether the output setup's rect fields read in pixels of what they sit on, or as ratios of it.
        /// The values are stored as ratios either way; this is only how they are shown and typed.</summary>
        public OutputSetupEditUnits OutputSetupEditUnits = OutputSetupEditUnits.Pixels;
        /// <summary>The calibration-photo disc around a reference point, as a share of the canvas height.</summary>
        public float OutputSetupPhotoDiscRadius = 0.05f;

        // Mag Graph
        public bool DisconnectOnUnsnap = true;
        public float MaxCurveRadius = 350;
        public int MaxSegmentCount = 32;
        public bool EnableHorizontalSnapping = true;

        /// <summary>
        /// Below this smoothed mouse speed (screen px/s) dragging ops against a section
        /// border grows the frame, and dragging a border pushes neighbors. 0 disables.
        /// </summary>
        public float SectionSlowResizeSpeed = 20;

        public bool AddSpacesToParameterNames = true;

        public float ClickThreshold = 5; // Increase for high-res display and pen tablets

        /** What the mouse buttons and the wheel do in 3d views. */
        [JsonConverter(typeof(SafeEnumConverter<CameraMouseSchemes>))]
        public CameraMouseSchemes CameraMouseScheme = CameraMouseSchemes.Orbit;
        public bool ShowViewCube = true;

        public float CameraSpeed = 1;

        public bool MiddleMouseButtonZooms = false;

        public FrameStepAmount FrameStepAmount = FrameStepAmount.FrameAt30Fps;

        public bool MouseWheelEditsNeedCtrlKey = true;
        public bool AutoPinAllAnimations = false;

        public readonly float KeyboardScrollAcceleration = 2.5f;

        public bool VariationLiveThumbnails = false;
        public bool VariationHoverPreview = true;

        public bool EditorHoverPreview = true;

        public bool HelpHoverPreview = true;

        public bool ApplyDropdownValuesOnHover = true;

        public bool ShowSkillQuestInHub = true;
        public bool SkillMapShowPlannedTopics = false;
        public bool SkillMapHighlightNewTopics = false;

        /// <summary>Checkout of the skillquest content repository. Empty = auto-discover a "skillquest" folder next to the TiXL checkout.</summary>
        public string SkillQuestRepositoryPath = string.Empty;

        /// <summary>Local clone of the extension registry; Share Project adds new versions of community extensions to its registry.json.</summary>
        public string ExtensionRegistryFolder = string.Empty;

        // Asset Lib
        public bool SyncWithOperatorSelection = true;
        public bool ScrollAssetLibToActive = true;
        
        // Load Save
        public string UserName = UndefinedUserName;
        public bool EnableAutoBackup = true;
        public bool MinimalBackup = true;

        public float GizmoSize = 100;


        /// <summary>Seconds between captures while continuous screenshot mode is active (Ctrl-click the output's screenshot icon).</summary>
        public float ContinuousScreenshotDelay = 5;

        // FileFormats is internal, so this field must be too; JsonProperty keeps it serialized.
        /// <summary>File format used by the output window's screenshot icon. JPG produces much smaller files for sequences.</summary>
        [JsonProperty]
        [JsonConverter(typeof(StringEnumConverter))]
        internal ScreenshotWriter.FileFormats ScreenshotFileFormat = ScreenshotWriter.FileFormats.Png;

        // Timeline
        public float TimeRasterDensity = 1f;

        // Space mouse
        public float SpaceMouseRotationSpeedFactor = 0.3f;
        public float SpaceMouseMoveSpeedFactor = 0.2f;
        public float SpaceMouseDamping = 0.95f;

        /** Whether the SpaceMouse flies the camera (Editor) or drives operators like [SpaceMouse]. */
        [JsonConverter(typeof(StringEnumConverter))]
        public InputDeviceUsages SpaceMouseUsage = InputDeviceUsages.Editor;

        // Game controller camera
        /** Seconds the camera takes to follow the sticks; longer is calmer, e.g. for live demos. */
        public float GamepadCameraSmoothing = 0.4f;

        public float GamepadCameraMoveSpeed = 1f;
        public float GamepadCameraLookSpeed = 1f;
        public bool GamepadCameraInvertLook;

        // Migration-only: these load from existing userSettings.json to preserve
        // the user's last render path counters. Not written back.
        [Obsolete("Migrated to per-symbol RenderSettings in .t3ui")]
        public string? RenderVideoFilePath;
        [Obsolete("Migrated to per-symbol RenderSettings in .t3ui")]
        public string? RenderSequenceFilePath;
        [Obsolete("Migrated to per-symbol RenderSettings in .t3ui")]
        public string? RenderSequenceFileName;
        [Obsolete("Migrated to per-symbol RenderSettings in .t3ui")]
        public string? RenderSequencePrefix;

        // Video-proxy preferences moved to per-project CompositionSettings.ProxyConfig (they travel with the
        // project) — ProxyFormat / ProxyResolution / UseProxyVideos are no longer per-machine user settings.
        // This one stays per-machine: it guards the local disk against proxy generation when space is low.
        public float ProxyMinFreeDiskGb = 5f; // refuse to generate a proxy if the target drive has less free space

        // Profiling and debugging
        public bool EnableFrameProfiling = true;
        public bool KeepTraceForLogMessages = false;
        public bool EnableGCProfiling = false;
        public bool EnableMidiDebugLogging = false;
        public bool ShowOperatorStats = false;
        public int DebugServerPort = 9042;
        
        // Gated Debug Logging
        public bool LogAudioDetails = false;
        public bool LogAudioRenderingDetails = false;
        public bool LogVideoRenderingDetails = false;
        public bool LogPresentationModeChanges = false;

        public CompilerOptions.Verbosity CompileCsVerbosity = CompilerOptions.Verbosity.Minimal;
        public bool CompileOperatorsInProcess = true;

        [JsonConverter(typeof(StringEnumConverter))]
        public TimeFormat.TimeDisplayModes TimeDisplayMode = TimeFormat.TimeDisplayModes.Bars;

        public readonly List<Bookmark> Bookmarks = [];

        public string ColorThemeName = string.Empty;

        // Other

        public string KeyBindingName = string.Empty;

        public bool ExpandSpectrumVisualizerVertically = true;
        public int GridOutputColumnCount = 16;
        //private string _defaultNewProjectDirectory = _defaultProjectFolder;
        //public string DefaultNewProjectDirectory => _defaultNewProjectDirectory ??= _defaultProjectFolder;

        // Rendering Profiling
        public bool ShowRenderProfilingLogs = false;

        private static readonly string _defaultProjectFolder = FileLocations.DefaultProjectFolder;
    }

    public enum ValueEditMethods
    {
        InfinitySlider,
        RadialSlider,
        JogDial,
        ValueLadder,
    }

    public enum GraphHoverModes
    {
        Disabled,
        Live,
        LastValue,
    }

    public enum GraphStyles
    {
        Legacy,
        Magnetic,
    }

    /** Values are the largest short side in pixels; 0 means no limit. */
    public enum WindowFillResolutionLimits
    {
        Unlimited = 0,
        Max720p = 720,
        Max1080p = 1080,
        Max1440p = 1440,
        Max2160p = 2160,
    }

    /** Stored by name. */
    public enum CameraMouseSchemes
    {
        /** Left drag orbits, right drag pans, the wheel zooms. */
        Orbit,

        /** Leaves the left button free; holding the right button flies. */
        Select,
    }

    /** Who an input device drives; Editor means the camera of the output. Stored by name. */
    public enum InputDeviceUsages
    {
        Operators,
        Editor,
        Off,
    }

    internal static bool IsUserNameDefined()
    {
        return !string.IsNullOrEmpty(Config.UserName) && Config.UserName != UndefinedUserName;
    }

    /// <summary>
    /// A valid username suggestion derived from the OS account. Project namespaces embed the username directly
    /// into generated C# source files, so it must already be a valid identifier when it is offered to the user.
    /// </summary>
    internal static string GetDefaultUserName()
    {
        var candidate = Environment.UserName.ToValidClassName("Unknown");
        return candidate == UndefinedUserName || !GraphUtils.IsValidProjectName(candidate)
                   ? "Unknown"
                   : candidate;
    }

    internal const string UndefinedUserName = "unknown";

    internal static Guid GetLastOpenOpForWindow(string windowTitle)
    {
        return Config.LastOpsForWindows.TryGetValue(windowTitle, out var id) ? id : Guid.Empty;
    }

    internal static void SaveLastViewedOpForWindow(string title, Guid opInstanceId)
    {
        Config.LastOpsForWindows[title] = opInstanceId;
    }
    // Rendering Profiling
}