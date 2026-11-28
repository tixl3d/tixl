#nullable enable
using System.Collections.Frozen;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using T3.Core.Settings;
using T3.Editor.Gui.UiHelpers;
using T3.OperatorCompiler;

namespace T3.Editor.Compilation;

/// <summary>
/// Builds operator projects at runtime: with the compiler built into the editor where the project allows it, otherwise
/// with the dotnet CLI of an installed .NET SDK.
/// </summary>
internal static class Compiler
{
    /** True if the editor ships what it needs to compile operator projects without the .NET SDK. */
    internal static bool CanCompileWithoutSdk => _compilerSupport.Value.IsAvailable;

    private static readonly string _workingDirectory = Path.Combine(T3.Core.Settings.FileLocations.TempFolder, "CompilationWorkingDirectory");

    static Compiler()
    {
        Directory.CreateDirectory(_workingDirectory);
    }

    /// <summary>
    /// Returns the string-based command for the given compilation options
    /// </summary>
    private static string GetCommandFor(in CompilationOptions compilationOptions)
    {
        var projectFile = compilationOptions.ProjectFile;

        var buildModeName = compilationOptions.BuildMode == BuildMode.Debug ? "Debug" : "Release";

        var restoreArg = compilationOptions.RestoreNuGet ? "" : "--no-restore";

        // construct command
        const string fmt = "$env:DOTNET_CLI_UI_LANGUAGE=\"en\"; dotnet build '{0}' --nologo --configuration {1} --verbosity {2} {3} " +
                           "--no-dependencies -property:PreferredUILang=en-US";
        return string.Format(fmt, projectFile.FullPath, buildModeName, _verbosityArgs[compilationOptions.Verbosity], restoreArg);
    }

    /// <summary>
    /// Evaluates the output of the compilation process to check if compilation has failed.
    /// Somewhat crude approach, but it works for now.
    /// </summary>
    /// <param name="output">The output of the compilation process. Can be modified here if desired (e.g. to print more useful/succinct information)</param>
    /// <param name="options">The compilation options associated with this execution output</param>
    /// <returns>True if compilation was successful</returns>
    private static bool Evaluate(ref string output, in CompilationOptions options)
    {
        if (output.Contains("Build succeeded")) return true;

        // print only errors
        const string searchTerm = "error";
        var searchTermSpan = searchTerm.AsSpan();
        for (int i = 0; i < output.Length; i++)
        {
            var newlineIndex = output.IndexOf('\n', i);
            var endOfLineIndex = newlineIndex == -1
                                     ? output.Length
                                     : newlineIndex;

            var span = output.AsSpan(i, endOfLineIndex - i);
            // if span contains "error"
            if (span.IndexOf(searchTermSpan) != -1)
            {
                _failureLogSb.Append(span).AppendLine();
            }

            i = endOfLineIndex;
        }

        output = _failureLogSb.ToString();
        _failureLogSb.Clear();
        return false;
    }

    /// <summary>
    /// The struct that holds the information necessary to create the dotnet build command
    /// </summary>
    private readonly record struct CompilationOptions(CsProjectFile ProjectFile, BuildMode BuildMode, CompilerOptions.Verbosity Verbosity, bool RestoreNuGet);

    private static readonly System.Threading.Lock _processLock = new();

    private static (string Output, int ExitCode) RunCommand(string commandLine, string workingDirectory)
    {
        // Split the 'dotnet' command from its arguments
        var firstSpace = commandLine.IndexOf(' ');
        var fileName = firstSpace == -1 ? commandLine : commandLine.Substring(0, firstSpace);
        var args = firstSpace == -1 ? "" : commandLine.Substring(firstSpace + 1);

        var psi = new ProcessStartInfo
                      {
                          FileName = fileName, // Call "dotnet" directly
                          Arguments = args,
                          RedirectStandardOutput = true,
                          RedirectStandardError = true,
                          UseShellExecute = false,
                          CreateNoWindow = true,
                          WorkingDirectory = workingDirectory
                      };        
        psi.EnvironmentVariables["MSBUILDDISABLENODEREUSE"] = "1";
        psi.EnvironmentVariables["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        psi.EnvironmentVariables["DOTNET_MULTILEVEL_LOOKUP"] = "0";
        
        var process = new Process { StartInfo = psi };
        var outputBuilder = new StringBuilder();

        process.OutputDataReceived += (_, e) =>
                                      {
                                          if (e.Data != null)
                                          {
                                              outputBuilder.AppendLine(e.Data);
                                          }
                                          
                                      };
        process.ErrorDataReceived += (_, e) =>
                                     {
                                         if (e.Data != null)
                                         {
                                             outputBuilder.AppendLine(e.Data);
                                         }
                                     };

        var startTime = Stopwatch.StartNew();
        try
        {
            process.Start();
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            // Emit a marker ExplainBuildFailure recognises so the caller can show a useful hint.
            var marker = e.NativeErrorCode == 2 ? DotnetNotFoundMarker : "WIN32_EXEC_FAILED";
            return ($"{marker}: {fileName}: {e.Message}", -1);
        }
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        
        
        // 1. Wait for the process to exit via the timeout
        if (!process.WaitForExit(3*60*1000)) 
        {
            Log.Error("Compilation timed out. Force killing process tree...");
            process.Kill(true);
    
            // 2. IMPORTANT: Even after killing, the pipes might be stuck. 
            // We cancel the async reads to unblock the internal stream drains.
            process.CancelOutputRead();
            process.CancelErrorRead();
        }
        else
        {
            // 3. Process exited normally, but we must call the parameterless WaitForExit
            // to ensure the async event buffers are fully drained into your StringBuilder.
            process.WaitForExit(); 
        }

        var time = startTime.Elapsed.TotalSeconds;
        Log.Debug($" Compiled in {time:0.0}s");

        return (outputBuilder.ToString(), process.ExitCode);
        
    }

    /// <summary>
    /// Attempts to compile the given project file.
    /// </summary>
    /// <param name="projectFile">The project to compile</param>
    /// <param name="buildMode">Building in debug or release mode - debug is for in-progress editable packages, and release is for published packages and players</param>
    /// <param name="nugetRestore">Whether to perform a "dotnet restore" prior to compiling</param>
    /// <param name="output">Contains build process output when compilation fails</param>
    /// <returns></returns>
    internal static bool TryCompile(CsProjectFile projectFile, BuildMode buildMode, bool nugetRestore, [NotNullWhen(false)] out string? output)
    {
        string? needsSdkReason = null;
        if ((UserSettings.Config?.CompileOperatorsInProcess ?? true)
            && TryCompileInProcess(projectFile, buildMode, out var succeeded, out output, out needsSdkReason))
        {
            return succeeded;
        }

        if (!TryCompileWithSdk(projectFile, buildMode, nugetRestore, out output))
        {
            if (needsSdkReason != null && output.StartsWith(DotnetNotFoundMarker, StringComparison.Ordinal))
                output += $"\n{NeedsSdkMarker} {needsSdkReason}";
            return false;
        }

        return true;
    }

    /** The reference assemblies and source generators the built-in compiler needs, shared by all its compiles. */
    internal static CompilerSupport InProcessCompilerSupport => _compilerSupport.Value;

    /// <summary>
    /// Builds the project with the compiler built into the editor. Returns false if the project needs the .NET SDK or
    /// the in-process build itself failed, so the caller falls back to `dotnet build`.
    /// </summary>
    private static bool TryCompileInProcess(CsProjectFile projectFile, BuildMode buildMode, out bool succeeded, out string? output,
                                            out string? needsSdkReason)
    {
        succeeded = false;
        output = null;
        needsSdkReason = null;

        CompileResult result;
        try
        {
            result = InProcessCompiler.Compile(projectFile.FullPath, buildMode.ToString(), projectFile.GetBuildTargetDirectory(buildMode),
                                               _compilerSupport.Value);
        }
        catch (Exception e)
        {
            Log.Warning($"{projectFile.Name}: Compiling inside the editor failed, using dotnet build instead: {e}");
            return false;
        }

        switch (result.Outcome)
        {
            case CompileOutcome.NeedsSdk:
                needsSdkReason = string.Join(", ", result.NeedsSdkReasons);
                Log.Debug($"{projectFile.Name}: Compiling with the .NET SDK because the project has {needsSdkReason}");
                return false;
            case CompileOutcome.Succeeded:
                succeeded = true;
                Log.Info($"{projectFile.Name}: Build succeeded in {result.ElapsedMs}ms (built-in compiler)");
                return true;
            default:
                foreach (var error in result.Errors)
                    Log.Warning(error);

                Log.Error($"{projectFile.Name}: Build failed in {result.ElapsedMs}ms");
                output = string.Join('\n', result.Errors);
                return true;
        }
    }

    private static bool TryCompileWithSdk(CsProjectFile projectFile, BuildMode buildMode, bool nugetRestore, [NotNullWhen(false)] out string? output)
    {
        var verbosity = UserSettings.Config?.CompileCsVerbosity ?? CompilerOptions.Verbosity.Minimal;
        output = null;
        
        if (nugetRestore)
        {
            // Both switches turn off SDK behaviour that reaches the network for something an operator
            // project never needs:
            //   NuGetAudit - downloads the advisory database on every restore (tens of seconds on a slow
            //     connection), and its warnings never reach the user from here anyway.
            //   EnableTargetingPackDownload - the SDK pre-fetches every targeting pack it knows of that is
            //     not already on disk. An operator project references only Microsoft.NETCore.App, which
            //     ships with the SDK, but distributions that split the other packs out (Arch omits
            //     Microsoft.AspNetCore.App.Ref) make the SDK fetch one that is never used.
            // Together they let an operator project compile with no network and an empty package cache.
            var (restoreOutput, restoreExitCode) = RunCommand($"dotnet restore \"{projectFile.FullPath}\" --nologo -p:NuGetAudit=false -p:EnableTargetingPackDownload=false", projectFile.Directory);
            output = restoreOutput;
            if (restoreExitCode != 0)
            {
                Log.Error($"Restore failed:\n{restoreOutput}");
                return false;
            }
        }
        
        var arguments = new StringBuilder();

        arguments.Append("dotnet build \"")
                 .Append(projectFile.FullPath)
                 .Append("\" --configuration ")
                 .Append(buildMode)
                 .Append(" --verbosity ")
                 .Append(verbosity.ToString().ToLower())

                 .Append(" --nologo ")
                 .Append(" -p:EnableTargetingPackDownload=false")
                 .Append(" --no-restore"); // Optimization: Skip restore if you already did it

        if (buildMode == BuildMode.Debug)
        {
            // Debug builds are the editor's own hot-reload/startup compiles: skip walking the reference
            // graph. Faster (the walk costs seconds even when nothing changed), and more correct - the
            // package must compile against the dependency DLLs the running editor has loaded, not against
            // freshly rebuilt ones it cannot load. Release builds (player export) keep the walk so Core
            // and friends get built in Release on a machine that only ever built Debug.
            arguments.Append(" --no-dependencies");
        }
            

        var stopwatch = Stopwatch.StartNew();
        var (logOutput, exitCode) = RunCommand(arguments.ToString(), projectFile.Directory);

        var success = exitCode == 0;
        var logMessage = success
                             ? $"{projectFile.Name}: Build succeeded in {stopwatch.ElapsedMilliseconds}ms"
                             : $"{projectFile.Name}: Build failed in {stopwatch.ElapsedMilliseconds}ms";

        foreach (var line in logOutput.Split('\n'))
        {
            if (line.Contains("error CS", StringComparison.OrdinalIgnoreCase))
                Log.Warning(line.Trim());
        }

        if (!success)
            Log.Error(logMessage);
        else
            Log.Info(logMessage);

        if (!success)
        {
            output = output == null ? logOutput : $"Restore output: ```\n{output}\n```\n Build output: \n```\n{logOutput}\n```\n";
        }

        return success;
    }

    /// <summary>
    /// Translate a known build/restore failure pattern into a human-readable hint.
    /// Returns null if the failure is not recognized.
    /// </summary>
    public static string? ExplainBuildFailure(string? buildOutput)
    {
        if (string.IsNullOrEmpty(buildOutput))
            return null;

        // DOTNET_NOT_FOUND: synthetic marker emitted by RunCommand when the
        // dotnet executable couldn't be launched (typically because the .NET
        // SDK is not installed, or installed but not yet on PATH).
        if (buildOutput.StartsWith(DotnetNotFoundMarker, StringComparison.Ordinal))
        {
            var reasonIndex = buildOutput.IndexOf(NeedsSdkMarker, StringComparison.Ordinal);
            if (reasonIndex >= 0)
            {
                var reason = buildOutput[(reasonIndex + NeedsSdkMarker.Length)..].Trim();
                return $"""
                        This project needs the .NET SDK to compile because it has {reason}, but the `dotnet` command was not found in PATH.

                        Fix: install the .NET SDK from https://dotnet.microsoft.com/download, or remove what needs it from the project.
                        """;
            }

            return "TiXL needs the .NET SDK to compile your projects, but the `dotnet` " +
                   "command was not found in PATH.\n\n" +
                   "Fix: install the .NET SDK from https://dotnet.microsoft.com/download. " +
                   "If you just installed it, sign out and back in (or reboot) so PATH " +
                   "refreshes — the installer doesn't push the change to already-running " +
                   "processes.";
        }

        // NU1100: Unable to resolve '<package>' for '<tfm>'
        // Most common cause: the matching .NET SDK / targeting pack for that TFM
        // is not installed on this machine.
        var nu1100 = _nu1100Regex.Match(buildOutput);
        if (nu1100.Success)
        {
            var pkg = nu1100.Groups[1].Value;
            var tfm = nu1100.Groups[2].Value;
            return $"NuGet could not resolve '{pkg}' for target framework '{tfm}'.\n\n" +
                   $"This usually means the .NET SDK / targeting pack for '{tfm}' " +
                   $"is not installed on this machine.\n\n" +
                   $"Fix: install the matching .NET SDK from https://dotnet.microsoft.com/download " +
                   $"(make sure it includes the targeting pack for '{tfm}'), or update the project's " +
                   $"<TargetFramework> to a TFM you do have installed.";
        }

        return null;
    }

    /** Emitted by RunCommand when the dotnet executable could not be started. */
    private const string DotnetNotFoundMarker = "DOTNET_NOT_FOUND";

    /** Appended to a failed SDK build's output when the in-process compiler had sent the project to the SDK. */
    private const string NeedsSdkMarker = "NEEDS_SDK_BECAUSE:";

    private static readonly Lazy<CompilerSupport> _compilerSupport = new(() => new CompilerSupport(Path.Combine(FileLocations.StartFolder, "CompilerSupport")));

    private static readonly Regex _nu1100Regex = new(
        @"NU1100:\s*Unable to resolve '([^']+)' for '([^']+)'",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public enum BuildMode
    {
        Debug,
        Release
    }

    private static readonly FrozenDictionary<CompilerOptions.Verbosity, string> _verbosityArgs = new Dictionary<CompilerOptions.Verbosity, string>()
                                                                                                     {
                                                                                                         { CompilerOptions.Verbosity.Quiet, "q" },
                                                                                                         { CompilerOptions.Verbosity.Minimal, "m" },
                                                                                                         { CompilerOptions.Verbosity.Normal, "n" },
                                                                                                         { CompilerOptions.Verbosity.Detailed, "d" },
                                                                                                         { CompilerOptions.Verbosity.Diagnostic, "diag" }
                                                                                                     }.ToFrozenDictionary();

    private static readonly StringBuilder _failureLogSb = new();
}

/** Public interface so options can be used in user settings */
public static class CompilerOptions
{
    public enum Verbosity
    {
        Quiet,
        Minimal,
        Normal,
        Detailed,
        Diagnostic
    }
}