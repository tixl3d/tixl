#nullable enable
using Lib.Utils;
using T3.Core.Utils;

namespace Lib.geometry.modify;

/// <summary>
/// Adds random offsets to the positions or any other attribute of a Geometry, with one random value per element of a
/// domain; the CPU counterpart of [RandomizePoints]. An attribute stays on the domain it is stored on, and elements that
/// touch several others take their average, so a surface stays connected.
/// </summary>
[Guid("c0a7e5d2-4b1f-4e86-9d37-f52b8a6c1e94")]
internal sealed class RandomizeGeometry : Instance<RandomizeGeometry>, IStatusProvider, ICustomDropdownHolder
{
    [Output(Guid = "7d3e9b16-a842-4f5c-8e01-3c6fd92b75a8")]
    public readonly Slot<Geometry?> Result = new();

    public RandomizeGeometry()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var name = Attribute.GetValue(context)?.Trim() ?? string.Empty;
        var domain = Domain.GetValue(context).Clamp(0, 3) switch
                         {
                             (int)Domains.Points     => AttributeDomain.Point,
                             (int)Domains.Vertices   => AttributeDomain.Vertex,
                             (int)Domains.Primitives => AttributeDomain.Primitive,
                             _                       => AttributeDomain.Part,
                         };
        var range = Range.GetValue(context) * Strength.GetValue(context);
        var gainAndBias = GainAndBias.GetValue(context);
        var offsetMode = (OffsetModes)OffsetMode.GetValue(context).Clamp(0, 1);
        var space = (Spaces)Space.GetValue(context).Clamp(0, 1);
        var phase = RandomPhase.GetValue(context);
        var interpolation = (Interpolations)Interpolation.GetValue(context).Clamp(0, 2);
        var selectionName = GeometryAttributeChoices.ToSelectionValue(Selection.GetValue(context) ?? string.Empty);
        _statusMessage = string.Empty;
        _lastSource = source;

        if (source == null)
        {
            Result.Value = null;
            return;
        }

        if (name.Length == 0)
        {
            _statusMessage = "Set Attribute to what should be randomized, e.g. Position.";
            Result.Value = source;
            return;
        }

        var count = GeometryElements.GetCount(source, domain);
        if (count == 0 && domain == AttributeDomain.Part)
            _statusMessage = "The geometry has no parts.";

        // A Selection that is being written isn't limited by itself, as in [SetAttribute]
        if (selectionName.Length == 0 && GeometryAttributeChoices.WritesSelection(name))
            selectionName = GeometryAttributeChoices.All;

        _selection.Collect(source, domain, selectionName);
        if (_selection.MissingName.Length > 0)
            _statusMessage = $"No float attribute '{_selection.MissingName}'; nothing is randomized.";

        var offsets = CollectOffsets(domain, count, range, gainAndBias, offsetMode, phase, interpolation);

        _output.PrimitiveVertexOffsets = source.PrimitiveVertexOffsets;
        _output.VertexPoints = source.VertexPoints;
        _output.PrimitiveKind = source.PrimitiveKind;
        _output.PrimitiveClosed = source.PrimitiveClosed;
        _output.Attributes.Clear();
        for (var index = 0; index < source.Attributes.Count; index++)
            _output.Attributes.Add(source.Attributes[index]);

        if (string.Equals(name, PositionName, StringComparison.OrdinalIgnoreCase))
        {
            MovePoints(source, offsets, space);
        }
        else
        {
            _output.Positions = source.Positions;
            _output.Parts = source.Parts;
            RandomizeAttribute(source, name, offsets);
        }

        _output.InvalidateTopologyCaches();
        Result.Value = _output;
    }

    /** One random offset per element, faded by the selection. */
    private GeometryAttribute<Vector3> CollectOffsets(AttributeDomain domain, int count, Vector3 range, Vector2 gainAndBias, OffsetModes offsetMode,
                                                      float phase, Interpolations interpolation)
    {
        if (_offsets.Domain != domain)
            _offsets = new GeometryAttribute<Vector3>(OffsetsName, domain, count);

        _offsets.Resize(count);

        var appliesGainAndBias = gainAndBias != new Vector2(0.5f);
        for (var i = 0; i < count; i++)
        {
            // Each element changes to its next value at another time, so animating the phase doesn't pulse
            var elementHash = MathUtils.XxHash((uint)i);
            var elementPhase = phase + MathUtils.Hash01(elementHash);
            var step = MathF.Floor(elementPhase);
            var t = interpolation switch
                        {
                            Interpolations.None   => 0,
                            Interpolations.Linear => elementPhase - step,
                            _                     => MathUtils.SmootherStep(0, 1, elementPhase - step),
                        };
            var hash = elementHash + (uint)(int)step * StepHashStride;
            var random = new Vector3(GetRandom(hash, t), GetRandom(hash + 1, t), GetRandom(hash + 2, t));
            if (appliesGainAndBias)
            {
                random = new Vector3(random.X.ApplyGainAndBias(gainAndBias.X, gainAndBias.Y),
                                     random.Y.ApplyGainAndBias(gainAndBias.X, gainAndBias.Y),
                                     random.Z.ApplyGainAndBias(gainAndBias.X, gainAndBias.Y));
            }

            if (offsetMode == OffsetModes.Scatter)
                random = random * 2 - Vector3.One;

            _offsets.Values[i] = random * range * _selection.GetWeight(i);
        }

        return _offsets;
    }

    /// <summary>
    /// Fades between two random values. The mix of two values is more often in the middle, so it is spread out again to
    /// be equally likely everywhere between 0 and 1.
    /// </summary>
    private static float GetRandom(uint hash, float t)
    {
        var x = MathUtils.Lerp(MathUtils.Hash01(MathUtils.XxHash(hash)), MathUtils.Hash01(MathUtils.XxHash(hash + StepHashStride)), t);
        var small = MathF.Min(t, 1 - t);
        if (small < 1e-4f)
            return x;

        var large = 1 - small;
        if (x < small)
            return x * x / (2 * small * large);

        return x > large
                   ? 1 - (1 - x) * (1 - x) / (2 * small * large)
                   : (x - small * 0.5f) / large;
    }

    private void MovePoints(Geometry source, GeometryAttribute<Vector3> offsets, Spaces space)
    {
        var pointCount = source.PointCount;
        if (_positions.Length != pointCount)
            _positions = new Vector3[pointCount];

        var isPointSpace = space == Spaces.Point;
        if (isPointSpace)
            _orientations.Compute(source);

        var pointOffsets = Convert(source, offsets, AttributeDomain.Point);
        for (var point = 0; point < pointCount; point++)
        {
            var offset = isPointSpace ? Vector3.Transform(pointOffsets[point], _orientations.Rotations[point]) : pointOffsets[point];
            _positions[point] = source.Positions[point] + offset;
        }

        _output.Positions = _positions;

        // Parts that move as a whole take their pivot along and keep their normals
        var movesParts = offsets.Domain == AttributeDomain.Part && !isPointSpace;
        _output.Parts = movesParts ? MoveParts(source.Parts, offsets.Values) : source.Parts;
        if (!movesParts && source.Attributes.TryGet<Vector3>(GeometryAttributeNames.Normal, AttributeDomain.Vertex, out var normals))
            _output.Attributes.Add(_normalUpdater.Update(source, normals, _output));
    }

    /** Elements inside a larger one take its offset, others average what touches them: a point its faces, a face its points. */
    private Vector3[] Convert(Geometry source, GeometryAttribute<Vector3> offsets, AttributeDomain domain)
    {
        return ((GeometryAttribute<Vector3>)_converter.Convert(source, offsets, domain, ref _convertedOffsets)).Values;
    }

    private PrimitivePart[] MoveParts(PrimitivePart[] parts, Vector3[] offsets)
    {
        if (_parts.Length != parts.Length)
            _parts = new PrimitivePart[parts.Length];

        for (var i = 0; i < parts.Length; i++)
            _parts[i] = parts[i] with { Pivot = parts[i].Pivot + offsets[i] };

        return _parts;
    }

    private void RandomizeAttribute(Geometry source, string name, GeometryAttribute<Vector3> elementOffsets)
    {
        var existing = FindAttribute(source, name, elementOffsets.Domain);
        var storedDomain = existing?.Domain ?? elementOffsets.Domain;
        var count = GeometryElements.GetCount(source, storedDomain);
        var offsets = Convert(source, elementOffsets, storedDomain);
        switch (existing)
        {
            case GeometryAttribute<int> ints:
                var intValues = GetTarget<int>(ints.Name, storedDomain, count, ints.TypeInfo);
                for (var i = 0; i < count; i++)
                    intValues[i] = ints.Values[i] + (int)MathF.Round(offsets[i].X);

                break;
            case GeometryAttribute<Vector2> vectors2:
                var values2 = GetTarget<Vector2>(vectors2.Name, storedDomain, count, vectors2.TypeInfo);
                for (var i = 0; i < count; i++)
                    values2[i] = vectors2.Values[i] + new Vector2(offsets[i].X, offsets[i].Y);

                break;
            case GeometryAttribute<Vector3> vectors3:
                var values3 = GetTarget<Vector3>(vectors3.Name, storedDomain, count, vectors3.TypeInfo);
                var isNormal = vectors3.TypeInfo == AttributeTypeInfos.Normal;
                for (var i = 0; i < count; i++)
                {
                    var value = vectors3.Values[i] + offsets[i];
                    values3[i] = isNormal && value.LengthSquared() > 1e-12f ? Vector3.Normalize(value) : value;
                }

                break;
            case GeometryAttribute<Vector4> vectors4:
                var values4 = GetTarget<Vector4>(vectors4.Name, storedDomain, count, vectors4.TypeInfo);
                var isQuaternion = vectors4.TypeInfo == AttributeTypeInfos.Quaternion;
                for (var i = 0; i < count; i++)
                {
                    var value = vectors4.Values[i] + new Vector4(offsets[i], 0);
                    values4[i] = isQuaternion && value.LengthSquared() > 1e-12f ? Vector4.Normalize(value) : value;
                }

                break;
            case null when string.Equals(name, GeometryAttributeNames.Color, StringComparison.OrdinalIgnoreCase):
                var colors = GetTarget<Vector4>(GeometryAttributeNames.Color, storedDomain, count, AttributeTypeInfos.Color);
                for (var i = 0; i < count; i++)
                    colors[i] = new Vector4(offsets[i], 1);

                break;
            default:
                var floats = existing as GeometryAttribute<float>;
                var floatValues = GetTarget<float>(floats?.Name ?? name, storedDomain, count, floats?.TypeInfo);
                for (var i = 0; i < count; i++)
                    floatValues[i] = (floats?.Values[i] ?? 0) + offsets[i].X;

                break;
        }

        _output.Attributes.Add(_target!);
    }

    /// <summary>The attribute on the domain itself if there is one, otherwise on any other. Edges have no elements to randomize.</summary>
    private static GeometryAttribute? FindAttribute(Geometry source, string name, AttributeDomain domain)
    {
        GeometryAttribute? found = null;
        for (var index = 0; index < source.Attributes.Count; index++)
        {
            var attribute = source.Attributes[index];
            if (attribute.Domain == AttributeDomain.Edge || !string.Equals(attribute.Name, name, StringComparison.OrdinalIgnoreCase))
                continue;

            if (attribute.Domain == domain)
                return attribute;

            found ??= attribute;
        }

        return found;
    }

    /** This op's own buffer, reused while the attribute stays the same; never the input's. */
    private T[] GetTarget<T>(string name, AttributeDomain domain, int count, AttributeTypeInfos? typeInfo) where T : unmanaged
    {
        if (_target is GeometryAttribute<T> typed && typed.Domain == domain && string.Equals(typed.Name, name, StringComparison.Ordinal)
            && (typeInfo == null || typed.TypeInfo == typeInfo))
        {
            typed.Resize(count);
            return typed.Values;
        }

        var created = new GeometryAttribute<T>(name, domain, count, typeInfo);
        _target = created;
        return created.Values;
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return string.IsNullOrEmpty(_statusMessage) ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;
    }

    public string GetStatusMessage() => _statusMessage;

    #region ICustomDropdownHolder - attribute names of the last input
    string ICustomDropdownHolder.GetValueForInput(Guid inputId)
    {
        return inputId == Selection.Input.InputDefinition.Id
                   ? GeometryAttributeChoices.GetSelectionDisplayValue(Selection.GetCurrentValue(), GetAutoSelectionSource())
                   : Attribute.GetCurrentValue();
    }

    IEnumerable<string> ICustomDropdownHolder.GetOptionsForInput(Guid inputId)
    {
        if (inputId == Selection.Input.InputDefinition.Id)
        {
            foreach (var option in GeometryAttributeChoices.GetSelectionOptions(_lastSource, GetAutoSelectionSource()))
                yield return option;

            yield break;
        }

        yield return PositionName;
        foreach (var name in GeometryAttributeChoices.GetAttributeNames(_lastSource, null, floatsOnly: false))
            yield return name;
    }

    /** Null when an empty Selection input means everything, so the dropdown doesn't promise a selection. */
    private Geometry? GetAutoSelectionSource() => GeometryAttributeChoices.WritesSelection(Attribute.GetCurrentValue()) ? null : _lastSource;

    void ICustomDropdownHolder.HandleResultForInput(Guid inputId, string? selected, bool isAListItem)
    {
        if (selected == null)
            return;

        if (inputId == Selection.Input.InputDefinition.Id)
            Selection.SetTypedInputValue(GeometryAttributeChoices.ToSelectionValue(selected));
        else if (inputId == Attribute.Input.InputDefinition.Id)
            Attribute.SetTypedInputValue(selected);
    }
    #endregion

    private enum Domains
    {
        Points,
        Vertices,
        Primitives,
        Parts,
    }

    private enum OffsetModes
    {
        Add,
        Scatter,
    }

    private enum Spaces
    {
        Object,
        Point,
    }

    private enum Interpolations
    {
        None,
        Linear,
        Smooth,
    }

    private const string PositionName = "Position";
    private const string OffsetsName = "RandomOffset";

    /** Keeps the values of the next step apart from the axes, which use the hashes right after an element's own. */
    private const uint StepHashStride = 7919;

    private Geometry? _lastSource;
    private readonly Geometry _output = new();
    private readonly GeometrySelection _selection = new();
    private readonly GeometryAttributeConverter _converter = new();
    private readonly GeometryPointOrientations _orientations = new();
    private readonly GeometryNormalUpdater _normalUpdater = new();
    private GeometryAttribute? _target;
    private GeometryAttribute<Vector3> _offsets = new(OffsetsName, AttributeDomain.Point, 0);
    private GeometryAttribute? _convertedOffsets;
    private Vector3[] _positions = [];
    private PrimitivePart[] _parts = [];
    private string _statusMessage = string.Empty;

    [Input(Guid = "b7f21c84-0d6e-4a39-95b3-e8c4710fa2d6")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "1e84d6a3-c95b-4270-ae18-6f3b07d2c95e")]
    public readonly InputSlot<string> Attribute = new();

    [Input(Guid = "43c9f0b7-2e6d-48a1-b5f4-9a1d7e83c062", MappedType = typeof(Domains))]
    public readonly InputSlot<int> Domain = new();

    [Input(Guid = "58b3a71e-9f04-4cd2-8a6b-d1e07f4c3925")]
    public readonly InputSlot<float> Strength = new();

    [Input(Guid = "6a90e2d5-37bc-4f18-a3c7-0b8e5d64f197")]
    public readonly InputSlot<Vector3> Range = new();

    [Input(Guid = "81d5c4f6-e02a-4b97-9c3e-74af1b60d8e3")]
    public readonly InputSlot<Vector2> GainAndBias = new();

    [Input(Guid = "92e7b058-6cd3-4a1f-b480-25f9c3ea7d16", MappedType = typeof(OffsetModes))]
    public readonly InputSlot<int> OffsetMode = new();

    [Input(Guid = "a4160fcb-85e9-4d72-9e5b-c83d02b7f64a", MappedType = typeof(Spaces))]
    public readonly InputSlot<int> Space = new();

    [Input(Guid = "cb385e97-1fa4-4063-8d2c-e60b94f7a51d")]
    public readonly InputSlot<float> RandomPhase = new();

    [Input(Guid = "d96f4a02-7b8e-4c35-a1e9-08c5b2d37f6e", MappedType = typeof(Interpolations))]
    public readonly InputSlot<int> Interpolation = new();

    [Input(Guid = "ed02c8b5-54f7-49ae-8b13-7fa6e19d40c3")]
    public readonly InputSlot<string> Selection = new();
}
