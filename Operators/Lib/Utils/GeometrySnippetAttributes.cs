#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Lets the C# snippets of geometry ops read attributes as <c>@Name</c> (Houdini style). Each name becomes a typed
/// array field of the generated class, indexed by the element <c>i</c>; <c>@P</c> is the element position <c>p</c>.
/// An attribute on the op's domain is passed as is, one on another domain is averaged by
/// <see cref="GeometryAttributeConverter"/>.
/// The snippet recompiles only when the code or an attribute's type changes.
/// </summary>
internal sealed partial class GeometrySnippetAttributes
{
    /// <summary>The code with every <c>@Name</c> replaced; valid after <see cref="Parse"/>.</summary>
    public string Code { get; private set; } = string.Empty;

    public void Parse(string code)
    {
        _names.Clear();
        Code = AttributePattern().Replace(code, match =>
                                                {
                                                    var name = match.Groups[1].Value;
                                                    if (name == "P")
                                                        return "p";

                                                    var index = _names.FindIndex(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
                                                    if (index < 0)
                                                    {
                                                        index = _names.Count;
                                                        _names.Add(name);
                                                    }

                                                    return $"{FieldPrefix}{index}[i]";
                                                });

        while (_current.Count < _names.Count)
            _current.Add(default);
    }

    /// <summary>Finds the referenced attributes on <paramref name="geometry"/>.</summary>
    /// <returns>False with <paramref name="error"/> when one is missing or not numeric.</returns>
    public bool Resolve(Geometry geometry, AttributeDomain domain, out string? error)
    {
        error = null;
        _lastTargetDomain = domain;
        for (var index = 0; index < _names.Count; index++)
        {
            var name = _names[index];
            var attribute = GeometryAttributeConverter.Find(geometry.Attributes, name, domain);
            if (attribute == null)
            {
                error = GetMissingMessage(geometry, domain, name);
                return false;
            }

            if (GetTypeName(attribute) == null)
            {
                error = $"'@{name}' is a {attribute.ValueType.Name}; snippets read float, int and vector attributes.";
                return false;
            }

            _current[index] = attribute;
        }

        UpdateConversionNote();
        return true;
    }

    /// <summary>Which attributes are converted from another domain, e.g. "@Normal: averaged from vertices"; empty when none.</summary>
    public string ConversionNote { get; private set; } = string.Empty;

    /** Rebuilt only when the source domains change, so an unchanged snippet doesn't allocate per frame. */
    private void UpdateConversionNote()
    {
        var signature = _names.Count;
        for (var index = 0; index < _names.Count; index++)
            signature = HashCode.Combine(signature, _current[index]!.Domain, _names[index]);

        signature = HashCode.Combine(signature, _lastTargetDomain);
        if (signature == _noteSignature)
            return;

        _noteSignature = signature;
        var builder = new StringBuilder();
        for (var index = 0; index < _names.Count; index++)
        {
            var attribute = _current[index]!;
            if (attribute.Domain == _lastTargetDomain)
                continue;

            builder.Append(builder.Length == 0 ? "" : ", ")
                   .Append('@').Append(attribute.Name)
                   .Append(' ').Append(GeometryAttributeConverter.GetReductionLabel(attribute, GeometryAttributeConverter.Reductions.Average))
                   .Append(' ').Append(GeometryAttributeConverter.GetDomainLabel(attribute.Domain));
        }

        ConversionNote = builder.ToString();
    }

    /// <summary>Identifies the referenced attributes' types, so a failed compile is only retried after they change.</summary>
    public int GetTypeSignature()
    {
        var hash = _names.Count;
        for (var index = 0; index < _names.Count; index++)
            hash = HashCode.Combine(hash, _current[index]?.ValueType);

        return hash;
    }

    /// <summary>True when the referenced attributes' types differ from the compiled snippet's fields.</summary>
    public bool NeedsCompile()
    {
        if (_compiledTypes.Count != _names.Count)
            return true;

        for (var index = 0; index < _names.Count; index++)
        {
            if (_compiledTypes[index] != _current[index]!.ValueType)
                return true;
        }

        return false;
    }

    /// <summary>Field declarations for the generated class, after a successful <see cref="Resolve"/>.</summary>
    public string GetFieldDeclarations()
    {
        var builder = new StringBuilder();
        for (var index = 0; index < _names.Count; index++)
        {
            var typeName = GetTypeName(_current[index]!);
            builder.Append($"    public static {typeName}[] {FieldPrefix}{index} = Array.Empty<{typeName}>();\n");
        }

        return builder.ToString();
    }

    /// <summary>Records the fields of the class that compiled; null when compiling failed.</summary>
    public void SetCompiledType(Type? compiledType)
    {
        // A failed compile keeps the previous delegate; it must not run against fields it doesn't have
        _isDisabled = compiledType == null && (_fields.Count > 0 || _names.Count > 0);
        _compiledTypes.Clear();
        _fields.Clear();
        if (compiledType == null)
            return;

        for (var index = 0; index < _names.Count; index++)
        {
            _compiledTypes.Add(_current[index]!.ValueType);
            _fields.Add(compiledType.GetField(FieldPrefix + index, BindingFlags.Public | BindingFlags.Static)!);
        }
    }

    /// <summary>Hands the attribute values of the last <see cref="Resolve"/> to the compiled snippet.</summary>
    /// <returns>False when the compiled snippet doesn't match the attributes, e.g. after a failed recompile.</returns>
    public bool Bind(Geometry geometry, AttributeDomain domain)
    {
        if (_isDisabled || NeedsCompile() || _fields.Count != _names.Count)
            return false;

        while (_buffers.Count < _names.Count)
            _buffers.Add(null);

        for (var index = 0; index < _names.Count; index++)
        {
            var attribute = _current[index]!;
            var buffer = _buffers[index];
            var converted = _converter.Convert(geometry, attribute, domain, ref buffer);
            _buffers[index] = buffer;
            _fields[index].SetValue(null, GetValues(converted));
        }

        return true;
    }

    private static Array GetValues(GeometryAttribute attribute)
    {
        return attribute switch
                   {
                       GeometryAttribute<float> floats    => floats.Values,
                       GeometryAttribute<int> ints        => ints.Values,
                       GeometryAttribute<Vector2> vectors => vectors.Values,
                       GeometryAttribute<Vector3> vectors => vectors.Values,
                       GeometryAttribute<Vector4> vectors => vectors.Values,
                       _                                  => Array.Empty<float>(),
                   };
    }

    private static string? GetTypeName(GeometryAttribute attribute)
    {
        return attribute switch
                   {
                       GeometryAttribute<float>   => "float",
                       GeometryAttribute<int>     => "int",
                       GeometryAttribute<Vector2> => "Vector2",
                       GeometryAttribute<Vector3> => "Vector3",
                       GeometryAttribute<Vector4> => "Vector4",
                       _                          => null,
                   };
    }

    /** Names what is available instead; cached while the geometry and the name stay the same. */
    private string GetMissingMessage(Geometry geometry, AttributeDomain domain, string name)
    {
        if (ReferenceEquals(geometry, _missingGeometry) && geometry.Version == _missingVersion && domain == _missingDomain && name == _missingName)
            return _missingMessage;

        var builder = new StringBuilder($"No attribute @{name} on this geometry.");
        var count = 0;
        foreach (var available in GeometryAttributeChoices.GetAttributeNames(geometry, null, floatsOnly: false))
        {
            var attribute = GeometryAttributeConverter.Find(geometry.Attributes, available, domain);
            if (attribute == null || GetTypeName(attribute) == null)
                continue;

            builder.Append(count++ == 0 ? " Available: @" : ", @").Append(attribute.Name);
        }

        if (count == 0)
            builder.Append(" It has none; write one upstream, e.g. with [CustomGeometryAttribute] or [SelectGeometry].");

        _missingGeometry = geometry;
        _missingVersion = geometry.Version;
        _missingDomain = domain;
        _missingName = name;
        _missingMessage = builder.ToString();
        return _missingMessage;
    }

    [GeneratedRegex(@"(?<![\w""])@([A-Za-z_][A-Za-z0-9_]*)")]
    private static partial Regex AttributePattern();

    private const string FieldPrefix = "__attribute";

    private readonly List<string> _names = [];
    private readonly List<GeometryAttribute?> _current = [];
    private readonly List<Type> _compiledTypes = [];
    private readonly List<FieldInfo> _fields = [];
    private readonly List<GeometryAttribute?> _buffers = [];
    private readonly GeometryAttributeConverter _converter = new();
    private bool _isDisabled;
    private AttributeDomain _lastTargetDomain;
    private int _noteSignature;
    private Geometry? _missingGeometry;
    private int _missingVersion;
    private AttributeDomain _missingDomain;
    private string? _missingName;
    private string _missingMessage = string.Empty;
}
