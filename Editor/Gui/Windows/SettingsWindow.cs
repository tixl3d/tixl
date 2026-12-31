using System.IO;
using ImGuiNET;
using T3.Core.DataTypes.Vector;
using T3.IoServices;
using T3.Core.IO;
using T3.Core.Settings;
using T3.Core.SystemUi;
using T3.Core.Utils;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Interaction.Camera;
using T3.Editor.Gui.Interaction.Keyboard;
using T3.Editor.Gui.Interaction.Midi;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.Skills.Training;
using T3.Editor.UiModel.Helpers;
using T3.IoServices.Midi;

namespace T3.Editor.Gui.Windows;

[HelpUiID("Settings")]
internal sealed partial class SettingsWindow : Window
{
    internal SettingsWindow()
    {
        Config.Title = "Settings";
    }

    private enum Categories
    {
        Interface,
        Theme,
        Projects,
        Rendering,
        Audio,
        Midi,
        InputDevices,
        Keyboard,
        Extensions,
        Diagnostics,
    }

    private Categories _activeCategory;
    /** All categories share one content panel, so its scroll offset would otherwise carry over. */
    private bool _scrollContentToTop;
    /** The username field edits this draft; <see cref="Dialogs.ChangeUserNameDialog"/> commits it to the settings. */
    private string _pendingUserName = string.Empty;

    /// <summary>Selects a category by its enum name; used by the debug bridge.</summary>
    internal bool TrySelectCategory(string name)
    {
        if (!Enum.TryParse<Categories>(name, true, out var category))
            return false;

        SelectCategory(category);
        return true;
    }

    /// <summary>Shows the window on the Projects category, e.g. to edit the project folders.</summary>
    internal void ShowProjectsCategory()
    {
        Config.Visible = true;
        SelectCategory(Categories.Projects);
        RequestWindowFocus();
    }

    /// <summary>Shows the window on the Extensions category, e.g. to install the package of missing operators.</summary>
    internal void ShowExtensionsCategory()
    {
        Config.Visible = true;
        SelectCategory(Categories.Extensions);
        RequestWindowFocus();
    }

    private void SelectCategory(Categories category)
    {
        if (category == Categories.Projects)
            _pendingUserName = UserSettings.Config.UserName;

        if (category == _activeCategory)
            return;

        _activeCategory = category;
        _scrollContentToTop = true;
    }

    /// <summary>
    /// Pinned to the bottom of the sidebar and inset like the category labels: the settings folder button, and below
    /// it a restart button while a changed setting waits for a restart, so such settings don't each need their own.
    /// </summary>
    private static void DrawSidebarFooter()
    {
        var scale = T3Ui.UiScaleFactor;
        var frameHeight = ImGui.GetFrameHeight();
        var labelX = ImGui.GetCursorStartPos().X + SidebarLabelInset * scale;
        var bottomY = ImGui.GetWindowHeight() - 8 * scale;

        if (EditorRestart.IsRequired)
        {
            var buttonHeight = CustomComponents.GetCtaButtonSize(RestartLabel, Icon.None, Fonts.FontBold).Y;
            bottomY -= buttonHeight;
            ImGui.SetCursorPos(new Vector2(labelX, bottomY));
            if (CustomComponents.DrawCtaButton(RestartLabel, Icon.None, UiColors.ForegroundFull, UiColors.StatusActivated, Color.Transparent, Fonts.FontBold))
                _restartFailed = !EditorRestart.TrySaveAndRestart();

            if (_restartFailed)
                CustomComponents.TooltipForLastItem(UiColors.StatusAttention, "TiXL could not restart itself. Please restart it manually.");
            else
                CustomComponents.TooltipForLastItem("Saves and restarts TiXL to apply:", EditorRestart.RequiringSettings);

            bottomY -= 4 * scale;
        }

        // The icon sits centered in its frame-sized button; shifted so the glyph lines up with the labels.
        ImGui.SetCursorPos(new Vector2(labelX - (frameHeight - Icons.FontSize) * 0.5f, bottomY - frameHeight));
        if (CustomComponents.TransparentIconButton(Icon.FolderOpen, new Vector2(frameHeight, frameHeight)))
            CoreUi.Instance.OpenWithDefaultApplication(FileLocations.SettingsDirectory);
        CustomComponents.TooltipForLastItem("Open the settings folder", FileLocations.SettingsDirectory);
    }

    protected override void DrawContent()
    {
        var changed = false;
        var projectSettingsChanged = false;

        NavigationSidebar.BeginLayout();

        NavigationSidebar.BeginColumn("categories", 120);
        {
            foreach (var category in Enum.GetValues<Categories>())
            {
                var name = category == Categories.Midi
                               ? "Midi & OSC"
                               : CustomComponents.HumanReadablePascalCase(Enum.GetName(category));
                if (NavigationSidebar.Item(name, _activeCategory == category))
                    SelectCategory(category);
            }

            DrawSidebarFooter();
        }
        NavigationSidebar.EndColumn();

        NavigationSidebar.BeginContentPanel(CategoryTitle(_activeCategory), this,
                                            _activeCategory == Categories.Extensions ? _drawExtensionsHeaderTools : null);
        {
            if (_scrollContentToTop)
            {
                ImGui.SetScrollY(0);
                _scrollContentToTop = false;
            }

            FormInputs.SetIndentToParameters();
            switch (_activeCategory)
            {
                case Categories.Interface:
                    FormInputs.SetIndentToLeft();

                    FormInputs.AddVerticalSpace();
                    FormInputs.SetIndentToParameters();
                    changed |= FormInputs.AddFloat("UI Scale",
                                                   ref UserSettings.Config.UiScaleFactor,
                                                   UserSettings.MinUiScaleFactor, UserSettings.MaxUiScaleFactor, 0.01f, true, true,
                                                   "The global scale of all rendered UI in the application",
                                                   UserSettings.Defaults.UiScaleFactor);

                    changed |= FormInputs.AddEnumDropdown(ref UserSettings.Config.ValueEditMethod,
                                                          "Value input method",
                                                          "The control that pops up when dragging on a number value"
                                                         );

                    changed |= FormInputs.AddInt("Value input smoothing",
                                                 ref UserSettings.Config.ValueEditSmoothing,
                                                 0, 20, 0.1f,
                                                 """
                                                 Smoothes the result of value edit controllers. 
                                                 This introduces a delay but might look more conformable to the audience
                                                 of a live performance.
                                                 """,
                                                 UserSettings.Defaults.ValueEditSmoothing);
                    FormInputs.AddVerticalSpace();
                    FormInputs.SetIndentToParameters();
                    FormInputs.AddSectionSubHeader("Graph style");

                    changed |= FormInputs.AddEnumDropdown(ref UserSettings.Config.GraphStyle,
                                                          "Graph Style",
                                                          """
                                                          Allows to switch between different graphical representations.
                                                          This also will affect usability and performance. To make this change effective, you need to go back to the projects hub and open your project again. 
                                                          """, UserSettings.Defaults.GraphStyle
                                                         );

                    if (UserSettings.Config.GraphStyle == UserSettings.GraphStyles.Magnetic)
                    {
                        changed |= FormInputs.AddCheckBox("Snap horizontally",
                                                          ref UserSettings.Config.EnableHorizontalSnapping,
                                                          """
                                                          Snap horizontally to ops above or below. 
                                                          This can be useful because connections of vertically aligned operators will avoid overlapping.  
                                                          """,
                                                          UserSettings.Defaults.EnableHorizontalSnapping);

                        changed |= FormInputs.AddFloat("Connection radius",
                                                       ref UserSettings.Config.MaxCurveRadius,
                                                       0.0f, 1000f, 1f, true, true,
                                                       "Controls the roundness of curve lines",
                                                       UserSettings.Defaults.MaxCurveRadius);
                        changed |= FormInputs.AddInt("Connection segments",
                                                     ref UserSettings.Config.MaxSegmentCount, 1, 100, 1f,
                                                     "Controls the number of segments used to draw connections between operators.",
                                                     UserSettings.Defaults.MaxSegmentCount);
                    }
                    else
                    {
                        changed |= FormInputs.AddCheckBox("Use arc connections",
                                                          ref UserSettings.Config.UseArcConnections,
                                                          "Affects the shape of the connections between your operators",
                                                          UserSettings.Defaults.UseArcConnections);

                        changed |= FormInputs.AddCheckBox("Drag snapped nodes",
                                                          ref UserSettings.Config.SmartGroupDragging,
                                                          "An experimental features that will drag neighbouring snapped operators",
                                                          UserSettings.Defaults.SmartGroupDragging);

                        changed |= FormInputs.AddCheckBox("Show Graph thumbnails",
                                                          ref UserSettings.Config.ShowThumbnails, null,
                                                          UserSettings.Defaults.ShowThumbnails);

                        changed |= FormInputs.AddCheckBox("Show nodes thumbnails when hovering",
                                                          ref UserSettings.Config.EditorHoverPreview, null,
                                                          UserSettings.Defaults.EditorHoverPreview);
                    }

                    FormInputs.AddVerticalSpace();

                    changed |= FormInputs.AddFloat("Scroll smoothing",
                                                   ref UserSettings.Config.ScrollSmoothing,
                                                   0.0f, 0.2f, 0.01f, true, true,
                                                   null,
                                                   UserSettings.Defaults.ScrollSmoothing);

                    changed |= FormInputs.AddFloat("Click threshold",
                                                   ref UserSettings.Config.ClickThreshold,
                                                   0.0f, 10f, 0.1f, true, true,
                                                   "The threshold in pixels until a click becomes a drag. Adjusting this might be useful for stylus input",
                                                   UserSettings.Defaults.ClickThreshold);

                    changed |= FormInputs.AddFloat("Gizmo size",
                                                   ref UserSettings.Config.GizmoSize,
                                                   0.0f, 200f, 0.01f, true, true, "Size of the transform gizmo in 3d views",
                                                   UserSettings.Defaults.GizmoSize);

                    changed |= FormInputs.AddCheckBox("Enable keyboard shortcut",
                                                      ref UserSettings.Config.EnableKeyboardShortCuts,
                                                      "This might prevent unintended user interactions while live performing with [KeyInput] operators.",
                                                      UserSettings.Defaults.EnableKeyboardShortCuts);

                    changed |= FormInputs.AddCheckBox("Display names with spaces",
                                                      ref UserSettings.Config.AddSpacesToParameterNames,
                                                      """
                                                      Developers use PascalCase (XAxisValue) when coding. Turn this on to display those names with spaces (X Axis Value) for easier reading.
                                                      """,
                                                      UserSettings.Defaults.AddSpacesToParameterNames);

                    changed |= FormInputs.AddCheckBox("Apply dropdown values on hover",
                                                      ref UserSettings.Config.ApplyDropdownValuesOnHover,
                                                      "Preview a value while hovering its entry in an open parameter dropdown. Turn this off to avoid unintended changes while live performing.",
                                                      UserSettings.Defaults.ApplyDropdownValuesOnHover);

                    changed |= FormInputs.AddCheckBox("Show action notifications",
                                                      ref UserSettings.Config.Toasts.Enabled,
                                                      "Short messages in the menu bar that tell what a keyboard shortcut did, and tips about related shortcuts.",
                                                      UserSettings.Defaults.Toasts.Enabled);

                    FormInputs.ApplyIndent();
                    if (ImGui.Button("Show Tips Again"))
                    {
                        ActionToast.ResetTips();
                        changed = true;
                    }

                    FormInputs.AddVerticalSpace();
                    FormInputs.AddSectionSubHeader("Input");

                    changed |= FormInputs.AddCheckBox("Always use touchpad panning",
                                                      ref UserSettings.Config.UseTouchPadPanning,
                                                      """
                                                      Two fingers pan the graph and timeline views, and a pinch zooms them.
                                                      A trackpad is recognized on its own, so this is only needed for a
                                                      device that scrolls in whole steps and is not detected as one.
                                                      """,
                                                      UserSettings.Defaults.UseTouchPadPanning);

                    changed |= FormInputs.AddEnumDropdown(ref UserSettings.Config.CameraMouseScheme,
                                                          "Camera control",
                                                          CameraMouseSchemeTexts.AllDescriptions,
                                                          UserSettings.Defaults.CameraMouseScheme,
                                                          CameraMouseSchemeTexts.GetLabel);

                    FormInputs.AddVerticalSpace();
                    FormInputs.AddSectionSubHeader("Timeline");

                    changed |= FormInputs.AddFloat("Grid density",
                                                   ref UserSettings.Config.TimeRasterDensity,
                                                   0.0f, 10f, 0.01f, true, true,
                                                   "Density/opacity of the marks (time or beat) at the bottom of the timeline",
                                                   UserSettings.Defaults.TimeRasterDensity);

                    changed |= FormInputs.AddFloat("Snap strength",
                                                   ref UserSettings.Config.SnapStrength,
                                                   0.0f, 0.2f, 0.01f, true, true,
                                                   "Controls the distance until items such as keyframes snap in the timeline",
                                                   UserSettings.Defaults.SnapStrength);
                    changed |= FormInputs.AddCheckBox("Reset time after playback",
                                                      ref UserSettings.Config.ResetTimeAfterPlayback,
                                                      "After the playback is halted, the time will reset to the moment when the playback began. This feature proves beneficial for iteratively reviewing animations without requiring manual rewinding.",
                                                      UserSettings.Defaults.ResetTimeAfterPlayback);

                    changed |= FormInputs.AddCheckBox("Follow playback time",
                                                      ref UserSettings.Config.TimelineFollowsPlayback,
                                                      "While playing, the timeline scrolls along once the time marker approaches the view's edge, keeping it visible.",
                                                      UserSettings.Defaults.TimelineFollowsPlayback);

                    FormInputs.AddVerticalSpace();
                    FormInputs.AddSectionSubHeader("Output");
                    changed |= FormInputs.AddFloat("Sequential screenshots",
                                                   ref UserSettings.Config.ContinuousScreenshotDelay,
                                                   0.1f, 60f, 0.1f, true, true,
                                                   "Seconds between captures when continuous screenshot mode is active. " + KeyCombination.CtrlLabel + "-click the screenshot icon in the output window to start it.",
                                                   UserSettings.Defaults.ContinuousScreenshotDelay);

                    FormInputs.AddVerticalSpace();
                    FormInputs.AddSectionSubHeader("Skill Quest");
                    FormInputs.SetIndentToLeft();
                    changed |= FormInputs.AddCheckBox("Show Skill Quest in Hub",
                                                      ref UserSettings.Config.ShowSkillQuestInHub,
                                                      null,
                                                      UserSettings.Defaults.ShowSkillQuestInHub);

                    FormInputs.AddVerticalSpace();
                    FormInputs.ApplyIndent();
                    if (ImGui.Button("Reset Skills Progress"))
                        SkillTraining.ResetProgress();

                    FormInputs.SetIndentToLeft();
                    FormInputs.AddVerticalSpace();

                    FormInputs.AddVerticalSpace();
                    FormInputs.AddSectionSubHeader("Advanced options");

                    changed |= FormInputs.AddCheckBox("Editing values with mousewheel needs " + KeyCombination.CtrlLabel + " key",
                                                      ref UserSettings.Config.MouseWheelEditsNeedCtrlKey,
                                                      "In parameter window you can edit numeric values by using the mouse wheel. This setting will prevent accidental modifications while scrolling because by using " + KeyCombination.CtrlLabel + " key for activation.",
                                                      UserSettings.Defaults.MouseWheelEditsNeedCtrlKey);

                    changed |= FormInputs.AddCheckBox("Balance soundtrack visualizer",
                                                      ref UserSettings.Config.ExpandSpectrumVisualizerVertically,
                                                      "If true, changes the visualized pitch's logarithmic scale from base 'e' to base 10.\nLower frequencies will become more visible, making the frequency spectrum\n appear more \"balanced\"",
                                                      UserSettings.Defaults.ExpandSpectrumVisualizerVertically);
                    FormInputs.AddVerticalSpace();
                    changed |= FormInputs.AddCheckBox("Middle mouse button zooms canvas",
                                                      ref UserSettings.Config.MiddleMouseButtonZooms,
                                                      "This can be useful if you're working with tablets or other input devices that lack a mouse wheel.",
                                                      UserSettings.Defaults.MiddleMouseButtonZooms);

                    changed |= FormInputs.AddCheckBox("Suspend invalidation of inactive time clips",
                                                      ref CoreSettings.Config.TimeClipSuspending,
                                                      "An experimental optimization that avoids dirty flag evaluation of graph behind inactive TimeClips. This is only relevant for very complex projects and multiple parts separated by timelines.",
                                                      CoreSettings.Defaults.TimeClipSuspending);

                    changed |= FormInputs.AddCheckBox("Warn before Lib modifications",
                                                      ref UserSettings.Config.WarnBeforeLibEdit,
                                                      "This warning pops up when you attempt to enter an Operator that ships with the application.\n" +
                                                      "If unsure, this is best left checked.",
                                                      UserSettings.Defaults.WarnBeforeLibEdit);
                    break;
                case Categories.Theme:
                    FormInputs.AddVerticalSpace();

                    ColorThemeEditor.DrawEditor();
                    break;

                case Categories.Projects:
                {
                    CustomComponents
                       .HelpText("These are global settings. Also see the Composition Settings window.");
                    FormInputs.AddVerticalSpace();

                    var projectDirectories = UserSettings.Config.ProjectDirectories ??= new List<string>();
                    var projectDirectoriesChanged = FormInputs.AddFolderList("Project Directories",
                                                                             projectDirectories,
                                                                             """
                                                                             List of top-level directories that are scanned for projects.

                                                                             This can be useful to manage your projects on multiple external drives or repositories.

                                                                             Changes require a restart.
                                                                             """
                                                                            );
                    if (projectDirectoriesChanged)
                    {
                        changed = true;
                        EditorRestart.Require("Project Directories");
                    }

                    FormInputs.AddVerticalSpace();
                    FormInputs.SetIndentToLeft();
                    changed |= FormInputs.AddCheckBox("Detect Projects on USB",
                                                      ref UserSettings.Config.EnableUsbProjectDetection,
                                                      """
                                                      When enabled, connected USB drives will be monitored for projects in the "TiXLProjects" folder.
                                                      This can be useful in cases where you want to work on projects from removable media.
                                                      """,
                                                      true
                                                     );

                    FormInputs.SetIndentToParameters();
                    FormInputs.AddVerticalSpace();
                    var userNameWasValid = GraphUtils.IsValidProjectName(_pendingUserName);
                    FormInputs.AddStringInput("UserName",
                                              ref _pendingUserName,
                                              "Nickname",
                                              userNameWasValid
                                                  ? null
                                                  : GraphUtils.InvalidIdentifierWarning,
                                              """
                                              Enter your nickname to group your projects into a namespace.
                                              It becomes part of the C# namespace of new projects.
                                              """,
                                              UserSettings.GetDefaultUserName());

                    if (_pendingUserName != UserSettings.Config.UserName && GraphUtils.IsValidProjectName(_pendingUserName))
                    {
                        FormInputs.ApplyIndent();
                        if (ImGui.Button("Change Username..."))
                            T3Ui.ChangeUserNameDialog.ShowNextFrame(_pendingUserName);
                    }

                    FormInputs.SetIndentToLeft();

                    changed |= FormInputs.AddCheckBox("Enable Backup",
                                                      ref UserSettings.Config.EnableAutoBackup,
                                                      $"""
                                                       Save backups of your projects every {AutoBackup.AutoBackup.SecondsBetweenSaves / 60} min. Backup files will be thinned out so fewer backups are kept the older they are.
                                                       The total number of files stored will not exceed 40.
                                                       Files exceed 100mb will not be archived.

                                                       They are saved as zip-archives next to each user project at <project>/{AutoBackup.AutoBackup.BackupSubFolder}/.
                                                       """,
                                                      UserSettings.Defaults.EnableAutoBackup);
                    if (UserSettings.Config.EnableAutoBackup)
                        changed |= FormInputs.AddCheckBox("Enable Minimal Backup",
                                                          ref UserSettings.Config.MinimalBackup,
                                                          $""" 
                                                           Only save the files with these extensions: .csproj, .cs, .t3, .t3ui, .hlsl, .json, .txt 
                                                           This will considerably reduce the size of backup archives. 
                                                           """,
                                                          UserSettings.Defaults.MinimalBackup);

                    FormInputs.AddVerticalSpace();
                    changed |= FormInputs.AddCheckBox("Save Layout with Projects",
                                                      ref UserSettings.Config.SaveWindowLayoutsWithProjects,
                                                      """
                                                      When enabled, TiXL will save the window layout for each project.
                                                      """,
                                                      UserSettings.Defaults.SaveWindowLayoutsWithProjects
                                                     );

                    changed |= FormInputs.AddCheckBox("Reopen Last Project on Startup",
                                                      ref UserSettings.Config.ReopenLastProjectOnStartup,
                                                      """
                                                      When enabled, TiXL starts with the project that was open when it was closed, showing the same operator and selection.
                                                      If the editor was closed in the project hub, it starts there.
                                                      """,
                                                      UserSettings.Defaults.ReopenLastProjectOnStartup
                                                     );

                    FormInputs.AddSectionSubHeader("Performance");
                    FormInputs.SetIndentToParameters();

                    FormInputs.AddVerticalSpace();
                    changed |= FormInputs.AddInt("Keep Projects Loaded",
                                                 ref UserSettings.Config.KeepLoadedProjectCount,
                                                 1, 10, 0.1f,
                                                 """
                                                 How many recently shown projects stay loaded, including the current one.
                                                 Switching back to a loaded project is instant. Older ones are unloaded to free GPU memory and are rebuilt when opened again.
                                                 """,
                                                 UserSettings.Defaults.KeepLoadedProjectCount);


                    break;
                }
                case Categories.Rendering:
                {
                    FormInputs.AddSectionSubHeader("Frame rate");
                    FormInputs.SetIndentToParameters();
                    changed |= Analyze.PerformanceWindow.DrawPresentationSettings();

                    FormInputs.AddVerticalSpace();
                    FormInputs.AddSectionSubHeader("Output");
                    changed |= FormInputs.AddEnumDropdown(ref UserSettings.Config.MaxWindowFillResolution,
                                                          "Max Fill Resolution",
                                                          """
                                                          Limits the render resolution of outputs that take their size from the window,
                                                          like "Fill" in the Output Window and the background in focus mode.
                                                          On high-resolution displays this keeps the frame rate reasonable;
                                                          the image is upscaled to fill the window. Fixed resolutions like 4k are not affected.
                                                          """,
                                                          UserSettings.Defaults.MaxWindowFillResolution,
                                                          GetWindowFillLimitLabel);

                    changed |= FormInputs.AddCheckBox("Suspend rendering when hidden",
                                                      ref UserSettings.Config.SuspendRenderingWhenHidden,
                                                      "Suspend rendering and update when Tooll's editor window is minimized. This will reduce energy consumption significantly.\n" +
                                                      "Not applied during playback or while outputs are shown on other displays.",
                                                      UserSettings.Defaults.SuspendRenderingWhenHidden);

                    FormInputs.AddVerticalSpace();
                    FormInputs.AddSectionSubHeader("GPU memory");
                    changed |= FormInputs.AddInt("GPU Memory Limit %",
                                                 ref UserSettings.Config.GpuMemoryLimitPercent,
                                                 10, 100, 0.2f,
                                                 """
                                                 How much of the GPU memory the driver grants TiXL it may use. Above this, render targets that nothing currently shows give up their memory, largest first, and re-render when shown again — which can cost a frame. [LoadImage] also drops the cached images it used least recently.
                                                 Below it nothing is released, so a show that fits in memory runs without such hitches.
                                                 """,
                                                 UserSettings.Defaults.GpuMemoryLimitPercent);

                    changed |= FormInputs.AddInt("Release Unused Render Targets",
                                                 ref UserSettings.Config.ReleaseUnusedRenderTargetsAfterSeconds,
                                                 0, 600, 0.5f,
                                                 """
                                                 Seconds after which render targets and cached images that nothing shows give up their GPU memory, even below the limit. They re-render when shown again, which can cost a frame — for example when the timeline reaches a clip.
                                                 Targets that accumulate content or are frozen are kept. 0 (the default) never releases them for being unused.
                                                 """,
                                                 UserSettings.Defaults.ReleaseUnusedRenderTargetsAfterSeconds);

                    FormInputs.AddVerticalSpace();
                    FormInputs.AddSectionSubHeader("Shaders");
                    FormInputs.SetIndentToLeft();

                    projectSettingsChanged |= FormInputs.AddCheckBox("Skip Shader Optimization",
                                                                     ref CoreSettings.Config.SkipOptimization,
                                                                     "Makes working with shader graphs easier by skipping HLSL optimization.",
                                                                     CoreSettings.Defaults.SkipOptimization);

                    projectSettingsChanged |= FormInputs.AddCheckBox("Enable DirectX Debug Mode",
                                                                     ref CoreSettings.Config.EnableDirectXDebug,
                                                                     """
                                                                     Adds debug information to shaders and buffers for tools like RenderDoc.
                                                                     Can impact rendering performance. Requires a restart.
                                                                     Needs the Windows "Graphics Tools" optional feature; without it the debug layer is skipped.
                                                                     """,
                                                                     CoreSettings.Defaults.EnableDirectXDebug);
                    FormInputs.SetIndentToParameters();
                    break;
                }
                case Categories.Audio:
                {
                    DrawAudioPanel(ref changed);
                    break;
                }
                case Categories.Midi:
                {
                    DrawMidiPanel(ref projectSettingsChanged);

                    FormInputs.AddVerticalSpace();
                    FormInputs.SetIndentToLeft();
                    FormInputs.AddSectionSubHeader("OSC");
                    FormInputs.SetIndentToParameters();
                    if (FormInputs.AddInt("Default Port", ref CoreSettings.Config.DefaultOscPort,
                                          0, 65535, 1,
                                          "If a valid port is set, Tooll will listen for OSC messages on this port by default.\nChanging the port requires a restart.",
                                          CoreSettings.Defaults.DefaultOscPort))
                    {
                        projectSettingsChanged = true;
                        EditorRestart.Require("OSC Default Port");
                    }
                    break;
                }
                case Categories.InputDevices:
                    DrawInputDevicesPanel(ref changed);
                    break;

                case Categories.Keyboard:
                    CustomComponents.HelpText("The keyboard layout can't be edited yet. Working on it");
                    KeyMapEditor.DrawEditor();
                    break;
                case Categories.Extensions:
                    ExtensionsSettingsPanel.Draw();
                    break;
                case Categories.Diagnostics:
                {
                    FormInputs.AddVerticalSpace();

                    // Profiling group
                    FormInputs.SetIndentToLeft();
                    FormInputs.AddSectionSubHeader("Profiling");
                    FormInputs.AddVerticalSpace();
                    changed |= FormInputs.AddCheckBox("Enable Frame Profiling",
                                                      ref UserSettings.Config.EnableFrameProfiling,
                                                      "A basic frame profile for the duration of frame processing. Overhead is minimal.",
                                                      UserSettings.Defaults.EnableFrameProfiling);
                    changed |= FormInputs.AddCheckBox("Keep Log Messages",
                                                      ref UserSettings.Config.KeepTraceForLogMessages,
                                                      "Store log messages in the profiling data. This can be useful to see correlation between frame drops and log messages.",
                                                      UserSettings.Defaults.KeepTraceForLogMessages);
                    changed |= FormInputs.AddCheckBox("Log GC Profiling",
                                                      ref UserSettings.Config.EnableGCProfiling,
                                                      "Log garbage collection information. This can be useful to see correlation between frame drops and GC activity.",
                                                      UserSettings.Defaults.EnableGCProfiling);
                    FormInputs.AddVerticalSpace();

                    // MIDI Controller Debug Logging (from origin/main)
                    changed |= FormInputs.AddCheckBox("MIDI Controller Debug Logging",
                                                      ref UserSettings.Config.EnableMidiDebugLogging,
                                                      "Log detailed MIDI controller messages including button mappings and mode switches. Useful for debugging custom controller implementations.",
                                                      UserSettings.Defaults.EnableMidiDebugLogging);
                    FormInputs.AddVerticalSpace();

                    // Debug bridge group
                    FormInputs.SetIndentToLeft();
                    FormInputs.AddSectionSubHeader("Debug Bridge");
                    FormInputs.AddVerticalSpace();
                    FormInputs.SetIndentToParameters();
                    var isDebugServerRunning = App.DebugProtocol.DebugServer.IsRunning;
                    if (isDebugServerRunning)
                    {
                        // Show the port in use, which differs from the setting when started with --debug-server.
                        var activePort = App.DebugProtocol.DebugServer.Port;
                        ImGui.BeginDisabled();
                        FormInputs.AddInt("Port", ref activePort, 1, 65535, 0.1f, DebugServerPortTooltip);
                        ImGui.EndDisabled();
                    }
                    else
                    {
                        changed |= FormInputs.AddInt("Port",
                                                     ref UserSettings.Config.DebugServerPort,
                                                     1, 65535, 0.1f,
                                                     DebugServerPortTooltip,
                                                     UserSettings.Defaults.DebugServerPort);
                    }

                    FormInputs.ApplyIndent();
                    if (ImGui.Button(isDebugServerRunning ? "Stop Debug Bridge" : "Start Debug Bridge"))
                    {
                        if (isDebugServerRunning)
                        {
                            App.DebugProtocol.DebugServer.Stop();
                        }
                        else
                        {
                            App.DebugProtocol.DebugServer.Start(UserSettings.Config.DebugServerPort);
                        }
                    }

                    FormInputs.AddVerticalSpace();

                    // Audio System group
                    FormInputs.SetIndentToLeft();
                    FormInputs.AddSectionSubHeader("Audio System");
                    FormInputs.AddVerticalSpace();
                    if (FormInputs.AddCheckBox("Show Audio Logs",
                                               ref UserSettings.Config.LogAudioDetails,
                                               "Shows Debug and Info log messages from audio system classes. Warning and Error messages will still be logged.",
                                               UserSettings.Defaults.LogAudioDetails))
                    {
                        Log.Gated.AudioEnabled = UserSettings.Config.LogAudioDetails;
                        changed = true;
                    }

                    changed |= FormInputs.AddCheckBox("Profile Beat Syncing",
                                                      ref CoreSettings.Config.EnableBeatSyncProfiling,
                                                      "Logs beat sync timing to IO Window.",
                                                      CoreSettings.Defaults.EnableBeatSyncProfiling);
                    FormInputs.AddVerticalSpace();

                    changed |= FormInputs.AddCheckBox("Log Asset File Events",
                                                      ref CoreSettings.Config.LogFileEvents,
                                                      "Logs events related to changing and updating assets files.",
                                                      CoreSettings.Defaults.LogFileEvents);
                    FormInputs.AddVerticalSpace();

                    // Compilation group
                    FormInputs.SetIndentToLeft();
                    FormInputs.AddSectionSubHeader("Compilation");
                    FormInputs.AddVerticalSpace();
                    changed |= FormInputs.AddCheckBox("Compile Operators Inside TiXL",
                                                      ref UserSettings.Config.CompileOperatorsInProcess,
                                                      """
                                                      Compiles the C# code of your projects with the compiler built into TiXL, so no .NET SDK is needed.
                                                      Projects that use NuGet packages or custom build steps are still built with the .NET SDK.
                                                      Turn this off to build every project with the dotnet command line tools.
                                                      """,
                                                      UserSettings.Defaults.CompileOperatorsInProcess);
                    changed |= FormInputs.AddCheckBox("Log Assembly Version mismatches",
                                                      ref CoreSettings.Config.LogAssemblyVersionMismatches,
                                                      "Version mismatches are frequently caused by slightly outdated 3rd party library that we depend on.\nThese are only relevant in situations where you need to debug or analyse assembly loading problems.",
                                                      CoreSettings.Defaults.LogAssemblyVersionMismatches);
                    changed |= FormInputs.AddCheckBox("Log Loading Details",
                                                      ref CoreSettings.Config.LogAssemblyLoadingDetails,
                                                      "Logs additional details about resolving and identifying assemblies and other resources.\nThis can be useful to debug issues related to loading projects.",
                                                      CoreSettings.Defaults.LogAssemblyLoadingDetails);
                    changed |= FormInputs.AddCheckBox("Log C# Compilation Details",
                                                      ref CoreSettings.Config.LogCompilationDetails,
                                                      "Logs additional compilation details with the given severity",
                                                      CoreSettings.Defaults.LogCompilationDetails);
                    if (CoreSettings.Config.LogCompilationDetails)
                    {
                        FormInputs.SetIndentToParameters();
                        changed |= FormInputs.AddEnumDropdown(ref UserSettings.Config.CompileCsVerbosity,
                                                              "C# compiler logs",
                                                              null,
                                                              UserSettings.Defaults.CompileCsVerbosity);
                    }

                    FormInputs.AddVerticalSpace();

                    // Operator status indicator
                    FormInputs.SetIndentToLeft();
                    changed |= FormInputs.AddCheckBox("Show Operator status indicators",
                                                      ref UserSettings.Config.ShowOperatorStats,
                                                      "Draws an context overlay with various operator stats.",
                                                      UserSettings.Defaults.ShowOperatorStats);
                    FormInputs.AddVerticalSpace();
                    FormInputs.SetIndentToLeft();
                    FormInputs.AddSectionSubHeader("Rendering");
                    // Add Show Audio Render Logs here
                    var audioRenderingDebugChanged = FormInputs.AddCheckBox("Show Audio Render Logs",
                                                                            ref UserSettings.Config.LogAudioRenderingDetails,
                                                                            "Shows Debug and Info log messages from audio rendering classes (e.g., export, offline rendering).",
                                                                            UserSettings.Defaults.LogAudioRenderingDetails);
                    if (audioRenderingDebugChanged)
                    {
                        Log.Gated.AudioRenderEnabled = UserSettings.Config.LogAudioRenderingDetails;
                        changed = true;
                    }

                    // Change label for video rendering logs
                    var videoRenderingDebugChanged = FormInputs.AddCheckBox("Show Video Render Logs",
                                                                            ref UserSettings.Config.LogVideoRenderingDetails,
                                                                            "Shows Debug and Info log messages from video rendering/export (e.g., the FFmpeg writer, RenderProcess).",
                                                                            UserSettings.Defaults.LogVideoRenderingDetails);
                    if (videoRenderingDebugChanged)
                    {
                        Log.Gated.VideoRenderEnabled = UserSettings.Config.LogVideoRenderingDetails;
                        changed = true;
                    }

                    changed |= FormInputs.AddCheckBox("Show Presentation Mode Changes",
                                                      ref UserSettings.Config.LogPresentationModeChanges,
                                                      "Logs when Windows switches the main window between DWM composition, hardware overlay and independent flip. Frame pacing differs between these modes, so this helps when frame intervals jitter.",
                                                      UserSettings.Defaults.LogPresentationModeChanges);

                    FormInputs.AddVerticalSpace();
                    break;
                }
            }

            if (changed)
                UserSettings.Save();

            if (projectSettingsChanged)
                CoreSettings.Save();
        }
        NavigationSidebar.EndContentPanel();
    }

    /// <summary>
    /// Devices beside mouse and keyboard: game controllers (for operators or the camera) and the SpaceMouse. Each
    /// group starts with its connection status, the place for reconnecting.
    /// </summary>
    private static void DrawInputDevicesPanel(ref bool changed)
    {
        FormInputs.SetIndentToLeft();
        FormInputs.AddSectionSubHeader("Game Controller");
        FormInputs.AddVerticalSpace();
        FormInputs.SetIndentToParameters();

        // Both groups have a "Move Speed", and form inputs take their ID from the label
        ImGui.PushID("GameController");

        DrawGamepadStatus();
        FormInputs.ApplyIndent();
        if (ImGui.Button("Rescan"))
            SdlGamepads.Rescan();

        CustomComponents.TooltipForLastItem("Looks for newly connected controllers. Controllers are also found within a second on their own.",
                                            "On Linux a Bluetooth Xbox controller may connect without sending input; a USB cable or the xpadneo driver helps.");
        FormInputs.AddVerticalSpace();

        changed |= FormInputs.AddEnumDropdown(ref UserSettings.Config.GamepadUsage,
                                              "Use for",
                                              "Operators: [Gamepad] reads the controller. Camera: the controller flies the camera of the output and [Gamepad] sees a released controller. Same as clicking the controller icon in the menu bar.",
                                              UserSettings.Defaults.GamepadUsage,
                                              usage => usage switch
                                                           {
                                                               UserSettings.InputDeviceUsages.Operators => "Operators",
                                                               UserSettings.InputDeviceUsages.Editor    => "Camera",
                                                               _                                    => "Off",
                                                           });

        changed |= FormInputs.AddFloat("Camera Smoothing",
                                       ref UserSettings.Config.GamepadCameraSmoothing,
                                       0f, 3f, 0.01f, true, true,
                                       "Seconds the camera takes to follow the sticks. Longer gives calmer moves, e.g. for live demos.",
                                       UserSettings.Defaults.GamepadCameraSmoothing);

        changed |= FormInputs.AddFloat("Move Speed",
                                       ref UserSettings.Config.GamepadCameraMoveSpeed,
                                       0f, 10f, 0.01f, true, true,
                                       "Scales flying with the left stick and the triggers.",
                                       UserSettings.Defaults.GamepadCameraMoveSpeed);

        changed |= FormInputs.AddFloat("Look Speed",
                                       ref UserSettings.Config.GamepadCameraLookSpeed,
                                       0f, 10f, 0.01f, true, true,
                                       "Scales looking around with the right stick.",
                                       UserSettings.Defaults.GamepadCameraLookSpeed);

        changed |= FormInputs.AddCheckBox("Invert Look",
                                          ref UserSettings.Config.GamepadCameraInvertLook,
                                          "Pushing the right stick up looks down, as in flight games.",
                                          UserSettings.Defaults.GamepadCameraInvertLook);
        ImGui.PopID();

        FormInputs.AddVerticalSpace();
        FormInputs.SetIndentToLeft();
        FormInputs.AddSectionSubHeader("SpaceMouse");
        FormInputs.AddVerticalSpace();
        FormInputs.SetIndentToParameters();

        DrawSpaceMouseStatus();
        FormInputs.AddVerticalSpace();

        ImGui.PushID("SpaceMouse");
        changed |= FormInputs.AddEnumDropdown(ref UserSettings.Config.SpaceMouseUsage,
                                              "Use for",
                                              "Camera: the SpaceMouse flies the camera of the output. Operators: [SpaceMouse] reads it and the camera ignores it.",
                                              UserSettings.Defaults.SpaceMouseUsage,
                                              usage => usage switch
                                                           {
                                                               UserSettings.InputDeviceUsages.Operators => "Operators",
                                                               UserSettings.InputDeviceUsages.Editor    => "Camera",
                                                               _                                        => "Off",
                                                           });


        changed |= FormInputs.AddFloat("Smoothing",
                                       ref UserSettings.Config.SpaceMouseDamping,
                                       0.0f, MaxSpaceMouseDamping, 0.01f, true, true,
                                       "How much of the previous motion carries over each frame: 0 follows the cap directly, values close to 1 glide long.",
                                       UserSettings.Defaults.SpaceMouseDamping);

        changed |= FormInputs.AddFloat("Move Speed",
                                       ref UserSettings.Config.SpaceMouseMoveSpeedFactor,
                                       0.0f, 10f, 0.01f, true, true,
                                       null,
                                       UserSettings.Defaults.SpaceMouseMoveSpeedFactor);

        changed |= FormInputs.AddFloat("Rotation Speed",
                                       ref UserSettings.Config.SpaceMouseRotationSpeedFactor,
                                       0.0f, 10f, 0.01f, true, true,
                                       null,
                                       UserSettings.Defaults.SpaceMouseRotationSpeedFactor);
        ImGui.PopID();
    }

    /** At 1 the blend never takes new input, so the camera would keep drifting. */
    internal const float MaxSpaceMouseDamping = 0.99f;

    private static void DrawGamepadStatus()
    {
        if (!SdlGamepads.IsAvailable)
        {
            DrawStatusLine(UiColors.StatusAttention, "Game controllers are not available (see the log)");
            return;
        }

        if (SdlGamepads.Count == 0)
        {
            DrawStatusLine(UiColors.TextMuted, "No controller connected");
            return;
        }

        for (var index = 0; index < SdlGamepads.Count; index++)
        {
            DrawStatusLine(UiColors.StatusControlled, SdlGamepads.GetName(index));
        }
    }

    private static void DrawSpaceMouseStatus()
    {
        var isReceiving = Environment.TickCount64 - SpaceMouseInput.LastReportTicksMs < 500;
        switch (SpaceMouseInput.State)
        {
            case SpaceMouseInput.States.Connected:
                var name = SpaceMouseInput.Description.Length > 0 ? SpaceMouseInput.Description : "SpaceMouse";
                DrawStatusLine(UiColors.StatusControlled, isReceiving ? name + " (receiving input)" : name);
                break;

            case SpaceMouseInput.States.NoAccess:
                DrawStatusLine(UiColors.StatusAttention, "No access to " + SpaceMouseInput.Description);
                break;

            default:
                // Raw input on Windows reports no connection state, only motion
                DrawStatusLine(UiColors.TextMuted, OperatingSystem.IsWindows()
                                                       ? "No input yet. Move the SpaceMouse to check its connection."
                                                       : "No SpaceMouse found");
                break;
        }

        if (!OperatingSystem.IsLinux())
            return;

        FormInputs.ApplyIndent();
        if (ImGui.Button("Rescan##spaceMouse"))
            SpaceMouseInput.Rescan();

        CustomComponents.TooltipForLastItem("Looks for a SpaceMouse right away. It is also found within a few seconds after plugging it in.",
                                            "The device is read from /dev/input directly, so no spacenavd is needed. Without access, add a udev rule granting it to your user, e.g. /etc/udev/rules.d/70-spacemouse.rules with:\nKERNEL==\"event*\", ATTRS{idVendor}==\"256f\", TAG+=\"uaccess\"\nKERNEL==\"event*\", ATTRS{idVendor}==\"046d\", ATTRS{idProduct}==\"c6*\", TAG+=\"uaccess\"\nThen replug the device.");
    }

    /** A colored dot and a text, aligned with the parameters. */
    private static void DrawStatusLine(Color color, string text)
    {
        FormInputs.ApplyIndent();
        var height = ImGui.GetTextLineHeight();
        var pos = ImGui.GetCursorScreenPos();
        var radius = MathF.Round(3 * T3Ui.UiScaleFactor);
        ImGui.GetWindowDrawList().AddCircleFilled(new Vector2(pos.X + radius, MathF.Round(pos.Y + height * 0.5f)), radius, color);
        ImGui.SetCursorScreenPos(pos + new Vector2(radius * 2 + 6 * T3Ui.UiScaleFactor, 0));
        ImGui.TextUnformatted(text);
    }

    private static string GetWindowFillLimitLabel(UserSettings.WindowFillResolutionLimits limit)
    {
        return limit == UserSettings.WindowFillResolutionLimits.Unlimited
                   ? "Unlimited"
                   : $"{(int)limit}p";
    }

    /** Created once, so passing it to the content panel every frame doesn't allocate. */
    private static readonly Action _drawExtensionsHeaderTools = ExtensionsSettingsPanel.DrawHeaderTools;

    private static string CategoryTitle(Categories category) => category switch
                                                                    {
                                                                        Categories.Interface  => "User Interface",
                                                                        Categories.Theme      => "Color Theme",
                                                                        Categories.Projects   => "Project specific settings",
                                                                        Categories.Rendering  => "Rendering and frame rate",
                                                                        Categories.Audio      => "Audio System",
                                                                        Categories.Midi       => "Midi & OSC",
                                                                        Categories.InputDevices => "Input Devices",
                                                                        Categories.Keyboard   => "Keyboard Shortcuts",
                                                                        Categories.Extensions  => "Extensions",
                                                                        Categories.Diagnostics => "Diagnostics and debugging",
                                                                        _                     => string.Empty,
                                                                    };

    internal override List<Window> GetInstances()
    {
        return new List<Window>();
    }

    private const string DebugServerPortTooltip = "Local TCP port (127.0.0.1) for scripts and agents to drive the editor. Same as starting with --debug-server <port>.";

    private const string RestartLabel = "Restart";

    /** Matches the label inset of <see cref="NavigationSidebar.Item"/>. */
    private const float SidebarLabelInset = 10;
    private static bool _restartFailed;
}