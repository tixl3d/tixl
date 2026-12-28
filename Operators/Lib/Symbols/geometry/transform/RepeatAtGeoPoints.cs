#nullable enable
using Lib.Utils;

namespace Lib.geometry.transform;

/// <summary>
/// Copies a prototype geometry to every point of another geometry, one part per point. The Orientation and Scale point
/// attributes place the copy, and the Scale input resizes all of them; without an Orientation it follows the curve or polygon the point belongs to. The other
/// point attributes become part attributes of the copies, and the point's index is kept as the SourcePoint part
/// attribute. Prototype parts are flattened into the copy.
/// </summary>
[Guid("8d5f3a27-b9c4-4e61-a0d2-6f7e1c8b3a95")]
internal sealed class RepeatAtGeoPoints : Instance<RepeatAtGeoPoints>, IStatusProvider
{
    [Output(Guid = "4b7e2d90-6c1a-4f58-9e3b-d2a8f5c7e014")]
    public readonly Slot<Geometry?> Result = new();

    [Output(Guid = "a9c1e5f3-2d84-4b06-8f7a-1e6d3c9b5a28")]
    public readonly Slot<int> InstanceCount = new();

    public RepeatAtGeoPoints()
    {
        Result.UpdateAction = Update;
        InstanceCount.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var prototype = Geometry.GetValue(context);
        var points = Points.GetValue(context);
        var scale = Scale.GetValue(context);
        var useOrientation = UseOrientation.GetValue(context);
        var useScale = UseScale.GetValue(context);
        var useColor = UseColor.GetValue(context);
        _statusMessage = string.Empty;
        Result.Value = null;
        InstanceCount.Value = 0;

        if (prototype == null || points == null || points.PointCount == 0)
            return;

        if (prototype.PrimitiveCount == 0)
        {
            _statusMessage = "The geometry to repeat has no polygons or curves.";
            return;
        }

        // The products overflow int or ask for gigabytes long before the copies are useful
        var count = points.PointCount;
        var largestTotal = Math.Max((long)Math.Max(prototype.PointCount, prototype.VertexCount), prototype.PrimitiveCount + 1L) * count;
        if (largestTotal > MaxElementCount)
        {
            _statusMessage = $"{count:N0} copies of this geometry would exceed {MaxElementCount / 1000000}M elements.";
            return;
        }

        CollectPlacements(points, scale, useOrientation, useScale);
        RepeatTopology(prototype, points, count);

        _output.Attributes.Clear();
        for (var index = 0; index < prototype.Attributes.Count; index++)
            RepeatAttribute(prototype, prototype.Attributes[index], count);

        for (var index = 0; index < points.Attributes.Count; index++)
            AddPartAttribute(points.Attributes[index], useColor, count);

        // Color ops write vertices; each copy takes the average around its point
        if (useColor && GeometryAttributeConverter.Find(points.Attributes, GeometryAttributeNames.Color, AttributeDomain.Point) is { } colors
                     && colors.Domain == AttributeDomain.Vertex)
            AddPartAttribute(_converter.Convert(points, colors, AttributeDomain.Point, ref _convertedColors), useColor, count);

        var sourceIndices = _output.Attributes.GetOrCreate<int>(GeometryAttributeNames.SourcePoint, AttributeDomain.Part, count).Values;
        for (var copy = 0; copy < count; copy++)
            sourceIndices[copy] = copy;

        _output.InvalidateTopologyCaches();
        Result.Value = _output;
        InstanceCount.Value = count;
    }

    private void CollectPlacements(Geometry points, float scale, bool useOrientation, bool useScale)
    {
        var count = points.PointCount;
        if (_rotations.Length < count)
        {
            _rotations = new Quaternion[count];
            _scales = new Vector3[count];
        }

        if (useOrientation)
        {
            _orientations.Compute(points);
            Array.Copy(_orientations.Rotations, _rotations, count);
        }
        else
        {
            Array.Fill(_rotations, Quaternion.Identity, 0, count);
        }

        Array.Fill(_scales, new Vector3(scale), 0, count);
        if (!useScale)
            return;

        if (points.Attributes.TryGet<Vector3>(GeometryAttributeNames.Scale, AttributeDomain.Point, out var scales))
        {
            for (var copy = 0; copy < count; copy++)
                _scales[copy] = scales.Values[copy] * scale;
        }
        else if (points.Attributes.TryGet<float>(GeometryAttributeNames.Scale, AttributeDomain.Point, out var uniformScales))
        {
            for (var copy = 0; copy < count; copy++)
                _scales[copy] = new Vector3(uniformScales.Values[copy] * scale);
        }
    }

    private void RepeatTopology(Geometry prototype, Geometry points, int count)
    {
        var pointCount = prototype.PointCount;
        var primitiveCount = prototype.PrimitiveCount;
        var vertexCount = prototype.VertexCount;
        _output.Resize(pointCount * count, primitiveCount * count, vertexCount * count);

        // Not reused: downstream ops may hold on to the part table
        var parts = new PrimitivePart[count];
        for (var copy = 0; copy < count; copy++)
        {
            var position = points.Positions[copy];
            var pointStart = copy * pointCount;
            var primitiveStart = copy * primitiveCount;
            var vertexStart = copy * vertexCount;

            for (var point = 0; point < pointCount; point++)
                _output.Positions[pointStart + point] = Vector3.Transform(prototype.Positions[point] * _scales[copy], _rotations[copy]) + position;

            for (var primitive = 0; primitive < primitiveCount; primitive++)
                _output.PrimitiveVertexOffsets[primitiveStart + primitive] = vertexStart + prototype.PrimitiveVertexOffsets[primitive];

            for (var vertex = 0; vertex < vertexCount; vertex++)
                _output.VertexPoints[vertexStart + vertex] = pointStart + prototype.VertexPoints[vertex];

            Array.Copy(prototype.PrimitiveKind, 0, _output.PrimitiveKind, primitiveStart, primitiveCount);
            Array.Copy(prototype.PrimitiveClosed, 0, _output.PrimitiveClosed, primitiveStart, primitiveCount);
            parts[copy] = new PrimitivePart(primitiveStart, primitiveCount, position, copy, copy);
        }

        _output.PrimitiveVertexOffsets[primitiveCount * count] = vertexCount * count;
        _output.Parts = parts;
    }

    private void RepeatAttribute(Geometry prototype, GeometryAttribute attribute, int count)
    {
        // The copies replace the prototype's parts
        if (attribute.Domain == AttributeDomain.Part)
            return;

        switch (attribute)
        {
            case GeometryAttribute<float> floats:
                Repeat(floats, count);
                break;
            case GeometryAttribute<int> ints:
                Repeat(ints, count);
                break;
            case GeometryAttribute<Vector2> vectors2:
                Repeat(vectors2, count);
                break;
            case GeometryAttribute<Vector3> vectors3:
                RotateAndScale(Repeat(vectors3, count), attribute.Count, attribute.TypeInfo, count);
                break;
            case GeometryAttribute<Vector4> vectors4:
                var repeated = Repeat(vectors4, count);
                if (attribute.TypeInfo == AttributeTypeInfos.Quaternion)
                    Rotate(repeated, attribute.Count, count);

                break;
        }
    }

    private T[] Repeat<T>(GeometryAttribute<T> source, int count) where T : unmanaged
    {
        var target = _output.Attributes.GetOrCreate<T>(source.Name, source.Domain, source.Count * count, source.TypeInfo).Values;
        for (var copy = 0; copy < count; copy++)
            Array.Copy(source.Values, 0, target, copy * source.Count, source.Count);

        return target;
    }

    private void RotateAndScale(Vector3[] values, int valuesPerCopy, AttributeTypeInfos typeInfo, int count)
    {
        if (typeInfo is not (AttributeTypeInfos.Position or AttributeTypeInfos.Vector or AttributeTypeInfos.Normal))
            return;

        for (var copy = 0; copy < count; copy++)
        {
            var rotation = _rotations[copy];
            var scale = _scales[copy];
            var offset = typeInfo == AttributeTypeInfos.Position ? _output.Parts[copy].Pivot : Vector3.Zero;
            var isNormal = typeInfo == AttributeTypeInfos.Normal;
            if (isNormal)
            {
                // Non-uniform scale bends normals by the inverse scale before rotating
                scale = new Vector3(InvertScale(scale.X), InvertScale(scale.Y), InvertScale(scale.Z));
            }

            for (var index = copy * valuesPerCopy; index < (copy + 1) * valuesPerCopy; index++)
            {
                var transformed = Vector3.Transform(values[index] * scale, rotation) + offset;
                var length = isNormal ? transformed.Length() : 1;
                values[index] = length > 1e-8f ? transformed / length : transformed;
            }
        }
    }

    private static float InvertScale(float scale) => MathF.CopySign(1f / MathF.Max(MathF.Abs(scale), 1e-6f), scale);

    private void Rotate(Vector4[] orientations, int valuesPerCopy, int count)
    {
        for (var copy = 0; copy < count; copy++)
        {
            for (var index = copy * valuesPerCopy; index < (copy + 1) * valuesPerCopy; index++)
            {
                var value = orientations[index];
                var rotated = Quaternion.Concatenate(new Quaternion(value.X, value.Y, value.Z, value.W), _rotations[copy]);
                orientations[index] = new Vector4(rotated.X, rotated.Y, rotated.Z, rotated.W);
            }
        }
    }

    /// <summary>Each point becomes a part, so its attributes carry over 1:1, except the ones that were used to place the copy.</summary>
    private void AddPartAttribute(GeometryAttribute attribute, bool useColor, int count)
    {
        if (attribute.Domain != AttributeDomain.Point || IsPlacementAttribute(attribute.Name)
                                                      || (!useColor && Matches(attribute.Name, GeometryAttributeNames.Color)))
            return;

        switch (attribute)
        {
            case GeometryAttribute<float> floats:
                AddPartAttribute(floats, count);
                break;
            case GeometryAttribute<int> ints:
                AddPartAttribute(ints, count);
                break;
            case GeometryAttribute<Vector2> vectors2:
                AddPartAttribute(vectors2, count);
                break;
            case GeometryAttribute<Vector3> vectors3:
                AddPartAttribute(vectors3, count);
                break;
            case GeometryAttribute<Vector4> vectors4:
                AddPartAttribute(vectors4, count);
                break;
        }
    }

    private void AddPartAttribute<T>(GeometryAttribute<T> source, int count) where T : unmanaged
    {
        var target = _output.Attributes.GetOrCreate<T>(source.Name, AttributeDomain.Part, count, source.TypeInfo);
        Array.Copy(source.Values, target.Values, count);
    }

    private static bool IsPlacementAttribute(string name)
    {
        return Matches(name, GeometryAttributeNames.Orientation)
               || Matches(name, GeometryAttributeNames.Scale)
               || Matches(name, GeometryAttributeNames.Normal)
               || Matches(name, GeometryAttributeNames.HandleIn)
               || Matches(name, GeometryAttributeNames.HandleOut)
               || Matches(name, GeometryAttributeNames.SourcePoint);
    }

    private static bool Matches(string name, string wellKnownName) => string.Equals(name, wellKnownName, StringComparison.OrdinalIgnoreCase);

    public IStatusProvider.StatusLevel GetStatusLevel()
        => string.IsNullOrEmpty(_statusMessage) ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;

    public string GetStatusMessage() => _statusMessage;

    /** Same budget as [SubdivideGeometry]. */
    private const long MaxElementCount = 4000000;

    private readonly Geometry _output = new();
    private readonly GeometryPointOrientations _orientations = new();
    private readonly GeometryAttributeConverter _converter = new();
    private GeometryAttribute? _convertedColors;
    private Quaternion[] _rotations = [];
    private Vector3[] _scales = [];
    private string _statusMessage = string.Empty;

    [Input(Guid = "0f6b2c8e-71d4-4a39-95e7-b3d8f1a06c52")]
    public readonly InputSlot<Geometry> Points = new();

    [Input(Guid = "2c9e7b41-d5a3-4f80-b6e1-8a0f3d7c2e59")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "e6d20b7a-4c93-4f15-8b7e-35a1c9f0d264")]
    public readonly InputSlot<float> Scale = new();

    [Input(Guid = "7e3b9f52-a8c1-4d06-9b4e-d6f2a1c7e380")]
    public readonly InputSlot<bool> UseOrientation = new();

    [Input(Guid = "b4d8e2a7-3f19-4c65-8e0a-1c7f5b9d3a46")]
    public readonly InputSlot<bool> UseScale = new();

    [Input(Guid = "5a1f7c3e-9d62-4b08-a3e5-f0b8d4c6e271")]
    public readonly InputSlot<bool> UseColor = new();
}
