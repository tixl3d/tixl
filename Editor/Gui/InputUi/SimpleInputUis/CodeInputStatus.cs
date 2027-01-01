#nullable enable
using System.Reflection;
using System.Text.RegularExpressions;
using ImGuiNET;
using T3.Core.DataTypes;
using T3.Core.Operator;
using T3.Core.Operator.Interfaces;
using T3.Core.Operator.Slots;
using T3.Core.Resource.ShaderCompiling;
using T3.Editor.UiModel;

namespace T3.Editor.Gui.InputUi.SimpleInputUis;

/// <summary>
/// The problem to show below a <see cref="StringInputUi.UsageType.Code"/> input. Ops that report it themselves
/// implement <see cref="IInputStatusProvider"/>. For template-based ops like the Custom* shaders, the error comes from
/// a child shader op compiling the spliced source: it is shown below the code input whose text contains the error
/// line (with the line counted within that input), otherwise below the op's first code input. Errors in included files
/// and inputs whose text occurs more than once in the source are never mapped, because their line would be a guess.
/// </summary>
internal static partial class CodeInputStatus
{
    public static bool TryGet(Instance instance, Guid inputId, out InputStatus status)
    {
        if (instance is IInputStatusProvider provider)
            return provider.TryGetInputStatus(inputId, out status);

        Update(instance);
        if (_message != null && _inputId == inputId)
        {
            status = new InputStatus(_message, _line, _isError);
            return true;
        }

        status = default;
        return false;
    }

    /// <summary>
    /// For the code editor: the source a child shader op compiled from this input's text, the line the text starts at in
    /// it (0 when it can't be found exactly once) and every problem the compiler reported, empty when it compiled.
    /// </summary>
    public static bool TryGetCompiledSource(Instance instance, Guid inputId, out string compiledSource, out int firstLine,
                                            out IReadOnlyList<ShaderCompileFailures.Diagnostic> diagnostics)
    {
        compiledSource = string.Empty;
        firstLine = 0;
        diagnostics = [];
        if (instance.Children.Count == 0 || !TryGetText(instance, inputId, out var code))
            return false;

        Update(instance);
        // Repeated snippets still belong to the failing shader, even when we can't map a line.
        var cachedSource = ReferenceEquals(code, _contextCode) ? _contextSource : null;
        if (_source != null && (ReferenceEquals(_source, cachedSource) || _source.Contains(code, StringComparison.Ordinal)))
        {
            compiledSource = _source;
            diagnostics = _diagnostics;
        }
        else
        {
            var slot = FindSourceContaining(instance, code, cachedSource, 0);
            if (slot?.Value == null)
                return false;

            compiledSource = slot.Value;
            diagnostics = ShaderCompileFailures.GetDiagnostics(slot);
        }

        // Only the line mapping depends on the text. Identical sources can have different compile results.
        if (!ReferenceEquals(compiledSource, cachedSource))
        {
            _contextSource = compiledSource;
            _contextCode = code;
            var start = FindUniqueStart(compiledSource, code);
            _contextFirstLine = start < 0 ? 0 : CountLines(compiledSource, start) + 1;
        }

        firstLine = _contextFirstLine;
        return true;
    }

    /** Once per frame and instance; the mapping is redone only when the error or the source changed. */
    private static void Update(Instance instance)
    {
        var frame = ImGui.GetFrameCount();
        var sameInstance = ReferenceEquals(instance, _instance);
        if (sameInstance && frame == _frame)
            return;

        _instance = instance;
        _frame = frame;
        string? rawMessage = null;
        InputSlot<string>? slot = null;
        _isError = FindShaderStatus(instance, 0, ref rawMessage, ref slot);
        if (rawMessage == null)
        {
            _message = null;
            _source = null;
            _diagnostics = [];
            return;
        }

        var source = slot?.Value;
        var diagnostics = slot != null ? ShaderCompileFailures.GetDiagnostics(slot) : [];
        if (sameInstance && ReferenceEquals(rawMessage, _rawMessage) && ReferenceEquals(source, _source)
                         && ReferenceEquals(diagnostics, _diagnostics) && _message != null)
            return;

        _rawMessage = rawMessage;
        _source = source;
        _diagnostics = diagnostics;
        MapToCodeInput(instance, rawMessage, source);
    }

    private static void MapToCodeInput(Instance instance, string rawMessage, string? source)
    {
        _message = rawMessage;
        _line = 0;
        _inputId = Guid.Empty;

        var lineMatch = LineRegex().Match(rawMessage);
        var errorLine = lineMatch.Success && IsInCompiledSource(rawMessage, lineMatch) ? int.Parse(lineMatch.Groups[1].Value) : 0;
        var symbolUi = instance.GetSymbolUi();
        foreach (var definition in instance.Symbol.InputDefinitions)
        {
            if (!symbolUi.InputUis.TryGetValue(definition.Id, out var inputUi) || inputUi is not StringInputUi { Usage: StringInputUi.UsageType.Code })
                continue;

            if (_inputId == Guid.Empty)
                _inputId = definition.Id;

            if (errorLine == 0 || source == null || !TryGetText(instance, definition.Id, out var code))
                continue;

            var start = FindUniqueStart(source, code);
            if (start < 0)
                continue;

            var firstLine = CountLines(source, start) + 1;
            var lineCount = CountLines(code, code.Length) + 1;
            if (errorLine < firstLine || errorLine >= firstLine + lineCount)
                continue;

            _inputId = definition.Id;
            _line = errorLine - firstLine + 1;
            _message = FormatMappedMessage(rawMessage, lineMatch, _line);
            return;
        }
    }

    /// <summary>
    /// The compilers report "Line N: text", then the file and an optional hint, each after a blank line. Mapped into the
    /// input, the "Failed to compile" prefix and the file only repeat what the field shows; the hint stays.
    /// </summary>
    private static string FormatMappedMessage(string rawMessage, Match lineMatch, int line)
    {
        var paragraphs = rawMessage[(lineMatch.Index + lineMatch.Length)..].Split("\n\n");
        var text = $"Line {line}:{paragraphs[0]}";
        return paragraphs.Length > 2 ? $"{text}\n{string.Join("\n", paragraphs, 2, paragraphs.Length - 2)}" : text;
    }

    /// <summary>
    /// Whether the reported line is in the compiled source and not in one of its includes. The kept diagnostics say so
    /// directly; without them, the compilers name the source "Failed to compile NAME: Line N: text", a blank line and NAME.
    /// </summary>
    private static bool IsInCompiledSource(string rawMessage, Match lineMatch)
    {
        foreach (var diagnostic in _diagnostics)
        {
            if (diagnostic.IsError)
                return diagnostic.File.Length == 0;
        }

        const string prefix = "Failed to compile ";
        var nameEnd = lineMatch.Index - 2;
        if (!rawMessage.StartsWith(prefix, StringComparison.Ordinal) || nameEnd <= prefix.Length)
            return true;

        var name = rawMessage[prefix.Length..nameEnd];
        var locationStart = rawMessage.IndexOf("\n\n", lineMatch.Index, StringComparison.Ordinal);
        if (locationStart < 0)
            return true;

        locationStart += 2;
        var locationEnd = rawMessage.IndexOf('\n', locationStart);
        var location = locationEnd < 0 ? rawMessage[locationStart..] : rawMessage[locationStart..locationEnd];
        return string.Equals(location, name, StringComparison.Ordinal);
    }

    /** -1 unless the text occurs exactly once, e.g. a short define could also match inside the template. */
    private static int FindUniqueStart(string source, string code)
    {
        var start = source.IndexOf(code, StringComparison.Ordinal);
        if (start < 0 || source.IndexOf(code, start + 1, StringComparison.Ordinal) >= 0)
            return -1;

        return start;
    }

    /** The code slot of a child shader op (up to two levels down) that contains the text, compiled or not. */
    private static InputSlot<string>? FindSourceContaining(Instance instance, string code, string? cachedSource, int depth)
    {
        foreach (var child in instance.Children.Values)
        {
            if (GetShaderCodeProperty(child.GetType())?.GetValue(child) is InputSlot<string> { Value: { } childSource } slot
                && (ReferenceEquals(childSource, cachedSource) || childSource.Contains(code, StringComparison.Ordinal)))
                return slot;

            if (depth < MaxDepth && FindSourceContaining(child, code, cachedSource, depth + 1) is { } found)
                return found;
        }

        return null;
    }

    /// <summary>Stop at the first error. Keep the first slow-compile note only if no child failed.</summary>
    private static bool FindShaderStatus(Instance instance, int depth, ref string? message, ref InputSlot<string>? slot)
    {
        foreach (var child in instance.Children.Values)
        {
            var codeProperty = GetShaderCodeProperty(child.GetType());
            if (codeProperty != null
                && child is IStatusProvider statusProvider
                && statusProvider.GetStatusLevel() >= IStatusProvider.StatusLevel.Warning
                && statusProvider.GetStatusMessage() is { Length: > 0 } childMessage)
            {
                var isNote = childMessage.StartsWith(IShaderCodeOperator<AbstractShader>.SlowCompilePrefix, StringComparison.Ordinal);
                if (!isNote || message == null)
                {
                    message = childMessage;
                    slot = codeProperty.GetValue(child) as InputSlot<string>;
                }

                if (!isNote)
                    return true;
            }

            if (depth < MaxDepth && FindShaderStatus(child, depth + 1, ref message, ref slot))
                return true;
        }

        return false;
    }

    /** The Code slot of an IShaderCodeOperator&lt;T&gt;, cached per type; null for other ops. */
    private static PropertyInfo? GetShaderCodeProperty(Type type)
    {
        if (_shaderCodeProperties.TryGetValue(type, out var property))
            return property;

        foreach (var implemented in type.GetInterfaces())
        {
            if (implemented.IsGenericType && implemented.GetGenericTypeDefinition() == typeof(IShaderCodeOperator<>))
            {
                property = implemented.GetProperty("Code");
                break;
            }
        }

        _shaderCodeProperties[type] = property;
        return property;
    }

    private static bool TryGetText(Instance instance, Guid inputId, out string text)
    {
        foreach (var input in instance.Inputs)
        {
            if (input.Id != inputId || input is not InputSlot<string> stringInput)
                continue;

            text = stringInput.Value ?? stringInput.TypedInputValue.Value ?? string.Empty;
            return text.Length > 0;
        }

        text = string.Empty;
        return false;
    }

    private static int CountLines(string text, int end)
    {
        var count = 0;
        for (var index = 0; index < end; index++)
        {
            if (text[index] == '\n')
                count++;
        }

        return count;
    }

    [GeneratedRegex(@"Line (\d+):")]
    private static partial Regex LineRegex();

    private const int MaxDepth = 2;

    private static readonly Dictionary<Type, PropertyInfo?> _shaderCodeProperties = new();
    private static Instance? _instance;
    private static int _frame;
    private static string? _rawMessage;
    private static string? _source;
    private static IReadOnlyList<ShaderCompileFailures.Diagnostic> _diagnostics = [];
    private static string? _message;
    private static int _line;
    private static bool _isError;
    private static Guid _inputId;

    private static string? _contextSource;
    private static string? _contextCode;
    private static int _contextFirstLine;
}
