#nullable enable
using System.Collections.Generic;
using System.Numerics;
using T3.Core.DataTypes;
using T3.Core.Utils.Splines;

namespace Lib.Utils;

/// <summary>
/// Remembers where the points of flattened curves came from, so ops that rebuild curves as straight outlines (merging,
/// extruding) can carry the source attributes. A sample is a weighted set of source vertices; flattened points lie
/// between two vertices of their segment, placed by chord length, and blends of samples cover points where outlines
/// cross. Reuse one per op.
/// </summary>
internal sealed class GeometryCurveSamples
{
    public int Count => _starts.Count - 1;

    public void Clear()
    {
        _starts.Clear();
        _starts.Add(0);
        _vertices.Clear();
        _weights.Clear();
    }

    /// <summary>
    /// Like <see cref="CurveView.Flatten"/>, and appends the sample of every flattened point to <paramref name="samples"/>.
    /// </summary>
    public void Flatten(CurveView curve, float tolerance, List<Vector3> target, List<int> samples)
    {
        var vertexCount = curve.VertexCount;
        if (vertexCount == 0)
            return;

        var vertexStart = curve.VertexStart;
        target.Add(curve.GetPosition(0));
        samples.Add(Add(vertexStart, vertexStart, 0));
        var segmentCount = curve.SegmentCount;
        for (var segment = 0; segment < segmentCount; segment++)
        {
            var a = segment;
            var b = (segment + 1) % vertexCount;
            var includeEnd = !(segment == segmentCount - 1 && curve.IsClosed);
            var start = curve.GetPosition(a);
            var end = curve.GetPosition(b);
            var first = target.Count;
            BezierFlattening.FlattenSegment(start, curve.GetHandleOutPosition(a), curve.GetHandleInPosition(b), end, tolerance, target, includeEnd);

            var length = 0f;
            var previous = start;
            for (var index = first; index < target.Count; index++)
            {
                length += Vector3.Distance(previous, target[index]);
                previous = target[index];
            }

            if (!includeEnd)
                length += Vector3.Distance(previous, end);

            var walked = 0f;
            previous = start;
            for (var index = first; index < target.Count; index++)
            {
                walked += Vector3.Distance(previous, target[index]);
                previous = target[index];
                samples.Add(Add(vertexStart + a, vertexStart + b, length > 0 ? walked / length : 1));
            }
        }
    }

    /// <summary>Adds a sample at <paramref name="t"/> between two source vertices and returns its index.</summary>
    public int Add(int vertexA, int vertexB, float t)
    {
        var sample = Count;
        if (vertexA == vertexB || t <= 0)
        {
            Push(vertexA, 1);
        }
        else if (t >= 1)
        {
            Push(vertexB, 1);
        }
        else
        {
            Push(vertexA, 1 - t);
            Push(vertexB, t);
        }

        _starts.Add(_vertices.Count);
        return sample;
    }

    /// <summary>Starts a sample that blends others; follow with <see cref="AddToBlend"/> and finish with <see cref="EndBlend"/>.</summary>
    public int BeginBlend() => Count;

    public void AddToBlend(int sample, float weight)
    {
        if (sample < 0 || weight <= 0)
            return;

        // Crossings of crossings keep referring to the same few vertices. Repeating them would multiply the entries with
        // every generation until memory runs out.
        var blendStart = _starts[^1];
        for (var entry = _starts[sample]; entry < _starts[sample + 1]; entry++)
        {
            var existing = blendStart;
            while (existing < _vertices.Count && _vertices[existing] != _vertices[entry])
                existing++;

            if (existing < _vertices.Count)
                _weights[existing] += _weights[entry] * weight;
            else
                Push(_vertices[entry], _weights[entry] * weight);
        }
    }

    public void EndBlend()
    {
        KeepStrongestOfBlend();
        _starts.Add(_vertices.Count);
    }

    /** Drops the smallest contributions of the current blend and hands their weight to the others, so the sum stays the same. */
    private void KeepStrongestOfBlend()
    {
        var start = _starts[^1];
        if (_vertices.Count - start <= MaxVerticesPerBlend)
            return;

        var totalWeight = 0f;
        for (var entry = start; entry < _vertices.Count; entry++)
            totalWeight += _weights[entry];

        var keptWeight = 0f;
        for (var target = start; target < start + MaxVerticesPerBlend; target++)
        {
            var strongest = target;
            for (var entry = target + 1; entry < _vertices.Count; entry++)
            {
                if (_weights[entry] > _weights[strongest])
                    strongest = entry;
            }

            (_vertices[target], _vertices[strongest]) = (_vertices[strongest], _vertices[target]);
            (_weights[target], _weights[strongest]) = (_weights[strongest], _weights[target]);
            keptWeight += _weights[target];
        }

        var end = start + MaxVerticesPerBlend;
        _vertices.RemoveRange(end, _vertices.Count - end);
        _weights.RemoveRange(end, _weights.Count - end);
        for (var entry = start; entry < end; entry++)
            _weights[entry] *= totalWeight / keptWeight;
    }

    /// <summary>
    /// Adds one output element that takes its values from a sample: through the source points (point domain) or the
    /// source vertices (vertex domain). A negative sample adds an element of zeros.
    /// </summary>
    public void AddToStencil(int sample, GeometryAttributeStencil stencil, Geometry source, AttributeDomain domain)
    {
        stencil.Begin();
        if (sample < 0)
            return;

        var vertexPoints = source.VertexPoints;
        for (var entry = _starts[sample]; entry < _starts[sample + 1]; entry++)
            stencil.Push(domain == AttributeDomain.Point ? vertexPoints[_vertices[entry]] : _vertices[entry], _weights[entry]);
    }

    /// <summary>The primitive of the source vertex with the largest weight in a sample, -1 for none.</summary>
    public int GetStrongestPrimitive(int sample, Geometry source)
    {
        if (sample < 0 || _starts[sample] == _starts[sample + 1])
            return -1;

        var strongest = _starts[sample];
        for (var entry = strongest + 1; entry < _starts[sample + 1]; entry++)
        {
            if (_weights[entry] > _weights[strongest])
                strongest = entry;
        }

        return FindPrimitive(source, _vertices[strongest]);
    }

    /** The primitive owning a vertex, by binary search over the vertex offsets. */
    private static int FindPrimitive(Geometry source, int vertex)
    {
        var offsets = source.PrimitiveVertexOffsets;
        int low = 0, high = source.PrimitiveCount - 1;
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (offsets[middle] <= vertex)
                low = middle;
            else
                high = middle - 1;
        }

        return low;
    }

    private void Push(int vertex, float weight)
    {
        _vertices.Add(vertex);
        _weights.Add(weight);
    }

    /** A plain crossing has four; more only appear where crossings are crossed again. */
    private const int MaxVerticesPerBlend = 48;

    /** Per sample plus one: start of its entries in _vertices and _weights. */
    private readonly List<int> _starts = [0];

    private readonly List<int> _vertices = [];
    private readonly List<float> _weights = [];
}
