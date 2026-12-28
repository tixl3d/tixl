#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using T3.Core.DataTypes;

namespace Lib.Utils.Solids;

/// <summary>
/// Splits a geometry into the closed solids it consists of. Each connected surface is one; a surface that looks inwards
/// is a cavity and stays with the solid around it. Pieces that aren't closed are reported and left out.
/// </summary>
internal sealed class SolidExtractor
{
    /// <summary>What a triangle was made from.</summary>
    /// <param name="A">Vertices of the source, not points.</param>
    public readonly record struct SourceTriangle(int A, int B, int C, int Face);

    /// <summary>Triangles sharing a plane. A polygon that isn't flat has one face per triangle.</summary>
    public readonly record struct SourceFace(int Primitive, int TriangleStart, int TriangleCount);

    public readonly List<SourceTriangle> Triangles = [];
    public readonly List<SourceFace> Faces = [];

    /// <summary>
    /// Per point. Points of different solids that are almost at the same position are moved to exactly the same one.
    /// Otherwise solids that touch, like the pieces of a fracture, would keep a gap that is too thin to see.
    /// </summary>
    public Vector3[] Positions = [];

    /// <summary>The largest distance at which positions count as the same.</summary>
    public float Tolerance { get; private set; }

    /// <summary>Per primitive: its first face. The next entry is the end.</summary>
    public int[] PrimitiveFaces = [];

    /// <summary>Per primitive: whether it belongs to a piece with open borders.</summary>
    public bool[] IsOpenPrimitive = [];

    /// <summary>Per input: its solids.</summary>
    public readonly List<List<SolidMesh>> Solids = [];

    /// <summary>Per input: the number of open pieces.</summary>
    public readonly List<int> OpenPieceCounts = [];

    /// <param name="geometry">All inputs, appended. Contains no curves.</param>
    /// <param name="primitiveEnds">Per input: the end of its primitives.</param>
    public void Extract(Geometry geometry, List<int> primitiveEnds)
    {
        _geometry = geometry;
        Solids.Clear();
        OpenPieceCounts.Clear();
        AlignPositions();
        Triangulate();

        // Pieces are connected by their points
        _pointGroups.Reset(geometry.PointCount);
        foreach (var triangle in Triangles)
        {
            _pointGroups.Join(Point(triangle.A), Point(triangle.B));
            _pointGroups.Join(Point(triangle.B), Point(triangle.C));
        }

        _weldedPoints = new int[geometry.PointCount];
        for (var point = 0; point < _weldedPoints.Length; point++)
            _weldedPoints[point] = point;

        var start = 0;
        foreach (var end in primitiveEnds)
        {
            ExtractInput(PrimitiveFaces[start], PrimitiveFaces[end]);
            start = end;
        }
    }

    private void AlignPositions()
    {
        Positions = (Vector3[])_geometry.Positions.Clone();
        var points = new HashSet<int>(_geometry.VertexPoints);
        _weldGroups.Reset(Positions.Length);
        Tolerance = GetWeldTolerance(points);
        if (!_welder.Join(_geometry.Positions, points, Tolerance, _weldGroups))
            return;

        foreach (var point in points)
            Positions[point] = _geometry.Positions[_weldGroups.Find(point)];
    }

    private float GetWeldTolerance(IEnumerable<int> points)
    {
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        foreach (var point in points)
        {
            min = Vector3.Min(min, _geometry.Positions[point]);
            max = Vector3.Max(max, _geometry.Positions[point]);
        }

        // Far from the origin, rounding errors are larger
        return MathF.Max(Vector3.Distance(min, max), MathF.Max(min.Length(), max.Length()) * 0.2f) * WeldTolerance;
    }

    private void Triangulate()
    {
        var primitiveCount = _geometry.PrimitiveCount;
        Triangles.Clear();
        Faces.Clear();
        PrimitiveFaces = new int[primitiveCount + 1];
        IsOpenPrimitive = new bool[primitiveCount];
        for (var primitive = 0; primitive < primitiveCount; primitive++)
        {
            PrimitiveFaces[primitive] = Faces.Count;
            var start = _geometry.PrimitiveVertexOffsets[primitive];
            var end = _geometry.PrimitiveVertexOffsets[primitive + 1];
            if (end - start < 3)
                continue;

            var count = end - start;
            var firstCorner = 0;
            if (count == 3 || IsConvex(start, end) || !_triangulator.TryDelaunay(Positions, _geometry.VertexPoints, start, end))
            {
                _triangulator.Fan(count);
                firstCorner = GetLowestCorner(start, end) - start;
            }

            var isFlat = IsFlat(start, end);
            var firstTriangle = Triangles.Count;
            foreach (var corners in _triangulator.Triangles)
            {
                Triangles.Add(new SourceTriangle(start + (corners.X + firstCorner) % count, start + (corners.Y + firstCorner) % count,
                                                 start + (corners.Z + firstCorner) % count, Faces.Count));
                if (!isFlat)
                    Faces.Add(new SourceFace(primitive, Triangles.Count - 1, 1));
            }

            if (isFlat)
                Faces.Add(new SourceFace(primitive, firstTriangle, Triangles.Count - firstTriangle));
        }

        PrimitiveFaces[primitiveCount] = Faces.Count;
    }

    /// <summary>
    /// The corner a fan starts at. The two sides of a wall between touching solids must find the same one: polygons are
    /// never perfectly flat, so with other diagonals they would only touch in places.
    /// </summary>
    private int GetLowestCorner(int start, int end)
    {
        var lowest = start;
        for (var vertex = start + 1; vertex < end; vertex++)
        {
            var a = Position(vertex);
            var b = Position(lowest);
            if (a.X < b.X || a.X == b.X && (a.Y < b.Y || a.Y == b.Y && a.Z < b.Z))
                lowest = vertex;
        }

        return lowest;
    }

    private bool IsConvex(int start, int end)
    {
        var normal = PolygonTriangulator.GetFaceNormal(Positions, _geometry.VertexPoints, start, end);
        var previous = Position(end - 2);
        var current = Position(end - 1);
        var turn = 0f;
        for (var vertex = start; vertex < end; vertex++)
        {
            var next = Position(vertex);
            var incoming = current - previous;
            var outgoing = next - current;
            if (Vector3.Dot(Vector3.Cross(incoming, outgoing), normal) < 0)
                return false;

            turn += MathF.Atan2(Vector3.Cross(incoming, outgoing).Length(), Vector3.Dot(incoming, outgoing));
            previous = current;
            current = next;
        }

        // An outline going around twice only has convex corners too
        return turn < 3 * MathF.PI;
    }

    private bool IsFlat(int start, int end)
    {
        if (end - start == 3)
            return true;

        var normal = PolygonTriangulator.GetFaceNormal(Positions, _geometry.VertexPoints, start, end);
        var length = normal.Length();
        if (length < 1e-20f)
            return false;

        normal /= length;
        var origin = Position(start);
        var maxDistance = 0f;
        var size = 0f;
        for (var vertex = start + 1; vertex < end; vertex++)
        {
            var offset = Position(vertex) - origin;
            maxDistance = MathF.Max(maxDistance, MathF.Abs(Vector3.Dot(offset, normal)));
            size = MathF.Max(size, offset.Length());
        }

        return maxDistance <= size * 1e-5f + origin.Length() * 1e-6f;
    }

    private void ExtractInput(int faceStart, int faceEnd)
    {
        var solids = new List<SolidMesh>();
        Solids.Add(solids);
        OpenPieceCounts.Add(0);
        if (faceStart == faceEnd)
            return;

        var triangleStart = Faces[faceStart].TriangleStart;
        var triangleEnd = Faces[faceEnd - 1].TriangleStart + Faces[faceEnd - 1].TriangleCount;
        CollectPieces(triangleStart, triangleEnd);
        var hasOpen = false;
        foreach (var piece in _pieces)
        {
            piece.IsOpen = !IsClosed(piece);
            hasOpen |= piece.IsOpen;
        }

        // Points that only have the same position often are what keeps a surface from being closed
        if (hasOpen && WeldOpenPieces())
        {
            CollectPieces(triangleStart, triangleEnd);
            foreach (var piece in _pieces)
                piece.IsOpen = !IsClosed(piece);
        }

        var totalVolume = 0.0;
        foreach (var piece in _pieces)
        {
            if (piece.IsOpen)
            {
                OpenPieceCounts[^1]++;
                foreach (var triangle in piece.Triangles)
                    IsOpenPrimitive[Faces[Triangles[triangle].Face].Primitive] = true;

                continue;
            }

            Measure(piece);
            totalVolume += piece.Volume;
        }

        BuildSolids(solids, isInsideOut: totalVolume < 0);
    }

    private void CollectPieces(int triangleStart, int triangleEnd)
    {
        _pieces.Clear();
        _pieceIndices.Clear();
        for (var triangle = triangleStart; triangle < triangleEnd; triangle++)
        {
            var source = Triangles[triangle];
            var group = _pointGroups.Find(Point(source.A));
            if (!_pieceIndices.TryGetValue(group, out var index))
            {
                index = _pieces.Count;
                _pieceIndices[group] = index;
                _pieces.Add(new Piece());
            }

            _pieces[index].Triangles.Add(triangle);
        }
    }

    /** Every edge must be used as often in one direction as in the other. */
    private bool IsClosed(Piece piece)
    {
        _edgeBalance.Clear();
        foreach (var triangle in piece.Triangles)
        {
            var source = Triangles[triangle];
            CountEdge(WeldedPoint(source.A), WeldedPoint(source.B));
            CountEdge(WeldedPoint(source.B), WeldedPoint(source.C));
            CountEdge(WeldedPoint(source.C), WeldedPoint(source.A));
        }

        foreach (var balance in _edgeBalance.Values)
        {
            if (balance != 0)
                return false;
        }

        return true;
    }

    private void CountEdge(int a, int b)
    {
        if (a == b)
            return;

        var key = a < b ? (a, b) : (b, a);
        _edgeBalance.TryGetValue(key, out var balance);
        _edgeBalance[key] = balance + (a < b ? 1 : -1);
    }

    /// <summary>
    /// Joins points at the same position along the borders of open pieces. Pieces that are closed on their own stay
    /// separate, even where they touch.
    /// </summary>
    private bool WeldOpenPieces()
    {
        _borderPoints.Clear();
        foreach (var piece in _pieces)
        {
            if (!piece.IsOpen)
                continue;

            IsClosed(piece);
            foreach (var (edge, balance) in _edgeBalance)
            {
                if (balance == 0)
                    continue;

                _borderPoints.Add(edge.Item1);
                _borderPoints.Add(edge.Item2);
            }
        }

        _weldGroups.Reset(_geometry.PointCount);
        if (!_welder.Join(_geometry.Positions, _borderPoints, GetWeldTolerance(_borderPoints), _weldGroups))
            return false;

        foreach (var point in _borderPoints)
        {
            var group = _weldGroups.Find(point);
            _weldedPoints[point] = group;
            _pointGroups.Join(point, group);
        }

        return true;
    }

    private void Measure(Piece piece)
    {
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        var origin = Position(Triangles[piece.Triangles[0]].A);
        var volume = 0.0;
        foreach (var triangle in piece.Triangles)
        {
            var source = Triangles[triangle];
            var a = Position(source.A) - origin;
            var b = Position(source.B) - origin;
            var c = Position(source.C) - origin;
            volume += Vector3.Dot(a, Vector3.Cross(b, c));
            min = Vector3.Min(min, Vector3.Min(a, Vector3.Min(b, c)));
            max = Vector3.Max(max, Vector3.Max(a, Vector3.Max(b, c)));
        }

        piece.Min = min + origin;
        piece.Max = max + origin;
        piece.Volume = volume / 6;
    }

    private void BuildSolids(List<SolidMesh> solids, bool isInsideOut)
    {
        var sign = isInsideOut ? -1 : 1;
        foreach (var piece in _pieces)
        {
            // No volume is a surface folded onto itself, which has no effect
            if (piece.IsOpen || piece.Volume * sign <= 0)
                continue;

            piece.Solid = new SolidMesh();
            solids.Add(piece.Solid);
            AddTo(piece.Solid, piece, isInsideOut);
        }

        foreach (var piece in _pieces)
        {
            if (piece.IsOpen || piece.Volume * sign >= 0)
                continue;

            var parent = FindSurrounding(piece, sign);
            if (parent != null)
            {
                AddTo(parent.Solid!, piece, isInsideOut);
                continue;
            }

            // Alone, it can only be a solid with flipped faces
            var solid = new SolidMesh();
            solids.Add(solid);
            AddTo(solid, piece, !isInsideOut);
        }
    }

    private Piece? FindSurrounding(Piece cavity, int sign)
    {
        Piece? best = null;
        var point = Position(Triangles[cavity.Triangles[0]].A);
        foreach (var piece in _pieces)
        {
            if (piece.Solid == null || piece.Volume * sign <= 0 || best != null && Math.Abs(piece.Volume) >= Math.Abs(best.Volume))
                continue;

            if (Vector3.Min(piece.Min, cavity.Min) == piece.Min && Vector3.Max(piece.Max, cavity.Max) == piece.Max && IsInside(piece, point))
                best = piece;
        }

        return best;
    }

    /** By the solid angle the surface covers, which also works next to edges and corners. */
    private bool IsInside(Piece piece, Vector3 point)
    {
        var angle = 0.0;
        foreach (var triangle in piece.Triangles)
        {
            var source = Triangles[triangle];
            var a = Vector3.Normalize(Position(source.A) - point);
            var b = Vector3.Normalize(Position(source.B) - point);
            var c = Vector3.Normalize(Position(source.C) - point);
            var volume = Vector3.Dot(a, Vector3.Cross(b, c));
            var half = MathF.Atan2(volume, 1 + Vector3.Dot(a, b) + Vector3.Dot(b, c) + Vector3.Dot(c, a));
            if (!float.IsNaN(half))
                angle += 2 * half;
        }

        return Math.Abs(angle) > 2 * Math.PI;
    }

    private void AddTo(SolidMesh solid, Piece piece, bool isFlipped)
    {
        _solidPoints.Clear();
        foreach (var triangle in piece.Triangles)
        {
            var source = Triangles[triangle];
            var a = WeldedPoint(source.A);
            var b = WeldedPoint(source.B);
            var c = WeldedPoint(source.C);
            if (a == b || b == c || c == a)
                continue;

            if (isFlipped)
                (b, c) = (c, b);

            solid.AddTriangle(GetSolidPoint(solid, a), GetSolidPoint(solid, b), GetSolidPoint(solid, c), source.Face);
        }
    }

    private int GetSolidPoint(SolidMesh solid, int point)
    {
        if (_solidPoints.TryGetValue(point, out var index))
            return index;

        index = solid.Positions.Count;
        solid.Positions.Add(Positions[point]);
        _solidPoints[point] = index;
        return index;
    }

    private int Point(int vertex) => _geometry.VertexPoints[vertex];
    private int WeldedPoint(int vertex) => _weldedPoints[_geometry.VertexPoints[vertex]];
    private Vector3 Position(int vertex) => Positions[_geometry.VertexPoints[vertex]];

    private sealed class Piece
    {
        public readonly List<int> Triangles = [];
        public bool IsOpen;
        public double Volume;
        public Vector3 Min;
        public Vector3 Max;
        public SolidMesh? Solid;
    }

    /** Relative to the size of the geometry. Text formats often keep only six digits. */
    private const float WeldTolerance = 5e-6f;

    private Geometry _geometry = null!;
    private int[] _weldedPoints = [];
    private readonly PolygonTriangulator _triangulator = new();
    private readonly DisjointSets _pointGroups = new();
    private readonly DisjointSets _weldGroups = new();
    private readonly PositionWelder _welder = new();
    private readonly List<Piece> _pieces = [];
    private readonly Dictionary<int, int> _pieceIndices = [];
    private readonly Dictionary<(int, int), int> _edgeBalance = [];
    private readonly HashSet<int> _borderPoints = [];
    private readonly Dictionary<int, int> _solidPoints = [];
}
