#nullable enable
using Lib.Utils;

namespace Lib.geometry.generate;

/// <summary>
/// Extrudes the closed curves of a Geometry straight along a direction into a solid: front and back caps stay N-gons
/// and the walls stay quads. In contrast to [ExtrudeCurves] it does not fill, resolve overlaps, bevel or triangulate,
/// so the outline of a cap remains a single polygon and the walls remain quads for further modelling. Nested contours
/// become holes by splicing each one into its parent at the closest pair of points, like a keyhole: the cap is one
/// N-gon with a zero-width slit, and the two bridge edges carry the IsBridge attribute and get no wall. Contours are
/// oriented by nesting (outlines counter-clockwise, holes clockwise); overlapping contours are not resolved. Only
/// closed curves form the outline; open curves and polygons are ignored. See [ExtrudeFaces] for extruding polygons.
///
/// MappingCurve scales each contour along the extrusion; a curve from 1 to 0 tapers it to a point. Point and vertex
/// attributes of the curves are interpolated onto the cap and wall points, each face takes the primitive attributes
/// of the curve its first corner comes from, and part attributes follow the parts.
/// </summary>
[Guid("29b77355-3eb3-4d56-a75d-6d129c2e684e")]
internal sealed class Extrude : Instance<Extrude>, IStatusProvider
{
    [Output(Guid = "2cadce4a-3e9d-4764-9d12-f078fe8f46d1")]
    public readonly Slot<Geometry?> Result = new();

    public Extrude()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Curves.GetValue(context);
        var depth = MathF.Max(Depth.GetValue(context), 0);
        var tolerance = MathF.Max(Tolerance.GetValue(context), 1e-5f);
        var segments = Math.Clamp(Segments.GetValue(context), 1, 64);
        var gainAndBias = GainAndBias.GetValue(context);
        var front = Front.GetValue(context);
        var back = Back.GetValue(context);
        var sides = Sides.GetValue(context);
        var direction = Direction.GetValue(context);
        var mappingCurve = MappingCurve.GetValue(context);
        _statusMessage = string.Empty;

        if (source == null || source.PrimitiveCount == 0)
        {
            Result.Value = null;
            return;
        }

        if (direction.LengthSquared() < 1e-12f)
        {
            if (depth > 0)
                _statusMessage = "Direction is zero; only the flat caps are generated.";

            depth = 0;
            direction = Vector3.UnitZ;
        }
        else
        {
            direction = Vector3.Normalize(direction);
        }

        Build(source, direction, depth, tolerance, front, back, sides, segments, gainAndBias, mappingCurve);
        if (_builder.PrimitiveCount == 0)
        {
            if (_statusMessage.Length == 0)
                _statusMessage = "No closed curves to extrude.";

            Result.Value = null;
            return;
        }

        Result.Value = _builder.Output;
    }

    private void Build(Geometry source, Vector3 direction, float depth, float tolerance, bool front, bool back, bool sides,
                       int segments, Vector2 gainAndBias, Curve? mappingCurve)
    {
        _builder.Begin();
        GeometryExtrusionBuilder.GetPlaneBasis(direction, out _planeU, out _planeV);

        var curveViews = source.Curves;
        var hasParts = source.Parts.Length > 0;
        var partCount = hasParts ? source.Parts.Length : 1;
        for (var partIndex = 0; partIndex < partCount; partIndex++)
        {
            var primitiveStart = hasParts ? source.Parts[partIndex].PrimitiveStart : 0;
            var primitiveEnd = hasParts ? primitiveStart + source.Parts[partIndex].PrimitiveCount : source.PrimitiveCount;
            if (!CollectLoops(source, curveViews, primitiveStart, primitiveEnd, tolerance))
                continue;

            OrientLoops();
            FindParents();
            var partStart = _builder.PrimitiveCount;
            for (var loopIndex = 0; loopIndex < _loops.Count; loopIndex++)
            {
                if (_parents[loopIndex] >= 0)
                    continue;

                var contour = BuildContour(loopIndex);
                _builder.AddContour(contour, direction, depth, front, back, sides, segments, gainAndBias, scaleCurve: mappingCurve);
                _builder.ReturnContour(contour);
            }

            if (_builder.PrimitiveCount == partStart)
                continue;

            var pivot = hasParts ? source.Parts[partIndex].Pivot : Vector3.Zero;
            var id = hasParts ? source.Parts[partIndex].Id : 0;
            var seed = hasParts ? source.Parts[partIndex].SeedIndex : 0;
            _builder.AddPart(partStart, _builder.PrimitiveCount - partStart, pivot, id, seed, partIndex);
        }

        _builder.Finish(source);
    }

    /// <summary>Flattens the part's closed curves into loops, dropping duplicate and closing points.</summary>
    /// <returns>False without a usable contour.</returns>
    private bool CollectLoops(Geometry source, Geometry.CurveEnumerable curveViews, int primitiveStart, int primitiveEnd,
                              float tolerance)
    {
        _loops.Clear();
        _loopSamples.Clear();
        for (var primitive = primitiveStart; primitive < primitiveEnd; primitive++)
        {
            if (source.PrimitiveKind[primitive] != PrimitiveKinds.Curve || !source.PrimitiveClosed[primitive])
                continue;

            _scratch.Clear();
            _scratchSamples.Clear();
            _builder.FlattenCurve(curveViews[primitive], tolerance, _scratch, _scratchSamples);
            if (_scratch.Count < 3)
                continue;

            while (_loopPool.Count <= _loops.Count)
            {
                _loopPool.Add([]);
                _loopSamplePool.Add([]);
            }

            var loop = _loopPool[_loops.Count];
            var samples = _loopSamplePool[_loops.Count];
            loop.Clear();
            samples.Clear();
            for (var index = 0; index < _scratch.Count; index++)
            {
                var point = _scratch[index];
                if (loop.Count == 0 || Vector2.DistanceSquared(To2D(loop[^1]), To2D(point)) > DedupeDistanceSquared)
                {
                    loop.Add(point);
                    samples.Add(_scratchSamples[index]);
                }
            }

            if (loop.Count > 2 && Vector2.DistanceSquared(To2D(loop[0]), To2D(loop[^1])) < DedupeDistanceSquared)
            {
                loop.RemoveAt(loop.Count - 1);
                samples.RemoveAt(samples.Count - 1);
            }

            if (loop.Count >= 3)
            {
                _loops.Add(loop);
                _loopSamples.Add(samples);
            }
        }

        return _loops.Count > 0;
    }

    /// <summary>
    /// Makes outlines counter-clockwise and holes clockwise from the nesting depth, so caps and walls face outwards
    /// whatever winding the input uses. Contours that merely overlap stay as they come.
    /// </summary>
    private void OrientLoops()
    {
        for (var index = 0; index < _loops.Count; index++)
        {
            var probe = To2D(_loops[index][0]);
            var depth = 0;
            for (var other = 0; other < _loops.Count; other++)
            {
                if (other != index && Contains(_loops[other], probe))
                    depth++;
            }

            var isCounterClockwise = SignedArea(_loops[index]) > 0;
            if (isCounterClockwise != (depth % 2 == 0))
            {
                _loops[index].Reverse();
                _loopSamples[index].Reverse();
            }
        }
    }

    /// <summary>Immediate containing contour per loop; -1 for the outermost ones.</summary>
    private void FindParents()
    {
        if (_parents.Length < _loops.Count)
            _parents = new int[_loops.Count];

        for (var loopIndex = 0; loopIndex < _loops.Count; loopIndex++)
        {
            var probe = To2D(_loops[loopIndex][0]);
            var parent = -1;
            var smallestArea = float.MaxValue;
            for (var candidate = 0; candidate < _loops.Count; candidate++)
            {
                if (candidate == loopIndex || !Contains(_loops[candidate], probe))
                    continue;

                var area = MathF.Abs(SignedArea(_loops[candidate]));
                if (area >= smallestArea)
                    continue;

                smallestArea = area;
                parent = candidate;
            }

            _parents[loopIndex] = parent;
        }
    }

    private GeometryExtrusionBuilder.Contour BuildContour(int loopIndex)
    {
        var contour = _builder.RentContour();
        contour.Points.AddRange(_loops[loopIndex]);
        contour.Samples.AddRange(_loopSamples[loopIndex]);
        for (var index = 0; index < _loops[loopIndex].Count; index++)
            contour.IsBridgeEdge.Add(false);

        for (var child = 0; child < _loops.Count; child++)
        {
            if (_parents[child] != loopIndex)
                continue;

            var childContour = BuildContour(child);
            Splice(contour, childContour);
            _builder.ReturnContour(childContour);
        }

        return contour;
    }

    /// <summary>
    /// Splices a nested contour into its parent at the closest pair of points, so the hole becomes a zero-width slit
    /// of the parent outline. The two bridge edges are marked to keep them free of walls.
    /// </summary>
    private void Splice(GeometryExtrusionBuilder.Contour parent, GeometryExtrusionBuilder.Contour child)
    {
        FindClosestPair(parent.Points, child.Points, out var parentIndex, out var childIndex);

        _splicePoints.Clear();
        _spliceSamples.Clear();
        _spliceBridgeEdges.Clear();

        for (var index = 0; index <= parentIndex; index++)
        {
            _splicePoints.Add(parent.Points[index]);
            _spliceSamples.Add(parent.Samples[index]);
        }

        for (var edge = 0; edge < parentIndex; edge++)
            _spliceBridgeEdges.Add(parent.IsBridgeEdge[edge]);

        _spliceBridgeEdges.Add(true);
        for (var step = 0; step < child.Points.Count; step++)
        {
            var index = (childIndex + step) % child.Points.Count;
            _splicePoints.Add(child.Points[index]);
            _spliceSamples.Add(child.Samples[index]);
        }

        _splicePoints.Add(child.Points[childIndex]);
        _spliceSamples.Add(child.Samples[childIndex]);

        for (var step = 0; step < child.Points.Count; step++)
            _spliceBridgeEdges.Add(child.IsBridgeEdge[(childIndex + step) % child.Points.Count]);
        _spliceBridgeEdges.Add(true);

        for (var index = parentIndex; index < parent.Points.Count; index++)
        {
            _splicePoints.Add(parent.Points[index]);
            _spliceSamples.Add(parent.Samples[index]);
        }

        for (var edge = parentIndex; edge < parent.Points.Count; edge++)
            _spliceBridgeEdges.Add(parent.IsBridgeEdge[edge]);

        parent.Points.Clear();
        parent.Points.AddRange(_splicePoints);
        parent.Samples.Clear();
        parent.Samples.AddRange(_spliceSamples);
        parent.IsBridgeEdge.Clear();
        parent.IsBridgeEdge.AddRange(_spliceBridgeEdges);
    }

    private static void FindClosestPair(List<Vector3> parent, List<Vector3> child, out int parentIndex, out int childIndex)
    {
        parentIndex = 0;
        childIndex = 0;
        var closest = float.MaxValue;
        for (var i = 0; i < parent.Count; i++)
        {
            for (var j = 0; j < child.Count; j++)
            {
                var distance = Vector3.DistanceSquared(parent[i], child[j]);
                if (distance >= closest)
                    continue;

                closest = distance;
                parentIndex = i;
                childIndex = j;
            }
        }
    }

    private Vector2 To2D(Vector3 point) => new(Vector3.Dot(point, _planeU), Vector3.Dot(point, _planeV));

    private float SignedArea(List<Vector3> loop) => GeometryExtrusionBuilder.SignedArea(loop, _planeU, _planeV);

    private static bool Contains(List<Vector3> loop, Vector2 point)
    {
        var inside = false;
        for (int index = 0, previous = loop.Count - 1; index < loop.Count; previous = index++)
        {
            var a = loop[index];
            var b = loop[previous];
            if ((a.Y > point.Y) != (b.Y > point.Y) && point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X)
                inside = !inside;
        }

        return inside;
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return string.IsNullOrEmpty(_statusMessage) ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;
    }

    public string GetStatusMessage() => _statusMessage;

    private const float DedupeDistanceSquared = 1e-12f;

    private readonly GeometryExtrusionBuilder _builder = new();
    private readonly List<List<Vector3>> _loops = [];
    private readonly List<List<int>> _loopSamples = [];
    private readonly List<List<Vector3>> _loopPool = [];
    private readonly List<List<int>> _loopSamplePool = [];
    private readonly List<Vector3> _scratch = [];
    private readonly List<int> _scratchSamples = [];
    private readonly List<Vector3> _splicePoints = [];
    private readonly List<int> _spliceSamples = [];
    private readonly List<bool> _spliceBridgeEdges = [];
    private int[] _parents = [];
    private Vector3 _planeU;
    private Vector3 _planeV;
    private string _statusMessage = string.Empty;

    [Input(Guid = "7c148d6e-84b6-43f5-8a09-9f88d6183b48")]
    public readonly InputSlot<Geometry> Curves = new();

    [Input(Guid = "6256a7bd-bd12-4d43-a5f2-21d0c674e225")]
    public readonly InputSlot<float> Depth = new();

    [Input(Guid = "da11255e-2ecf-45ac-a727-73370683feed")]
    public readonly InputSlot<Vector3> Direction = new(new Vector3(0, 0, 1));

    [Input(Guid = "5722145b-471e-4fa5-95c4-0308b155a096")]
    public readonly InputSlot<float> Tolerance = new();

    [Input(Guid = "2f6d8c41-9b3e-4a72-8d05-6c1e7f2a9b34")]
    public readonly InputSlot<int> Segments = new(1);

    [Input(Guid = "7a4c1e93-5d28-4b06-9f71-3e8a2c5d0b46")]
    public readonly InputSlot<Vector2> GainAndBias = new(new Vector2(0.5f, 0.5f));

    [Input(Guid = "3325b0a8-96cb-49bb-9a07-05070f6b5273")]
    public readonly InputSlot<Curve> MappingCurve = new();

    [Input(Guid = "d827b3e9-301b-4024-9ee4-7ea3f7a1a69f")]
    public readonly InputSlot<bool> Front = new();

    [Input(Guid = "5be214cd-c690-406d-b5bc-32dd1e36d56f")]
    public readonly InputSlot<bool> Back = new();

    [Input(Guid = "f3d1bfbd-349b-494a-b5a3-4ce8583c45fb")]
    public readonly InputSlot<bool> Sides = new();
}
