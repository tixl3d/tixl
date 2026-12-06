#nullable enable
using System.Diagnostics;
using T3.Editor.SystemUi;

namespace T3.Editor.Gui.UiHelpers;

/// <summary>
/// Restarts the editor by spawning a fresh instance and exiting this one, and collects the settings that only
/// apply after a restart so the Settings window can offer one restart for all of them.
/// </summary>
internal static class EditorRestart
{
    /** True once a setting changed that only applies after a restart. */
    public static bool IsRequired => _requiringSettings.Count > 0;

    /** The settings waiting for a restart, comma-separated for a tooltip. */
    public static string RequiringSettings { get; private set; } = string.Empty;

    /// <summary>
    /// Notes that a changed setting only applies after a restart. The Settings sidebar then shows a restart button
    /// for the rest of this session; a setting reported twice is listed once.
    /// </summary>
    public static void Require(string settingName)
    {
        if (_requiringSettings.Contains(settingName))
            return;

        _requiringSettings.Add(settingName);
        RequiringSettings = string.Join(", ", _requiringSettings);
    }

    /// <summary>Saves the open projects first, because <see cref="TryRestart"/> exits without saving.</summary>
    public static bool TrySaveAndRestart()
    {
        T3Ui.Save(false);
        return TryRestart();
    }

    /// <summary>
    /// Spawns a fresh editor process and exits this one through the regular application exit path.
    /// Returns false if the new instance could not be started; the current instance keeps running then.
    /// </summary>
    public static bool TryRestart()
    {
        var exePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exePath))
        {
            Log.Warning("Could not determine the editor executable for a restart.");
            return false;
        }

        try
        {
            var startInfo = new ProcessStartInfo
                                {
                                    FileName = exePath,
                                    // Launch via the shell so the child isn't part of this process's job
                                    // object. Under a debugger (Rider) that job is killed when we exit,
                                    // which would take the freshly spawned editor down with it.
                                    UseShellExecute = true,
                                };

            // Keep flags like --override-version-id so the new instance uses the same folders,
            // but drop stale wait flags from earlier restarts.
            var args = Environment.GetCommandLineArgs();
            for (var i = 1; i < args.Length; i++)
            {
                if (args[i].StartsWith("--wait-for-exit=", StringComparison.Ordinal))
                    continue;

                startInfo.ArgumentList.Add(args[i]);
            }

            // The new instance waits for this process to fully exit — starting earlier races
            // our save-on-quit settings writes and kills the new instance during startup.
            startInfo.ArgumentList.Add($"--wait-for-exit={Environment.ProcessId}");

            Process.Start(startInfo);
        }
        catch (Exception e)
        {
            Log.Warning($"Failed to start a new editor instance: {e.Message}");
            return false;
        }

        Log.Info("Restarting the editor...");
        EditorUi.Instance.ExitApplication();
        return true;
    }

    private static readonly List<string> _requiringSettings = [];
}
