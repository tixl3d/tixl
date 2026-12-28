#nullable enable
using System;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Shares everything with a source geometry but has a single MaterialIndex attribute: an int per primitive that starts
/// with the old values of whatever domain and type they had. Reuse one per op.
/// </summary>
internal sealed class GeometryMaterialWriter
{
    public Geometry Output { get; } = new();

    /// <summary>The MaterialIndex of the source on any domain, or null.</summary>
    public static GeometryAttribute? Find(Geometry source)
    {
        return GeometryAttributeConverter.Find(source.Attributes, GeometryAttributeNames.MaterialIndex, AttributeDomain.Primitive);
    }

    /// <returns>The indices of the output, one per primitive; <see cref="GeometryAttributeNames.NoMaterial"/> without an old value.</returns>
    public int[] Begin(Geometry source)
    {
        Output.Positions = source.Positions;
        Output.PrimitiveVertexOffsets = source.PrimitiveVertexOffsets;
        Output.VertexPoints = source.VertexPoints;
        Output.PrimitiveKind = source.PrimitiveKind;
        Output.PrimitiveClosed = source.PrimitiveClosed;
        Output.Parts = source.Parts;
        Output.Attributes.Clear();
        for (var index = 0; index < source.Attributes.Count; index++)
        {
            var attribute = source.Attributes[index];
            if (!string.Equals(attribute.Name, GeometryAttributeNames.MaterialIndex, StringComparison.OrdinalIgnoreCase))
                Output.Attributes.Add(attribute);
        }

        _indices.Resize(source.PrimitiveCount);
        ReadIndices(source, _indices.Values);
        Output.Attributes.Add(_indices);
        Output.InvalidateTopologyCaches();
        return _indices.Values;
    }

    private void ReadIndices(Geometry source, int[] indices)
    {
        Array.Fill(indices, GeometryAttributeNames.NoMaterial);
        var old = Find(source);
        if (old == null)
            return;

        // Indices can't be averaged, so a face takes one of its points
        var reduction = old is GeometryAttribute<int> ? GeometryAttributeConverter.Reductions.Average : GeometryAttributeConverter.Reductions.Largest;
        switch (_converter.Convert(source, old, AttributeDomain.Primitive, ref _converted, reduction))
        {
            case GeometryAttribute<int> ints:
                Array.Copy(ints.Values, indices, Math.Min(indices.Length, ints.Values.Length));
                break;
            case GeometryAttribute<float> floats:
                for (var primitive = 0; primitive < Math.Min(indices.Length, floats.Values.Length); primitive++)
                    indices[primitive] = (int)MathF.Round(floats.Values[primitive]);

                break;
        }
    }

    private readonly GeometryAttributeConverter _converter = new();
    private GeometryAttribute? _converted;
    private readonly GeometryAttribute<int> _indices = new(GeometryAttributeNames.MaterialIndex, AttributeDomain.Primitive, 0);
}
