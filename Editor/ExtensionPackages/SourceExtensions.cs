#nullable enable
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using T3.Core.Compilation;
using T3.Core.Settings;
using T3.Editor.Compilation;
using T3.OperatorCompiler;

namespace T3.Editor.ExtensionPackages;

/// <summary>
/// Extensions installed as a project (csproj, Symbols/, Assets/) instead of a build. The editor compiles each one
/// with its built-in compiler, in the configuration it uses for user projects, and compiles it again whenever the
/// editor assemblies it references change. So a source extension isn't tied to the TiXL version it was published for.
/// </summary>
internal static class SourceExtensions
{
    /** The first compile errors of extensions that could not be compiled in this session, by extension name. */
    public static IReadOnlyDictionary<string, string> CompileFailures => _compileFailures;

    /** True if the folder holds a project to compile rather than a build. */
    public static bool IsSourceExtension(string directory) => TryFindProjectFile(directory, out _);

    /// <summary>
    /// Returns the folder with the extension's assembly and package info, compiling the extension first if its build
    /// doesn't match this editor. Returns false, logs the errors and records them in <see cref="CompileFailures"/> if
    /// it doesn't compile.
    /// </summary>
    public static bool TryGetBuildDirectory(string directory, [NotNullWhen(true)] out string? buildDirectory)
    {
        var name = Path.GetFileName(directory);
        _compileFailures.Remove(name);
        buildDirectory = null;

        if (!TryFindProjectFile(directory, out var projectPath))
        {
            RecordFailure(name, "The extension has no single project file.");
            return false;
        }

        var output = Path.Combine(directory, BuildFolder);
        var fingerprintPath = Path.Combine(output, FingerprintFileName);
        if (TryGetAssemblyPath(output, out var existingAssembly)
            && File.Exists(fingerprintPath)
            && File.ReadAllText(fingerprintPath) == ComputeEditorFingerprint(existingAssembly))
        {
            buildDirectory = output;
            return true;
        }

        CompileResult result;
        try
        {
            if (File.Exists(fingerprintPath))
                File.Delete(fingerprintPath);
            result = InProcessCompiler.Compile(projectPath, CsProjectFile.EditorBuildMode.ToString(), output, Compiler.InProcessCompilerSupport);
        }
        catch (Exception e)
        {
            RecordFailure(name, e.Message);
            return false;
        }

        switch (result.Outcome)
        {
            case CompileOutcome.Succeeded when TryGetAssemblyPath(output, out var assemblyPath):
                try
                {
                    File.WriteAllText(fingerprintPath, ComputeEditorFingerprint(assemblyPath));
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    // Without a fingerprint the next start compiles again, which is slower but correct
                    Log.Warning($"Could not record the build of extension {name}: {e.Message}");
                }

                Log.Info($"Compiled extension {name} in {result.ElapsedMs}ms");
                buildDirectory = output;
                return true;
            case CompileOutcome.NeedsSdk:
                RecordFailure(name, $"It can't be compiled inside TiXL: {string.Join(", ", result.NeedsSdkReasons)}");
                return false;
            default:
                RecordFailure(name, string.Join('\n', result.Errors.Take(MaxReportedErrors)));
                return false;
        }
    }

    private static bool TryFindProjectFile(string directory, [NotNullWhen(true)] out string? projectPath)
    {
        var projectFiles = Directory.GetFiles(directory, "*.csproj", SearchOption.TopDirectoryOnly);
        projectPath = projectFiles.Length == 1 ? projectFiles[0] : null;
        return projectPath != null;
    }

    private static bool TryGetAssemblyPath(string buildDirectory, [NotNullWhen(true)] out string? assemblyPath)
    {
        assemblyPath = null;
        if (!File.Exists(Path.Combine(buildDirectory, ReleaseInfo.FileName))
            || !AssemblyInformation.TryLoadReleaseInfo(buildDirectory, out var releaseInfo))
            return false;

        var path = Path.Combine(buildDirectory, releaseInfo.AssemblyFileName + ".dll");
        if (!File.Exists(path))
            return false;

        assemblyPath = path;
        return true;
    }

    /// <summary>
    /// The TiXL version plus the module version id of every editor assembly the extension's build references. Deterministic
    /// builds change the id exactly when an assembly's content changes, so a Core update triggers a compile and an
    /// unrelated rebuild doesn't.
    /// </summary>
    private static string ComputeEditorFingerprint(string extensionAssemblyPath)
    {
        var fingerprint = new StringBuilder(Program.Version.ToString());
        try
        {
            using var stream = File.OpenRead(extensionAssemblyPath);
            using var peReader = new PEReader(stream);
            var metadata = peReader.GetMetadataReader();
            var referenceNames = new List<string>();
            foreach (var handle in metadata.AssemblyReferences)
                referenceNames.Add(metadata.GetString(metadata.GetAssemblyReference(handle).Name));
            referenceNames.Sort(StringComparer.Ordinal);

            foreach (var referenceName in referenceNames)
            {
                var editorAssemblyPath = Path.Combine(FileLocations.StartFolder, referenceName + ".dll");
                if (File.Exists(editorAssemblyPath))
                    fingerprint.Append(' ').Append(referenceName).Append('=').Append(ReadModuleVersionId(editorAssemblyPath));
            }
        }
        catch (Exception e) when (e is IOException or BadImageFormatException or UnauthorizedAccessException)
        {
            // An unreadable build never matches, so it gets compiled again
            fingerprint.Append(" unreadable");
        }

        return fingerprint.ToString();
    }

    private static Guid ReadModuleVersionId(string assemblyPath)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var peReader = new PEReader(stream);
        var metadata = peReader.GetMetadataReader();
        return metadata.GetGuid(metadata.GetModuleDefinition().Mvid);
    }

    private static void RecordFailure(string name, string message)
    {
        _compileFailures[name] = message;
        Log.Warning($"Skipping extension {name}: it doesn't compile with this version of TiXL.\n{message}");
    }

    /** Inside .temp, so a project-layout package ignores it and replacing the extension removes it. */
    private const string BuildFolder = ".temp/build";

    private const string FingerprintFileName = "editor-fingerprint.txt";
    private const int MaxReportedErrors = 5;

    private static readonly Dictionary<string, string> _compileFailures = new();
}
