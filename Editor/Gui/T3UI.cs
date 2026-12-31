#nullable enable
using ImGuiNET;
using T3.IoServices;
using T3.Core.Animation;
using T3.Core.Operator;
using T3.Core.Resource.Assets;
using T3.Core.DataTypes.DataSet;
using T3.Editor.Gui.Dialog;
using T3.Editor.Gui.Dialogs;
using T3.Editor.Gui.Interaction;
using T3.Editor.Gui.Interaction.Keyboard;
using T3.Editor.Gui.Interaction.Timing;
using T3.Editor.Gui.MagGraph.Interaction.KeyboardEditing;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.Gui.Window;
using T3.Editor.Gui.Windows.Layouts;
using T3.Editor.Gui.Windows.Output;
using T3.Editor.Gui.Windows.RenderExport;
using T3.Editor.UiModel;
using T3.Editor.UiModel.Commands;
using T3.Editor.UiModel.Helpers;
using T3.Editor.UiModel.ProjectHandling;
using T3.IoServices.Midi;

namespace T3.Editor.Gui;

public static partial class T3Ui
{
    internal static void InitializeEnvironment()
    {
        ExampleSymbolLinking.UpdateExampleLinks();

        Playback.Current = DefaultTimelinePlayback;
        ThemeHandling.Initialize();
        OperatorEditCommand.RegisterAsOperatorUndoHandler();
        AssetRegistry.SymbolReferencesRewritten += FlagSymbolForSaving;
    }

    /** Asset moves rewrite input values directly in the symbols; without this they would not be saved. */
    private static void FlagSymbolForSaving(Guid symbolId)
    {
        if (SymbolUiRegistry.TryGetSymbolUi(symbolId, out var symbolUi))
            symbolUi.FlagAsModified();
    }

    internal static readonly Playback DefaultTimelinePlayback = new();
    internal static readonly BeatTimingPlayback DefaultBeatTimingPlayback = new();

    /// <summary>
    /// This a bad workaround to defer some ui actions until we have completed
    /// window initialization, so they are not discarded by the setup process.
    /// </summary>
    private static bool IsWindowLayoutComplete() => ImGui.GetFrameCount() > 2;

    private static void TriggerGlobalActionsFromKeyBindings()
    {
        if (UserActions.Undo.Triggered())
        {
            UndoRedoStack.Undo();
        }
        else if (UserActions.Redo.Triggered())
        {
            UndoRedoStack.Redo();
        }
        else if (UserActions.Save.Triggered())
        {
            SaveInBackground(saveAll: false);
        }
        else if (UserActions.Exit.Triggered())
        {
            if (!IsCurrentlySaving)
                ExitDialog.ShowNextFrame();
        }
        else if (UserActions.ToggleAllUiElements.Triggered())
        {
            UiConfig.ToggleAllUiElements();
        }
        else if (UserActions.SearchGraph.Triggered())
        {
            _searchDialog.ShowNextFrame();
        }
        else if (UserActions.ToggleFullscreen.Triggered())
        {
            UserSettings.Config.FullScreen = !UserSettings.Config.FullScreen;
        }
        else if (UserActions.ToggleFocusMode.Triggered())
            UiConfig.ToggleFocusMode();
        else if (UserActions.ShowInGraph.Triggered())
        {
            if (OutputWindow.TryGetPrimaryOutputWindow(out var outputWindow))
            {
                outputWindow.Pinning.ShowInGraph();
            }
        }
        else if (UserActions.ToggleOutputSetup.Triggered())
        {
            if (OutputWindow.TryGetPrimaryOutputWindow(out var outputWindow))
                outputWindow.ToggleSetupMode();
        }
        else if (UserActions.DisplayImageAsBackground.Triggered())
        {
            ToggleOutputAsGraphBackground();
        }
        else if (UserActions.ToggleIdleMotion.Triggered())
        {
            UserSettings.Config.EnableIdleMotion = !UserSettings.Config.EnableIdleMotion;
            ActionToast.Show(UserSettings.Config.EnableIdleMotion ? "{Idle motion on}" : "{Idle motion off}");
        }
        else if (UserActions.FocusGraphWindow.Triggered())
        {
            FocusGraphWindowOfFocusedProject();
        }
    }

    /// <summary>
    /// Must run before the windows are drawn: an Esc press closes text inputs, popups and the parameter popover
    /// within the same frame, so afterward it no longer shows that the key was already used.
    /// </summary>
    private static void CheckIfEscapeCouldCancelSomething()
    {
        _couldEscapeCancelSomething = ImGui.IsAnyItemActive()
                                      || ImGui.IsPopupOpen(string.Empty, ImGuiPopupFlags.AnyPopupId | ImGuiPopupFlags.AnyPopupLevel)
                                      || ParameterPopover.IsOpen;
    }

    /// <summary>
    /// Brings the keyboard focus back to the graph from any other window, unless the shortcut was used to cancel
    /// something there. Operators that capture the keyboard (like [Sketch]) keep the key, too.
    /// </summary>
    private static void FocusGraphWindowOfFocusedProject()
    {
        if (_couldEscapeCancelSomething || KeyActionHandling.IsEscapeKeyClaimed || ImGui.IsAnyMouseDown())
            return;

        var focusedProjectView = ProjectView.Focused;
        if (focusedProjectView == null)
            return;

        foreach (var graphWindow in GraphWindow.GraphWindowInstances)
        {
            if (graphWindow.ProjectView != focusedProjectView)
                continue;

            if (Gui.Windows.Window.FocusedWindow != graphWindow)
                graphWindow.RequestWindowFocus();

            return;
        }
    }

    /// <summary>
    /// Shows what the output window displays (or the selected operator in layouts without one) behind the graph,
    /// or clears the background if one is shown.
    /// </summary>
    private static void ToggleOutputAsGraphBackground()
    {
        var projectView = ProjectView.Focused;
        if (projectView == null)
            return;

        if (projectView.GraphImageBackground.IsActive)
        {
            projectView.GraphImageBackground.ClearBackground();
            ActionToast.Show("{Graph background cleared}");
            return;
        }

        Instance? instance = null;
        if (OutputWindow.TryGetPrimaryOutputWindow(out var outputWindow))
            outputWindow.Pinning.TryGetPinnedOrSelectedInstance(out instance, out _);

        instance ??= projectView.NodeSelection.GetFirstSelectedInstance();
        if (instance == null)
            return;

        projectView.SetBackgroundOutput(instance);
        ActionToast.Show("{Graph background shows " + instance.Symbol.Name + "}   ["
                         + UserActions.DisplayImageAsBackground.ListShortcuts() + "] to clear");
    }

    /// <summary>
    /// Statistics method for debug purpose
    /// </summary>
    // private static void CountSymbolUsage()
    // {
    //     var counts = new Dictionary<Symbol, int>();
    //     foreach (var s in EditorSymbolPackage.AllSymbols)
    //     {
    //         foreach (var child in s.Children.Values)
    //         {
    //             counts.TryAdd(child.Symbol, 0);
    //             counts[child.Symbol]++;
    //         }
    //     }
    //
    //     foreach (var (s, c) in counts.OrderBy(c => counts[c.Key]).Reverse())
    //     {
    //         Log.Debug($"{s.Name} - {s.Namespace}  {c}");
    //     }
    // }

    //@imdom: needs clarification how to handle osc data disconnection on shutdown
    // public void Dispose()
    // {
    //     GC.SuppressFinalize(this);
    //     OscDataRecording.Dispose();
    // }

    internal static bool MouseWheelFieldHovered { private get; set; }

    internal static bool MouseWheelFieldWasHoveredLastFrame { get; private set; }
    internal static bool DragFieldHovered { private get; set; }
    internal static bool DragFieldWasHoveredLastFrame { get; private set; }

    internal const string FloatNumberFormat = "{0:F2}";

    // ReSharper disable once InconsistentlySynchronizedField

    internal static float UiScaleFactor { get; set; } = 1;
    internal static bool IsAnyPopupOpen => !string.IsNullOrEmpty(FrameStats.Last.OpenedPopUpName);

    internal static readonly MidiDataRecording MidiDataRecording = new(DataRecording.ActiveRecordingSet);
    internal static readonly OscDataRecording OscDataRecording = new(DataRecording.ActiveRecordingSet);

    private static readonly UserNameDialog _userNameDialog = new();
    internal static readonly AboutDialog AboutDialog = new();
    private static readonly SearchDialog _searchDialog = new();
    internal static readonly NewProjectDialog NewProjectDialog = new();
    internal static readonly ShareProjectDialog ShareProjectDialog = new();
    internal static readonly RestoreBackupDialog RestoreBackupDialog = new();
    internal static readonly RenameProjectDialog RenameProjectDialog = new();
    internal static readonly ChangeUserNameDialog ChangeUserNameDialog = new();
    internal static readonly ProjectPropertiesDialog ProjectPropertiesDialog = new();
    private static readonly CouldNotLoadProjectDialog _couldNotLoadProjectDialog = new();
    private static readonly MissingOperatorsDialog _missingOperatorsDialog = new();
    private static readonly SendCrashReportsDialog _sendCrashReportsDialog = new();
    internal static readonly ShareSessionDialog ShareSessionDialog = new();
    internal static readonly ExitDialog ExitDialog = new();
    private static readonly List<EditableSymbolProject> _modifiedProjects = new();
    private static bool _couldEscapeCancelSomething;

    [Flags]
    public enum EditingFlags
    {
        None = 0,
        ExpandVertically = 1 << 1,
        PreventMouseInteractions = 1 << 2,
        PreventZoomWithMouseWheel = 1 << 3,
        PreventPanningWithMouse = 1 << 4,
        AllowHoveredChildWindows = 1 << 5,
    }

    internal static bool UseVSync
    {
        get => UserSettings.Config.UseVSync;
        set => UserSettings.Config.UseVSync = value;
    }

    /// <summary>Whether this frame waits for the display. <see cref="UseVSync"/> holds the user's setting; an export
    /// that steps playback overrides it because waiting would only slow the file down.</summary>
    internal static bool IsPacedByDisplay => UseVSync && !RenderProcess.IsSteppingPlayback;
}