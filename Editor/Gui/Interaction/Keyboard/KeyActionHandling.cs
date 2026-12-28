#nullable enable
using ImGuiNET;
using T3.Editor.Gui.UiHelpers;
using T3.SystemUi;

namespace T3.Editor.Gui.Interaction.Keyboard;

/// <summary>
/// A static class that helps to trigger user actions with assigned keyboard shortcuts  
/// </summary>
internal static class KeyActionHandling
{
    //private static readonly List<KeyBinding> _bindings = [];

    private static bool _initialized;
    private static bool _anyKeysPressed;
    private static bool _arrowKeysClaimedThisFrame;
    private static bool _cameraKeysClaimedThisFrame;

    /** Holds the previous frame's claims, so the result doesn't depend on the order windows are drawn in. */
    internal static bool AreArrowKeysClaimed { get; private set; }

    /** Previous frame's claim, like <see cref="AreArrowKeysClaimed"/>. */
    internal static bool AreCameraKeysClaimed { get; private set; }

    /** Set during the current frame, because the focus shortcut it guards runs after all windows are drawn. */
    internal static bool IsEscapeKeyClaimed { get; private set; }

    /// <summary>
    /// Keeps the arrow keys from reaching graph navigation. Windows that read the arrow keys themselves call this
    /// every frame while they are focused.
    /// </summary>
    internal static void ClaimArrowKeys()
    {
        _arrowKeysClaimedThisFrame = true;
    }

    /// <summary>
    /// Keeps letter keys shared with the WASD camera, such as S for the parameter popover, from reaching the graph.
    /// The camera calls this every frame while it can be steered by keyboard.
    /// </summary>
    internal static void ClaimCameraKeys()
    {
        _cameraKeysClaimedThisFrame = true;
    }

    /// <summary>
    /// Keeps an Esc press that cancelled something in a window from also returning the focus to the graph.
    /// </summary>
    internal static void ClaimEscapeKey()
    {
        IsEscapeKeyClaimed = true;
    }

    internal static void InitializeFrame()
    {
        IsEscapeKeyClaimed = false;
        AreArrowKeysClaimed = _arrowKeysClaimedThisFrame;
        _arrowKeysClaimedThisFrame = false;
        AreCameraKeysClaimed = _cameraKeysClaimedThisFrame;
        _cameraKeysClaimedThisFrame = false;
        OperatorKeyboardCapture.BeginFrame(ImGui.GetIO().WantTextInput);

        if (!_initialized)
        {
            InitializeActionOptions();
            _initialized = true;
        }

        // ImGui's legacy KeysDown[] array was removed in 1.90, so we use TiXL's
        // own KeyHandler state (populated by WndProc) as the source of truth.
        _anyKeysPressed = false;
        var pressedKeys = KeyHandler.PressedKeys;
        for (var index = 0; index < pressedKeys.Count; index++)
        {
            if (!pressedKeys[index])
                continue;

            _anyKeysPressed = true;
            break;
        }
    }

    internal static bool Triggered(this UserActions action)
    {
        if (!_anyKeysPressed || !UserSettings.Config.EnableKeyboardShortCuts)
            return false;
        
        var io = ImGui.GetIO();
        var isKeyboardCapturedByOperator = OperatorKeyboardCapture.CapturedBy != Guid.Empty;

        // Todo: Refactor this with lookup list
        foreach (var binding in KeyMapSwitching.CurrentKeymap.Bindings)
        {
            if (binding.Action != action)
                continue;

            if (!binding.IsContextValid())
                continue;

            // Ctrl combinations are document commands (undo, save) that must keep working while an operator owns the keyboard.
            if (isKeyboardCapturedByOperator && !binding.KeyCombination.Ctrl && !binding.IgnoresOperatorKeyboardCapture)
                continue;

            if (binding.IsTriggered(io))
                return true;
        }

        return false;
    }

    internal static string ListShortcuts(this UserActions action)
    {
        var currentKeymapShortCutsLabelsForActions = KeyMapSwitching.CurrentKeymap.ShortCutsLabelsForActions;
        var index = (int)action;
        if (index >= currentKeymapShortCutsLabelsForActions.Length)
        {
            return string.Empty;
        }

        return currentKeymapShortCutsLabelsForActions[index];
    }

    internal static string ListKeyboardShortcutsForActionWithLabel(this UserActions action)
    {
        var shortCuts = action.ListShortcuts();
        if (string.IsNullOrEmpty(shortCuts))
            return shortCuts;
        
        var prefix = shortCuts.Contains(" and ") ? "Shortcuts: " : "Shortcut: ";
        return prefix + shortCuts;
    }


    internal static Flags GetActionFlags(UserActions action)
    {
        var index = (int)action;
        return index >= _flagsForActions.Length ? Flags.None : _flagsForActions[index];
    }
    
    [Flags]
    public enum Flags
    {
        None = 0,
        NeedsWindowFocus = 1 << 1,
        NeedsWindowHover = 1 << 2,
        RemainActiveWhenItemActive = 1<<3,  // Most shortcuts should be disabled when some input item is active, which few exceptions like WASD camera short cuts 
        KeyPressOnly = 1 << 4,
        KeyHoldOnly = 1 << 5,

        /** Timeline controls must keep working while drawing with an operator like [Sketch]. */
        IgnoresOperatorKeyboardCapture = 1 << 6,
    }

    /// <summary>
    /// Register special flags for user actions
    /// </summary>
    private static void InitializeActionOptions()
    {
        RegisterActionsFlags(UserActions.Save, Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.Exit, Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.FocusSelection, Flags.NeedsWindowHover | Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.Duplicate, Flags.NeedsWindowFocus);
        RegisterActionsFlags(UserActions.DuplicateWithConnections, Flags.NeedsWindowFocus);
        RegisterActionsFlags(UserActions.DeleteSelection, Flags.NeedsWindowFocus);
        RegisterActionsFlags(UserActions.DeleteSelectionAndConnections, Flags.NeedsWindowFocus);
        RegisterActionsFlags(UserActions.CopyToClipboard, Flags.NeedsWindowFocus);
        RegisterActionsFlags(UserActions.PasteFromClipboard, Flags.NeedsWindowFocus);
        RegisterActionsFlags(UserActions.PasteValues, Flags.NeedsWindowFocus);
        RegisterActionsFlags(UserActions.Undo, Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.Redo, Flags.KeyPressOnly);

        // Playback controls
        const Flags playback = Flags.IgnoresOperatorKeyboardCapture;
        RegisterActionsFlags(UserActions.PlaybackForward, playback | Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.PlaybackForwardHalfSpeed, playback | Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.PlaybackBackwards, playback | Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.PlaybackNextFrame, playback);
        RegisterActionsFlags(UserActions.PlaybackPreviousFrame, playback);
        RegisterActionsFlags(UserActions.PlaybackStop, playback | Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.PlaybackToggle, playback | Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.PlaybackJumpBack, playback);
        RegisterActionsFlags(UserActions.PlaybackJumpToNextKeyframe, playback);
        RegisterActionsFlags(UserActions.PlaybackJumpToPreviousKeyframe, playback);
        RegisterActionsFlags(UserActions.PlaybackJumpToEndTime, playback);
        RegisterActionsFlags(UserActions.PlaybackJumpToStartTime, playback | Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.PlaybackScrubTime, playback | Flags.KeyHoldOnly);
        RegisterActionsFlags(UserActions.ToggleIdleMotion, Flags.KeyPressOnly);

        // Timeline actions
        RegisterActionsFlags(UserActions.InsertKeyframe, Flags.NeedsWindowFocus | Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.SetStartTime, Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.SetEndTime, Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.TapBeatSync, Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.TapBeatSyncMeasure, Flags.KeyPressOnly);

        // Graph window actions
        RegisterActionsFlags(UserActions.ToggleDisabled, Flags.NeedsWindowFocus);
        RegisterActionsFlags(UserActions.ToggleBypassed, Flags.NeedsWindowFocus);
        RegisterActionsFlags(UserActions.Disconnect, Flags.NeedsWindowFocus);
        RegisterActionsFlags(UserActions.SelectConnectedInputs, Flags.NeedsWindowFocus | Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.PinToOutputWindow, Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.ShowInGraph, Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.ToggleOutputSetup, Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.ToggleFocusMode, Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.FocusGraphWindow, Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.DisplayImageAsBackground, Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.ClearBackgroundImage, Flags.NeedsWindowFocus);

        RegisterActionsFlags(UserActions.AddSection, Flags.NeedsWindowFocus | Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.AddComment, Flags.NeedsWindowFocus);
        RegisterActionsFlags(UserActions.OpenOperator, Flags.NeedsWindowFocus);
        RegisterActionsFlags(UserActions.CloseOperator, Flags.NeedsWindowFocus);
        //RegisterActionsFlags(UserActions.RenameChild, Flags.NeedsWindowFocus);
        RegisterActionsFlags(UserActions.EditParameter, Flags.KeyPressOnly);

        for (var index = 0; index < 10; index++)
        {
            RegisterActionsFlags(UserActions.SelectOperatorBookmark0 + index, Flags.NeedsWindowFocus | Flags.KeyPressOnly);
            RegisterActionsFlags(UserActions.SetOperatorBookmark0 + index, Flags.NeedsWindowFocus | Flags.KeyPressOnly);
            RegisterActionsFlags(UserActions.ApplyViewBookmark0 + index, Flags.NeedsWindowFocus | Flags.KeyPressOnly);
            RegisterActionsFlags(UserActions.SetViewBookmark0 + index, Flags.NeedsWindowFocus | Flags.KeyPressOnly);
        }

        // Camera controls
        RegisterActionsFlags(UserActions.CameraLeft, Flags.NeedsWindowHover | Flags.KeyHoldOnly | Flags.RemainActiveWhenItemActive);
        RegisterActionsFlags(UserActions.CameraRight, Flags.NeedsWindowHover | Flags.KeyHoldOnly | Flags.RemainActiveWhenItemActive);
        RegisterActionsFlags(UserActions.CameraForward, Flags.NeedsWindowHover | Flags.KeyHoldOnly | Flags.RemainActiveWhenItemActive);
        RegisterActionsFlags(UserActions.CameraBackward, Flags.NeedsWindowHover | Flags.KeyHoldOnly | Flags.RemainActiveWhenItemActive);
        RegisterActionsFlags(UserActions.CameraUp, Flags.NeedsWindowHover | Flags.KeyHoldOnly | Flags.RemainActiveWhenItemActive);
        RegisterActionsFlags(UserActions.CameraDown, Flags.NeedsWindowHover | Flags.KeyHoldOnly | Flags.RemainActiveWhenItemActive);
        
        // Camera reset and focus
        RegisterActionsFlags(UserActions.CameraReset, Flags.NeedsWindowHover | Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.CameraFocusSelection, Flags.NeedsWindowHover);
        RegisterActionsFlags(UserActions.CameraLookAtSelection, Flags.NeedsWindowHover | Flags.NeedsWindowFocus | Flags.KeyPressOnly);
        RegisterActionsFlags(UserActions.CameraToggleOrthographic, Flags.NeedsWindowHover | Flags.NeedsWindowFocus | Flags.KeyPressOnly);

        RegisterActionsFlags(UserActions.RenderAnimation, Flags.KeyPressOnly);

        return;

        void RegisterActionsFlags(UserActions action, Flags flags)
        {
            var index = (int)action;
            if (index >= _flagsForActions.Length)
            {
                Log.Warning($"Action index {index} for {action} exceeds expected max index {_flagsForActions.Length}");
                return;
            }

            _flagsForActions[index] = flags;
        }
    }


    private const int UserActionsCount = (int)UserActions.__Count;
    private static readonly Flags[] _flagsForActions = new Flags[UserActionsCount];
}