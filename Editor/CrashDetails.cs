#nullable enable
using System.Diagnostics;
using System.Reflection;
using System.Text;

namespace T3.Editor;

/// <summary>
/// Condenses an exception for the crash dialog: its type, its message and one short line per call. The log and the
/// crash report file keep the complete text.
/// </summary>
internal static class CrashDetails
{
    /// <summary>
    /// The text for <see cref="T3.SystemUi.IMessageBoxProvider.ShowMessageBoxWithDetails"/>: a paragraph for the
    /// exception and each of its causes, with "Type.Method() in File.cs:line" for every call.
    /// </summary>
    public static string Format(Exception? exception)
    {
        var builder = new StringBuilder();
        if (exception == null)
        {
            builder.Append("\tCall stack\n\n");
            AppendCalls(builder, new StackTrace(1, true));
            return builder.ToString();
        }

        var prefix = string.Empty;
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (current != exception)
                builder.Append('\n');

            var typeName = current.GetType().FullName ?? current.GetType().Name;
            var nameStart = typeName.LastIndexOf('.') + 1;
            builder.Append(prefix).Append(typeName.AsSpan(0, nameStart)).Append('\t').Append(typeName.AsSpan(nameStart)).Append("\n\n");

            // Without a message of its own an exception only repeats its type.
            var hasMessage = current.Message != $"Exception of type '{typeName}' was thrown.";
            var message = hasMessage ? current.Message : string.Empty;
            foreach (var line in message.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                builder.Append(line.Replace('\t', ' ')).Append('\n');
            }

            if (message.Length > 0)
                builder.Append('\n');

            AppendCalls(builder, new StackTrace(current, true));
            prefix = "Caused by ";
        }

        return builder.ToString();
    }

    private static void AppendCalls(StringBuilder builder, StackTrace stackTrace)
    {
        // Between two operators the stack only repeats how slots pull their values. That matters just where a slot itself failed.
        var isAtFailure = true;
        var hiddenSlotCalls = 0;
        foreach (var frame in stackTrace.GetFrames())
        {
            var method = frame.GetMethod();
            if (method == null)
                continue;

            var typeNamespace = method.DeclaringType?.Namespace ?? string.Empty;
            if (typeNamespace is "System.Runtime.CompilerServices" or "System.Runtime.ExceptionServices")
                continue;

            if (typeNamespace != SlotNamespace)
            {
                isAtFailure = false;
            }
            else if (!isAtFailure)
            {
                hiddenSlotCalls++;
                continue;
            }

            var (typeName, methodName) = GetReadableName(method);
            builder.Append(typeName).Append('\t').Append(methodName).Append("()\t");
            var filePath = frame.GetFileName();
            if (!string.IsNullOrEmpty(filePath))
            {
                // Paths come from the machine that built the assembly, so either separator can appear.
                var nameStart = filePath.LastIndexOfAny(_pathSeparators) + 1;
                builder.Append(" in \t")
                       .Append(filePath.AsSpan(nameStart))
                       .Append("\t:")
                       .Append(frame.GetFileLineNumber());
            }

            builder.Append('\n');
        }

        if (hiddenSlotCalls > 0)
            builder.Append($"({hiddenSlotCalls} slot calls between operators not shown)\t\n");
    }

    /** "Type." and "Method" without namespace, parameters and generic arity; lambdas and async methods show the method they were written in. */
    private static (string Type, string Method) GetReadableName(MethodBase method)
    {
        var type = method.DeclaringType;
        var methodName = method.Name;
        while (type is { DeclaringType: not null } && type.Name.StartsWith('<'))
        {
            // The state machine of an async method or iterator: "<Load>d__5.MoveNext"
            if (!methodName.StartsWith('<'))
                methodName = type.Name;

            type = type.DeclaringType;
        }

        var end = methodName.IndexOf('>');
        if (methodName.StartsWith('<') && end > 1)
            methodName = methodName[1..end];

        methodName = methodName.TrimStart('.');
        if (type == null)
            return (string.Empty, methodName);

        var arity = type.Name.IndexOf('`');
        return ((arity > 0 ? type.Name[..arity] : type.Name) + ".", methodName);
    }

    private static readonly char[] _pathSeparators = ['/', '\\'];
    private const string SlotNamespace = "T3.Core.Operator.Slots";
}
