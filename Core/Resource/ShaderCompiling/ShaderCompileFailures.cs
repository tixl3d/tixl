#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using T3.Core.DataTypes;
using T3.Core.Logging;
using T3.Core.Operator;
using T3.Core.Operator.Slots;
using T3.Core.Settings;

namespace T3.Core.Resource.ShaderCompiling;

/// <summary>
/// Keeps the shaders that failed to compile, with the source that was handed to the compiler and the operator
/// that asked for it.
/// </summary>
/// <remarks>
/// A generated shader exists only in memory, so when one fails there is nothing to open and read - and a
/// single bad line in one field node fails the whole assembled shader, which then draws nothing at all. The
/// log says what the compiler disliked; this says what it was looking at. Kept small and in memory, with the
/// source also written next to the other temp files so external tools can be pointed straight at it.
/// </remarks>
public static class ShaderCompileFailures
{
    public sealed record Failure(
        DateTime TimeUtc,
        string Name,
        string EntryPoint,
        string Reason,
        string OwnerPath,
        Guid OwnerId,
        string? SourcePath,
        int SourceLineCount,
        string SourceCode,
        IReadOnlyList<Diagnostic> Diagnostics);

    /// <summary>One error or warning the compiler reported.</summary>
    /// <param name="File">Empty when it points into the compiled source itself, otherwise the included file's name.</param>
    /// <param name="Line">1-based; 0 when the compiler gave no location.</param>
    /// <param name="Column">1-based; 0 when unknown.</param>
    public readonly record struct Diagnostic(bool IsError, string File, int Line, int Column, string Text);

    /// <summary>Most recent first. A snapshot, safe to walk while compilation continues.</summary>
    public static IReadOnlyList<Failure> Recent
    {
        get
        {
            lock (_lock)
                return _failures.ToArray();
        }
    }

    /// <summary>Live diagnostics belong to a shader input, not to the text it may share with another operator.</summary>
    public static IReadOnlyList<Diagnostic> GetDiagnostics(InputSlot<string> code)
        => _byCode.TryGetValue(code, out var failure) && failure.SourceCode == code.Value ? failure.Diagnostics : [];

    internal static void ClearDiagnostics(InputSlot<string> code) => _byCode.Remove(code);

    /// <summary>The most recent historical failure of exactly this source.</summary>
    public static bool TryFindBySource(string sourceCode, [NotNullWhen(true)] out Failure? failure)
    {
        lock (_lock)
        {
            foreach (var candidate in _failures)
            {
                if (candidate.SourceCode.Length != sourceCode.Length || !string.Equals(candidate.SourceCode, sourceCode, StringComparison.Ordinal))
                    continue;

                failure = candidate;
                return true;
            }
        }

        failure = null;
        return false;
    }

    /// <summary>Clear the history without hiding problems on live shader inputs.</summary>
    public static void Clear()
    {
        lock (_lock)
            _failures.Clear();
    }

    internal static void Record<TShader>(ShaderCompiler.ShaderCompilationArgs args, string reason, IReadOnlyList<Diagnostic> diagnostics)
        where TShader : AbstractShader
    {
        var (ownerPath, ownerId) = DescribeOwner(args.Owner);
        var sourcePath = TryWriteSource(args.Name, args.EntryPoint, args.SourceCode);

        var failure = new Failure(DateTime.UtcNow, args.Name, args.EntryPoint, reason, ownerPath, ownerId, sourcePath,
                                  CountLines(args.SourceCode), args.SourceCode, diagnostics);
        if (args.Owner is IShaderCodeOperator<TShader> op)
            _byCode.AddOrUpdate(op.Code, failure);

        lock (_lock)
        {
            _failures.Insert(0, failure);
            if (_failures.Count > MaxKept)
                _failures.RemoveRange(MaxKept, _failures.Count - MaxKept);
        }
    }

    /// <summary>The op that asked for the shader, and the chain of parents that leads to it.</summary>
    private static (string Path, Guid Id) DescribeOwner(IResourceConsumer? owner)
    {
        if (owner is not Instance instance)
            return (owner?.Package?.DisplayName ?? string.Empty, Guid.Empty);

        var id = instance.SymbolChildId;
        var names = new List<string>();

        for (var op = instance; op != null; op = op.Parent)
        {
            names.Add(op.Symbol.Name);
            if (names.Count > 32)
                break;
        }

        names.Reverse();
        return (string.Join(" / ", names), id);
    }

    /// <summary>
    /// Writes the source so it can be compiled by hand. Failing to write must never mask the compile error
    /// that is being reported, so the path is simply left out.
    /// </summary>
    private static string? TryWriteSource(string name, string entryPoint, string sourceCode)
    {
        try
        {
            // Beside the logs and crash reports rather than in the temp folder: this is a diagnostic the
            // user is explicitly pointed at, and nobody goes looking in a temp folder.
            var logDirectory = FileWriter.Instance?.LogDirectory;
            if (string.IsNullOrEmpty(logDirectory))
                return null;

            var folder = Path.Combine(logDirectory, "ShaderErrors");
            Directory.CreateDirectory(folder);

            // Numbered, because the interesting names repeat: every generated pixel shader is called
            // "PixelShader @psMain", and one overwriting the next would leave only the last one to look at.
            var safeName = string.Join("_", $"{name}_{entryPoint}".Split(Path.GetInvalidFileNameChars()));
            var index = Interlocked.Increment(ref _writeCounter);
            var path = Path.Combine(folder, $"{safeName}.{index:00}.hlsl");
            File.WriteAllText(path, sourceCode);
            return path;
        }
        catch (Exception e)
        {
            Log.Debug($"Could not keep a copy of the failed shader '{name}': {e.Message}");
            return null;
        }
    }

    private static int CountLines(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        var lines = 1;
        foreach (var c in text)
        {
            if (c == '\n')
                lines++;
        }

        return lines;
    }

    /// <summary>Enough to cover one frame's worth of breakage without holding many megabytes of source.</summary>
    private const int MaxKept = 16;

    private static int _writeCounter;
    private static readonly Lock _lock = new();
    private static readonly List<Failure> _failures = [];
    private static readonly ConditionalWeakTable<InputSlot<string>, Failure> _byCode = new();
}
