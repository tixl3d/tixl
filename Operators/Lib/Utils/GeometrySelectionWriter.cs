#nullable enable
using System;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// The part that all ops creating a selection have in common: combines new weights with an existing selection and
/// writes them as a float attribute. Topology, positions and other attributes are shared with the source. Fill
/// <see cref="Weights"/> between <see cref="Begin"/> and <see cref="Finish"/>. Reuse one per op.
/// </summary>
internal sealed class GeometrySelectionWriter
{
    public enum Domains
    {
        Points,
        Vertices,
        Primitives,
        Parts,
        Edges,
    }

    public enum Combinations
    {
        Replace,
        Add,
        Remove,
        Intersect,
    }

    /// <summary>One weight per element. May be longer than the element count that <see cref="Begin"/> returns.</summary>
    public float[] Weights { get; private set; } = [];

    /// <returns>The number of elements to fill.</returns>
    public int Begin(Geometry source, Domains domain)
    {
        _source = source;
        _domain = ToAttributeDomain(domain);
        var count = GeometryElements.GetCount(source, _domain);
        if (Weights.Length < count)
            Weights = new float[count];

        return count;
    }

    public static AttributeDomain ToAttributeDomain(Domains domain)
    {
        return domain switch
                   {
                       Domains.Points     => AttributeDomain.Point,
                       Domains.Vertices   => AttributeDomain.Vertex,
                       Domains.Primitives => AttributeDomain.Primitive,
                       Domains.Parts      => AttributeDomain.Part,
                       _                  => AttributeDomain.Edge,
                   };
    }

    public static Domains ToDomain(AttributeDomain domain)
    {
        return domain switch
                   {
                       AttributeDomain.Point     => Domains.Points,
                       AttributeDomain.Vertex    => Domains.Vertices,
                       AttributeDomain.Primitive => Domains.Primitives,
                       AttributeDomain.Part      => Domains.Parts,
                       _                         => Domains.Edges,
                   };
    }

    public Vector3 GetPosition(int element) => GeometryElements.GetPosition(_source!, _domain, element);

    /// <param name="name">Name of the attribute. Empty writes the default Selection.</param>
    public Geometry Finish(string? name, Combinations combine, bool invert)
    {
        var source = _source!;
        name = GetName(name);
        var count = GeometryElements.GetCount(source, _domain);
        if (_selection == null || _selection.Domain != _domain || !string.Equals(_selection.Name, name, StringComparison.Ordinal))
            _selection = new GeometryAttribute<float>(name, _domain, count);

        _selection.Resize(count);
        if (combine != Combinations.Replace)
            TryCollectPreviousWeights(source, name, count);

        var values = _selection.Values;
        for (var i = 0; i < count; i++)
        {
            var weight = invert ? 1 - Weights[i] : Weights[i];
            values[i] = combine switch
                            {
                                Combinations.Add       => MathF.Max(_previous[i], weight),
                                Combinations.Remove    => _previous[i] * (1 - weight),
                                Combinations.Intersect => MathF.Min(_previous[i], weight),
                                _                      => weight,
                            };
        }

        _output.Positions = source.Positions;
        _output.PrimitiveVertexOffsets = source.PrimitiveVertexOffsets;
        _output.VertexPoints = source.VertexPoints;
        _output.PrimitiveKind = source.PrimitiveKind;
        _output.PrimitiveClosed = source.PrimitiveClosed;
        _output.Parts = source.Parts;
        _output.Attributes.Clear();
        for (var index = 0; index < source.Attributes.Count; index++)
        {
            // An old selection on another domain would win over the new one in ops that look there first
            var attribute = source.Attributes[index];
            var isReplaced = string.Equals(attribute.Name, name, StringComparison.OrdinalIgnoreCase)
                             && (attribute.Domain == _domain || attribute is GeometryAttribute<float>);
            if (!isReplaced)
                _output.Attributes.Add(attribute);
        }

        _output.Attributes.Add(_selection);
        _output.InvalidateTopologyCaches();
        return _output;
    }

    /// <summary>The existing selection that <see cref="Finish"/> combines with, converted if it is on another domain.</summary>
    /// <returns>False without one.</returns>
    public bool TryGetPreviousWeights(string? name, out ReadOnlySpan<float> weights)
    {
        var count = GeometryElements.GetCount(_source!, _domain);
        var isFound = TryCollectPreviousWeights(_source!, GetName(name), count);
        weights = _previous.AsSpan(0, count);
        return isFound;
    }

    private static string GetName(string? name) => string.IsNullOrWhiteSpace(name) ? GeometryAttributeNames.Selection : name;

    /** Collects zeros without an existing selection. */
    private bool TryCollectPreviousWeights(Geometry source, string name, int count)
    {
        if (_previous.Length < count)
            _previous = new float[count];

        if (_pointWeights.Length < source.PointCount)
            _pointWeights = new float[source.PointCount];

        return GeometryElements.TryGetWeights(source, _domain, name, _previous, _pointWeights);
    }

    private Geometry? _source;
    private AttributeDomain _domain;
    private readonly Geometry _output = new();
    private GeometryAttribute<float>? _selection;
    private float[] _previous = [];
    private float[] _pointWeights = [];
}
