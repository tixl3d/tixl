#nullable enable
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using ImGuiNET;
using Sentry;
using T3.Core.Animation;
using T3.Core.Diagnostics;
using T3.Core.SystemUi;
using T3.Core.Utils;
using T3.Editor.Compilation;
using T3.Editor.Gui.AutoBackup;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.SystemUi;
using T3.Editor.UiModel;
using T3.Editor.UiModel.Commands;
using T3.Editor.UiModel.Modification;
using T3.Editor.UiModel.ProjectHandling;

namespace T3.Editor;

internal static class CrashReporting
{
    public static void InitializeCrashReporting()
    {
        SentrySdk.Init(o =>
                       {
                           // Tells which project in Sentry to send events to:
                           o.Dsn = "https://52e37e10dc9cebcc2328cc63fab57211@o4505681078059008.ingest.sentry.io/4505681082384384";
                           o.Debug = false;
                           o.TracesSampleRate = 0.0;
                           o.IsGlobalModeEnabled = true;
                           o.SendClientReports = false;
                           o.AutoSessionTracking = false;
                           o.SendDefaultPii = false;
                           // Only reports shared from an earlier session come without an exception, and the stack of
                           // the menu that sent them says nothing about the crash.
                           o.AttachStacktrace = false;
                           o.Release = Program.Version.ToBasicVersionString();
                           o.SetBeforeSend(CrashHandler);
                       });

        //SentrySdk.ConfigureScope(scope => { scope.SetTag("IsStandAlone", Program.IsStandAlone ? "Yes" : "No"); });

        // ReSharper disable once RedundantAssignment
        var configuration = "Release";
        #if DEBUG
        configuration = "Debug";
        #endif

        SentrySdk.ConfigureScope(scope => { scope.SetTag("Configuration", configuration); });
    }

    private static SentryEvent? CrashHandler(SentryEvent sentryEvent, SentryHint hint)
    {
        // A report from an earlier session is a crash that already happened - it must not re-enter the
        // crash flow and prompt again.
        if (sentryEvent.Tags.ContainsKey(PendingCrashReports.DeferredTag))
            return sentryEvent;

        // Aggregate exception normally don't cause crashes
        if (sentryEvent.Exception is AggregateException)
            return null;

        var components = ProjectView.Focused;

        // A crash before the UI exists (e.g. writing the settings folder failed) has no ImGui context; asking it
        // for the frame count then faults in native code and takes the crash report with it.
        var runtimeFrames = 0;
        if (ImGui.GetCurrentContext() != IntPtr.Zero)
        {
            try
            {
                runtimeFrames = ImGui.GetFrameCount();
            }
            catch (Exception e)
            {
                sentryEvent.SetExtra("ImGuiFrameCountFailed", e.Message);
            }
        }

        sentryEvent.SetTag("Nickname", UserSettings.Config.UserName);
        AttachEnvironment(sentryEvent);
        sentryEvent.Contexts["tooll3"] = new
                                             {
                                                 UndoStack = UndoRedoStack.GetUndoStackAsString(),
                                                 Selection = components == null ? string.Empty : string.Join("\n", components.NodeSelection),
                                                 Nickname = "",
                                                 RuntimeSeconds = Playback.RunTimeInSecs,
                                                 RuntimeFrames = runtimeFrames,
                                                 UndoActions = UndoRedoStack.UndoStack.Count,
                                             };

        string? json = null;
        try
        {
            var primaryComposition = ProjectView.Focused?.CompositionInstance;
            if (primaryComposition != null)
            {
                var compositionUi = primaryComposition.Symbol.GetSymbolUi();
                GraphOperations.TryCopyNodesAsJson(primaryComposition,
                                                   compositionUi.ChildUis.Values,
                                                   compositionUi.Sections.Values.ToList(),
                                                   out json);
            }
        }
        catch (Exception e)
        {
            sentryEvent.SetExtra("CurrentOpExportFailed", e.Message);
        }

        var reportPath = WriteCrashReportFile(sentryEvent);

        // A debugger must see the exception untouched; everyone else, whatever the build, gets the dialog.
        if (!Debugger.IsAttached)
        {
            // The log is what people paste when they ask for help, so it needs the stack too, not only the report.
            if (sentryEvent.Exception != null)
            {
                Log.Error($"Crash: {sentryEvent.Exception}");
                FileWriter.Flush();
            }

            // Left before the prompt, not after: the point of the marker is to survive a crash that never
            // gets as far as answering it.
            if (reportPath != null)
            {
                PendingCrashReports.Remember(sentryEvent, reportPath);
            }

            var lastBackup = AutoBackup.GetTimeOfLastBackup();
            var lastBackupInfo = lastBackup == null
                                     ? "No backup was found."
                                     : $"The last backup was saved **{lastBackup.GetReadableRelativeTime()}**.";

            var message = $"""
                           TiXL crashed. We're really sorry.

                           {lastBackupInfo} Each project keeps its backups in `<project>/{AutoBackup.BackupSubFolder}/`.

                           Please refer to **Help → Documentation → Using Backups** on what to do next.
                           """;

            if (json != null)
            {
                message += """

                           When this window closes, the current operator will be copied to your clipboard. 
                           """;
            }

            var completeStack = sentryEvent.Exception?.ToString() ?? Environment.StackTrace;
            string details;
            try
            {
                details = CrashDetails.Format(sentryEvent.Exception);
            }
            catch (Exception e)
            {
                Log.Warning($"Failed to condense the call stack: {e.Message}");
                details = completeStack;
            }

            const string confirmation = "Send crash report";
            var result = BlockingWindow.Instance.ShowMessageBoxWithDetails(message,
                                                                           @"☠🙈 Damn!",
                                                                           details,
                                                                           $"{message.Replace("**", "").Replace("`", "")}\n\n{completeStack}",
                                                                           confirmation,
                                                                           "No thanks");

            if (json != null)
            {
                try
                {
                    EditorUi.Instance.SetClipboardText(json);
                }
                catch (Exception e)
                {
                    // A clipboard failure must not prevent sending the actual crash report
                    Log.Warning($"Failed to copy crash report to clipboard: {e.Message}");
                }
            }

            var sendingEnabled = result == confirmation;

            // The user has now answered, so the next launch must not ask about this one again.
            if (reportPath != null)
            {
                PendingCrashReports.Forget(reportPath);
            }

            if (!string.IsNullOrWhiteSpace(LogPath))
            {
                CoreUi.Instance.OpenWithDefaultApplication(LogPath);
            }

            return sendingEnabled ? sentryEvent : null;
        }
        else
        {
            WriteReportToLog(sentryEvent, false);
            CoreUi.Instance.SetUnhandledExceptionMode(true);
            return null;
        }
    }

    /// <summary>
    /// Adds the machine description. Collected here rather than at init because the graphics device and the
    /// native runtimes register themselves while the editor starts.
    /// </summary>
    private static void AttachEnvironment(SentryEvent sentryEvent)
    {
        try
        {
            var environment = new Dictionary<string, string>();
            foreach (var (key, value) in EnvironmentReport.Collect())
            {
                environment[key] = value;
            }

            sentryEvent.Contexts["machine"] = environment;
        }
        catch (Exception e)
        {
            sentryEvent.SetExtra("EnvironmentReportFailed", e.Message);
        }
    }

    private static void WriteReportToLog(SentryEvent sentryEvent, bool sendingEnabled)
    {
        // Write formatted stacktrace for readability
        if (sentryEvent.Exception != null)
        {
            Log.Warning($"{sentryEvent.Exception.Message}\n{sentryEvent.Exception}");
        }

        // Dump report as json
        using var stream = new MemoryStream();
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });

        sentryEvent.WriteTo(writer, null);
        writer.Flush();

        var eventJson = Encoding.UTF8.GetString(stream.ToArray());
        Log.Warning($"Encountered crash reported:{sendingEnabled}\n" + eventJson);

        // Force writing
        FileWriter.Flush();
    }

    /** Additional to logging the crash we also write a copy to a dedicated crash file. */
    private static string? WriteCrashReportFile(SentryEvent? sentryEvent)
    {
        if (sentryEvent?.Exception == null || FileWriter.Instance == null)
            return null;

        var exceptionTitle = sentryEvent.Exception.GetType().Name;

        // Include the event id so concurrent crash events (e.g. several threads failing in the
        // same second) don't collide on the same filename - the second write would throw inside
        // the crash handler and suppress the report.
        var filepath = Path.Combine(FileWriter.Instance.LogDirectory,
                                    $"crash {DateTime.Now:yyyy-MM-dd  HH-mm-ss} - {exceptionTitle} - {sentryEvent.EventId}.txt");

        try
        {
            WriteCrashReportTo(sentryEvent, filepath);
            return filepath;
        }
        catch (Exception e)
        {
            Log.Warning($"Failed to write crash report file: {e.Message}");
            return null;
        }
    }

    private static void WriteCrashReportTo(SentryEvent sentryEvent, string filepath)
    {
        using var streamFileWriter = new StreamWriter(filepath);
        streamFileWriter.WriteLine($"{sentryEvent.Exception?.Message}\n{sentryEvent.Exception}");

        using var memoryStream = new MemoryStream();
        using var jsonWriter = new Utf8JsonWriter(memoryStream, new JsonWriterOptions { Indented = true });

        sentryEvent.WriteTo(jsonWriter, null);
        jsonWriter.Flush();

        streamFileWriter.WriteLine(Encoding.UTF8.GetString(memoryStream.ToArray()));
        streamFileWriter.Flush();
    }

    // ReSharper disable once UnusedMember.Global
    public static string? LogPath { get; set; }
}