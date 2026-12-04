using Lib.Utils;
using System.Collections.Generic;

namespace Lib.geometry.modify;

/// <summary>
/// Converts all N-gon faces into triangles, remapping corner attributes and part face-ranges. By default each face
/// gets a constrained Delaunay triangulation, so concave faces keep their shape; fan mode is cheaper but folds over
/// concave faces. Rendering does this implicitly in [GeometryToMesh]; use this op when downstream geometry ops need
/// triangles.
/// </summary>
[Guid("593590aa-b2c6-42d7-b9c5-ce205ee4266d")]
[ExportDependencies("CDT.Core.dll")]
internal sealed class TriangulateGeometry : Instance<TriangulateGeometry>
{
    [Output(Guid = "1a99482e-f4c2-4420-a3f5-393d398cc7bd")]
    public readonly Slot<Geometry> Result = new();

    public TriangulateGeometry()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var original = Geometry.GetValue(context);
        var source = original != null ? _polygons.GetPolygons(original) : null;
        if (source == null || source.PrimitiveCount == 0)
        {
            Result.Value = original;
            return;
        }

        var mode = (Modes)System.Math.Clamp(Mode.GetValue(context), 0, 1);
        var positions = source.Positions;
        var cornerPoints = source.VertexPoints;
        var offsets = source.PrimitiveVertexOffsets;
        var faceTriangleStarts = _faceTriangleStarts;
        if (faceTriangleStarts.Length != source.PrimitiveCount)
            faceTriangleStarts = _faceTriangleStarts = new int[source.PrimitiveCount];

        // Triangulate before sizing the output: Delaunay faces can produce a different triangle count than the fan
        _cornerRemap.Clear();
        _triangleFaces.Clear();
        for (var faceIndex = 0; faceIndex < source.PrimitiveCount; faceIndex++)
        {
            faceTriangleStarts[faceIndex] = _triangleFaces.Count;
            var start = offsets[faceIndex];
            var cornerCount = offsets[faceIndex + 1] - start;
            if (cornerCount < 3)
                continue;

            // A triangle has only one triangulation, so it skips CDT and its allocation
            if (mode == Modes.Delaunay && cornerCount > 3
                                       && _triangulator.TryDelaunay(positions, cornerPoints, start, start + cornerCount))
            {
                AppendTriangles(faceIndex, start);
                continue;
            }

            _triangulator.Fan(cornerCount);
            AppendTriangles(faceIndex, start);
        }

        var triangleCount = _triangleFaces.Count;
        var outputCornerCount = _cornerRemap.Count;

        if (_output.PrimitiveVertexOffsets.Length != triangleCount + 1)
            _output.PrimitiveVertexOffsets = new int[triangleCount + 1];
        _output.SetAllPrimitiveKinds(PrimitiveKinds.Polygon);
        if (_output.VertexPoints.Length != outputCornerCount)
            _output.VertexPoints = new int[outputCornerCount];

        _output.Positions = positions; // shared - points are unchanged
        for (var triangle = 0; triangle < triangleCount; triangle++)
        {
            _output.PrimitiveVertexOffsets[triangle] = triangle * 3;
        }

        _output.PrimitiveVertexOffsets[triangleCount] = outputCornerCount;
        for (var corner = 0; corner < outputCornerCount; corner++)
        {
            _output.VertexPoints[corner] = cornerPoints[_cornerRemap[corner]];
        }

        // Corner attributes remap through the triangles, primitive attributes copy to each triangle of their face; other domains share buffers
        _output.Attributes.Clear();
        foreach (var attribute in source.Attributes)
        {
            if (attribute.Domain == AttributeDomain.Primitive)
            {
                RemapPrimitives(attribute, triangleCount);
                continue;
            }

            if (attribute.Domain != AttributeDomain.Vertex)
            {
                _sharedAttributes.Add(attribute);
                continue;
            }

            switch (attribute)
            {
                case GeometryAttribute<Vector2> v2:
                    Remap(v2.Values, _output.Attributes.GetOrCreate<Vector2>(attribute.Name, attribute.Domain, outputCornerCount).Values);
                    break;
                case GeometryAttribute<Vector3> v3:
                    Remap(v3.Values, _output.Attributes.GetOrCreate<Vector3>(attribute.Name, attribute.Domain, outputCornerCount).Values);
                    break;
                case GeometryAttribute<Vector4> v4:
                    Remap(v4.Values, _output.Attributes.GetOrCreate<Vector4>(attribute.Name, attribute.Domain, outputCornerCount).Values);
                    break;
                case GeometryAttribute<float> f1:
                    Remap(f1.Values, _output.Attributes.GetOrCreate<float>(attribute.Name, attribute.Domain, outputCornerCount).Values);
                    break;
                case GeometryAttribute<int> i1:
                    Remap(i1.Values, _output.Attributes.GetOrCreate<int>(attribute.Name, attribute.Domain, outputCornerCount).Values);
                    break;
            }
        }

        foreach (var shared in _sharedAttributes)
        {
            _output.Attributes.Add(shared);
        }

        _sharedAttributes.Clear();

        // Parts: face ranges become triangle ranges
        if (source.Parts.Length > 0)
        {
            if (_outputParts.Length != source.Parts.Length)
                _outputParts = new PrimitivePart[source.Parts.Length];

            for (var i = 0; i < source.Parts.Length; i++)
            {
                var part = source.Parts[i];
                // A trailing part without polygons (e.g. curves from [CombineGeometry]) starts at PrimitiveCount
                var firstTriangle = part.PrimitiveStart < source.PrimitiveCount ? faceTriangleStarts[part.PrimitiveStart] : triangleCount;
                var endFace = part.PrimitiveStart + part.PrimitiveCount;
                var endTriangle = endFace < source.PrimitiveCount ? faceTriangleStarts[endFace] : triangleCount;
                _outputParts[i] = part with { PrimitiveStart = firstTriangle, PrimitiveCount = endTriangle - firstTriangle };
            }

            _output.Parts = _outputParts;
        }
        else
        {
            _output.Parts = [];
        }

        _output.InvalidateTopologyCaches();
        Result.Value = _curves.Combine(_output, original);
    }

    private void AppendTriangles(int faceIndex, int sourceStart)
    {
        foreach (var triangle in _triangulator.Triangles)
        {
            _cornerRemap.Add(sourceStart + triangle.X);
            _cornerRemap.Add(sourceStart + triangle.Y);
            _cornerRemap.Add(sourceStart + triangle.Z);
            _triangleFaces.Add(faceIndex);
        }
    }

    private void RemapPrimitives(GeometryAttribute attribute, int triangleCount)
    {
        switch (attribute)
        {
            case GeometryAttribute<float> values:
                RemapFaces(values.Values, _output.Attributes.GetOrCreate<float>(attribute.Name, attribute.Domain, triangleCount, attribute.TypeInfo).Values);
                break;
            case GeometryAttribute<int> values:
                RemapFaces(values.Values, _output.Attributes.GetOrCreate<int>(attribute.Name, attribute.Domain, triangleCount, attribute.TypeInfo).Values);
                break;
            case GeometryAttribute<Vector2> values:
                RemapFaces(values.Values, _output.Attributes.GetOrCreate<Vector2>(attribute.Name, attribute.Domain, triangleCount, attribute.TypeInfo).Values);
                break;
            case GeometryAttribute<Vector3> values:
                RemapFaces(values.Values, _output.Attributes.GetOrCreate<Vector3>(attribute.Name, attribute.Domain, triangleCount, attribute.TypeInfo).Values);
                break;
            case GeometryAttribute<Vector4> values:
                RemapFaces(values.Values, _output.Attributes.GetOrCreate<Vector4>(attribute.Name, attribute.Domain, triangleCount, attribute.TypeInfo).Values);
                break;
        }
    }

    private void RemapFaces<T>(T[] source, T[] target) where T : unmanaged
    {
        for (var i = 0; i < target.Length; i++)
        {
            target[i] = source[_triangleFaces[i]];
        }
    }

    private void Remap<T>(T[] source, T[] target) where T : unmanaged
    {
        for (var i = 0; i < _cornerRemap.Count; i++)
        {
            target[i] = source[_cornerRemap[i]];
        }
    }

    private readonly Geometry _output = new();
    private readonly List<GeometryAttribute> _sharedAttributes = [];
    private readonly List<int> _cornerRemap = [];
    private readonly List<int> _triangleFaces = [];
    private readonly PolygonTriangulator _triangulator = new();
    private int[] _faceTriangleStarts = [];
    private PrimitivePart[] _outputParts = [];

    [Input(Guid = "424f42c4-18f0-412a-a725-230700d5f1a6")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "aaa472be-a2a9-4694-a0f2-fc7d33501205", MappedType = typeof(Modes))]
    public readonly InputSlot<int> Mode = new((int)Modes.Delaunay);

    /** The op works on the polygons; the curves are appended to its result unchanged. */
    private readonly GeometryPolygonFilter _polygons = new();
    private readonly GeometryCurvePassThrough _curves = new();

    private enum Modes
    {
        Delaunay,
        Fan,
    }
}
