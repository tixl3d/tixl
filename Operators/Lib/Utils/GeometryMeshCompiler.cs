#nullable enable
using System;
using System.Numerics;
using CDT;
using T3.Core.DataTypes;
using T3.Core.Rendering;
using T3.Core.Utils.Math3d;

namespace Lib.Utils;

/// <summary>
/// Compiles the polygons of a <see cref="Geometry"/> into packed PbrVertex/triangle
/// arrays: N-gons are triangulated (convex faces as a fan, concave ones with a constrained Delaunay
/// triangulation of their projected outline), per-vertex attributes resolved, tangent bases computed. One output
/// vertex per polygon vertex, written in primitive order, so a part's contiguous primitive range maps to contiguous
/// vertex and triangle ranges - that is what makes the per-part chunk table possible. Curves and polygons with fewer
/// than three vertices produce nothing. Buffers are kept between calls; use one compiler per op.
/// </summary>
internal sealed class GeometryMeshCompiler
{
    public PbrVertex[] Vertices { get; private set; } = [];
    public Int3[] Triangles { get; private set; } = [];

    /// <summary>One chunk per part in part order; a single whole-mesh chunk for part-less geometry.</summary>
    public MeshChunkDef[] Chunks { get; private set; } = [];

    /// <summary>True if the last compile found the float attribute named as selection, on any domain.</summary>
    public bool HasSelection { get; private set; }

    /// <summary>
    /// Compiles the polygon primitives of <paramref name="geometry"/>. With <paramref name="relativeToPartPivots"/>
    /// the vertex positions of every part are expressed relative to its pivot, so a chunk draw can place the part
    /// with a point transform.
    /// </summary>
    /// <param name="selectionName">
    /// Float attribute written to the vertices' Selection, promoted from point, primitive or part like the color.
    /// Null writes <paramref name="missingSelection"/> everywhere.
    /// </param>
    /// <param name="missingSelection">The Selection of every vertex when the attribute doesn't exist.</param>
    public void Compile(Geometry geometry, bool relativeToPartPivots, string? selectionName = null, float missingSelection = 1)
    {
        var parts = geometry.Parts;
        SetPartCount(parts.Length);
        for (var i = 0; i < parts.Length; i++)
            SetPart(i, parts[i].PrimitiveStart, parts[i].PrimitiveCount, parts[i].Pivot);

        Compile(new Source(geometry.Positions, geometry.PrimitiveVertexOffsets, geometry.VertexPoints, geometry.PrimitiveKind,
                           geometry.Attributes, AttributeDomain.Vertex, AttributeDomain.Primitive),
                relativeToPartPivots, selectionName, missingSelection);
    }

    private readonly record struct Source(Vector3[] Positions, int[] Offsets, int[] VertexPoints, PrimitiveKinds[] Kinds,
                                          GeometryAttributes Attributes, AttributeDomain VertexDomain, AttributeDomain PrimitiveDomain)
    {
        public int PrimitiveCount => Offsets.Length - 1;

        /** Polygons with at least three vertices; everything else is skipped. */
        public bool IsDrawn(int primitive)
        {
            return Kinds[primitive] == PrimitiveKinds.Polygon && Offsets[primitive + 1] - Offsets[primitive] >= 3;
        }
    }

    private void Compile(in Source source, bool relativeToPartPivots, string? selectionName, float missingSelection)
    {
        var primitiveCount = source.PrimitiveCount;
        if (_primitiveVertexStart.Length != primitiveCount + 1)
        {
            _primitiveVertexStart = new int[primitiveCount + 1];
            _primitiveTriangleStart = new int[primitiveCount + 1];
        }

        // Triangulate first: a concave N-gon can produce a different triangle count than the fan
        _trianglesScratch.Clear();
        var vertexCount = 0;
        for (var primitive = 0; primitive < primitiveCount; primitive++)
        {
            _primitiveVertexStart[primitive] = vertexCount;
            _primitiveTriangleStart[primitive] = _trianglesScratch.Count;
            if (!source.IsDrawn(primitive))
                continue;

            var start = source.Offsets[primitive];
            var end = source.Offsets[primitive + 1];
            vertexCount += end - start;
            TriangulateFace(source, start, end);
        }

        _primitiveVertexStart[primitiveCount] = vertexCount;
        _primitiveTriangleStart[primitiveCount] = _trianglesScratch.Count;
        var triangleCount = _trianglesScratch.Count;

        if (Vertices.Length != vertexCount)
            Vertices = new PbrVertex[vertexCount];
        if (Triangles.Length != triangleCount)
            Triangles = new Int3[triangleCount];

        // Attribute lookups once, outside the loops
        var attributes = source.Attributes;
        attributes.TryGet<Vector3>(GeometryAttributeNames.Normal, source.VertexDomain, out var vertexNormals);
        attributes.TryGet<Vector2>(GeometryAttributeNames.TexCoord, source.VertexDomain, out var vertexUvs);
        attributes.TryGet<Vector2>(GeometryAttributeNames.TexCoord2, source.VertexDomain, out var vertexUvs2);
        attributes.TryGet<Vector4>(GeometryAttributeNames.Color, source.VertexDomain, out var vertexColors);

        // Other color domains are promoted to vertices here: point color, else primitive color, else part color
        GeometryAttribute<Vector4>? pointColors = null;
        GeometryAttribute<Vector4>? primitiveColors = null;
        GeometryAttribute<Vector4>? partColors = null;
        if (vertexColors == null
            && !attributes.TryGet(GeometryAttributeNames.Color, AttributeDomain.Point, out pointColors)
            && !attributes.TryGet(GeometryAttributeNames.Color, source.PrimitiveDomain, out primitiveColors))
            attributes.TryGet(GeometryAttributeNames.Color, AttributeDomain.Part, out partColors);

        // The selection is promoted the same way: vertex, else point, else primitive, else part
        GeometryAttribute<float>? vertexSelection = null;
        GeometryAttribute<float>? pointSelection = null;
        GeometryAttribute<float>? primitiveSelection = null;
        GeometryAttribute<float>? partSelection = null;
        HasSelection = selectionName != null
                       && (attributes.TryGet(selectionName, source.VertexDomain, out vertexSelection)
                           || attributes.TryGet(selectionName, AttributeDomain.Point, out pointSelection)
                           || attributes.TryGet(selectionName, source.PrimitiveDomain, out primitiveSelection)
                           || attributes.TryGet(selectionName, AttributeDomain.Part, out partSelection));

        if (partColors != null || partSelection != null)
            BuildPrimitiveToPartMap(primitiveCount);

        var positions = source.Positions;
        var vertexPoints = source.VertexPoints;
        var vertices = Vertices;
        var triangles = Triangles;

        for (var primitive = 0; primitive < primitiveCount; primitive++)
        {
            if (!source.IsDrawn(primitive))
                continue;

            var start = source.Offsets[primitive];
            var end = source.Offsets[primitive + 1];
            var cornerCount = end - start;
            var outStart = _primitiveVertexStart[primitive];

            // Face normal as fallback for meshes without a normal attribute (Newell's method handles N-gons)
            var faceNormal = GetFaceNormal(source, start, end);
            faceNormal = faceNormal.LengthSquared() > 1e-10f ? Vector3.Normalize(faceNormal) : Vector3.UnitY;

            var faceColor = Vector4.One;
            if (primitiveColors != null)
                faceColor = primitiveColors.Values[primitive];
            else if (partColors != null)
                faceColor = _primitiveToPart[primitive] >= 0 ? partColors.Values[_primitiveToPart[primitive]] : Vector4.One;

            var faceSelection = missingSelection;
            if (primitiveSelection != null)
                faceSelection = primitiveSelection.Values[primitive];
            else if (partSelection != null && _primitiveToPart[primitive] >= 0)
                faceSelection = partSelection.Values[_primitiveToPart[primitive]];

            for (var c = start; c < end; c++)
            {
                var normal = vertexNormals != null ? vertexNormals.Values[c] : faceNormal;
                var uv = vertexUvs != null ? vertexUvs.Values[c] : Vector2.Zero;
                var uv2 = vertexUvs2 != null ? vertexUvs2.Values[c] : uv;
                var color = vertexColors != null ? vertexColors.Values[c]
                            : pointColors != null ? pointColors.Values[vertexPoints[c]]
                            : faceColor;
                var selection = vertexSelection != null ? vertexSelection.Values[c]
                                : pointSelection != null ? pointSelection.Values[vertexPoints[c]]
                                : faceSelection;

                vertices[outStart + c - start] = new PbrVertex
                                                     {
                                                         Position = positions[vertexPoints[c]],
                                                         Normal = normal,
                                                         Texcoord = uv,
                                                         Texcoord2 = uv2,
                                                         Selection = selection,
                                                         ColorRgb = new Vector3(color.X, color.Y, color.Z),
                                                     };
            }

            // Tangent basis from the face's first triangle - exact for planar faces
            {
                var c0 = start;
                var c1 = start + 1;
                var c2 = start + 2;
                MeshUtils.CalcTBNSpace(positions[vertexPoints[c0]], vertexUvs?.Values[c0] ?? Vector2.Zero,
                                       positions[vertexPoints[c1]], vertexUvs?.Values[c1] ?? Vector2.UnitX,
                                       positions[vertexPoints[c2]], vertexUvs?.Values[c2] ?? Vector2.One,
                                       faceNormal, out var tangent, out var bitangent);
                if (tangent.LengthSquared() < 1e-10f || float.IsNaN(tangent.X))
                {
                    tangent = Vector3.Normalize(Vector3.Cross(faceNormal, Math.Abs(faceNormal.Y) < 0.99f ? Vector3.UnitY : Vector3.UnitX));
                    bitangent = Vector3.Cross(faceNormal, tangent);
                }

                for (var v = outStart; v < outStart + cornerCount; v++)
                {
                    vertices[v].Tangent = tangent;
                    vertices[v].Bitangent = bitangent;
                }
            }

            // The scratch triangles are face-local; offset them into this primitive's compact vertex range
            for (var triangleIndex = _primitiveTriangleStart[primitive]; triangleIndex < _primitiveTriangleStart[primitive + 1]; triangleIndex++)
            {
                var triangle = _trianglesScratch[triangleIndex];
                triangles[triangleIndex] = new Int3(outStart + triangle.X, outStart + triangle.Y, outStart + triangle.Z);
            }
        }

        BuildChunks(primitiveCount, relativeToPartPivots);
    }

    /// <summary>
    /// Triangulates one polygon into face-local corner indices. Convex faces keep the fan; concave faces use a
    /// constrained Delaunay triangulation of their projected outline, so their triangles stay inside the face.
    /// </summary>
    private void TriangulateFace(in Source source, int start, int end)
    {
        var cornerCount = end - start;
        if (cornerCount < 3)
            return;

        if (cornerCount > 3 && !IsConvexFace(source, start, end) && TryTriangulateDelaunay(source, start, end))
            return;

        for (var corner = 1; corner < cornerCount - 1; corner++)
            _trianglesScratch.Add(new Int3(0, corner, corner + 1));
    }

    private static bool IsConvexFace(in Source source, int start, int end)
    {
        var axis = DominantAxis(GetFaceNormal(source, start, end));
        var cornerCount = end - start;
        var sign = 0;
        for (var corner = 0; corner < cornerCount; corner++)
        {
            var p0 = Project(source, start + corner, axis);
            var p1 = Project(source, start + (corner + 1) % cornerCount, axis);
            var p2 = Project(source, start + (corner + 2) % cornerCount, axis);
            var cross = (p1.X - p0.X) * (p2.Y - p1.Y) - (p1.Y - p0.Y) * (p2.X - p1.X);
            if (MathF.Abs(cross) <= 1e-12f)
                continue;

            var currentSign = cross > 0 ? 1 : -1;
            if (sign == 0)
            {
                sign = currentSign;
            }
            else if (sign != currentSign)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Triangulates the polygon with CDT.NET, the constrained Delaunay triangulation [FillCurves] uses for its caps.
    /// Degenerate or self-intersecting outlines can't be constrained, so they keep the fan.
    /// </summary>
    private bool TryTriangulateDelaunay(in Source source, int start, int end)
    {
        var faceNormal = GetFaceNormal(source, start, end);
        if (faceNormal.LengthSquared() < 1e-20f)
            return false;

        var axis = DominantAxis(faceNormal);
        _delaunayVertices.Clear();
        _delaunayEdges.Clear();
        _delaunayCornerOffsets.Clear();
        _pointToDelaunay.Clear();

        var cornerCount = end - start;
        var first = -1;
        var previous = -1;
        for (var corner = 0; corner < cornerCount; corner++)
        {
            var point = source.VertexPoints[start + corner];
            if (!_pointToDelaunay.TryGetValue(point, out var vertex))
            {
                vertex = _delaunayVertices.Count;
                _pointToDelaunay[point] = vertex;
                _delaunayCornerOffsets.Add(corner);
                var projected = Project(source, start + corner, axis);
                _delaunayVertices.Add(new V2d<double>(projected.X, projected.Y));
            }

            if (first < 0)
                first = vertex;
            if (previous >= 0 && previous != vertex)
                _delaunayEdges.Add(new Edge(previous, vertex));

            previous = vertex;
        }

        if (first >= 0 && previous >= 0 && previous != first)
            _delaunayEdges.Add(new Edge(previous, first));

        if (_delaunayVertices.Count < 3 || _delaunayEdges.Count < 3)
            return false;

        var triangleStart = _trianglesScratch.Count;
        try
        {
            var triangulation = new Triangulation<double>();
            triangulation.InsertVertices(_delaunayVertices);
            triangulation.InsertEdges(_delaunayEdges);
            triangulation.EraseOuterTrianglesAndHoles();

            foreach (var triangle in triangulation.Triangles.Span)
            {
                if (triangle.V0 >= _delaunayCornerOffsets.Count
                    || triangle.V1 >= _delaunayCornerOffsets.Count
                    || triangle.V2 >= _delaunayCornerOffsets.Count)
                    continue;

                var a = _delaunayCornerOffsets[triangle.V0];
                var b = _delaunayCornerOffsets[triangle.V1];
                var c = _delaunayCornerOffsets[triangle.V2];
                if (!FacesNormal(source, start, a, b, c, faceNormal))
                    (b, c) = (c, b);

                _trianglesScratch.Add(new Int3(a, b, c));
            }
        }
        catch (Exception)
        {
            // CDT refuses degenerate or self-intersecting constraints; the fan at least stays drawable
            _trianglesScratch.RemoveRange(triangleStart, _trianglesScratch.Count - triangleStart);
            return false;
        }

        return _trianglesScratch.Count > triangleStart;
    }

    private static bool FacesNormal(in Source source, int start, int a, int b, int c, Vector3 normal)
    {
        var p0 = source.Positions[source.VertexPoints[start + a]];
        var p1 = source.Positions[source.VertexPoints[start + b]];
        var p2 = source.Positions[source.VertexPoints[start + c]];
        return Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), normal) >= 0;
    }

    /// <summary>Newell's method: robust for non-planar N-gons and for faces without a normal attribute.</summary>
    private static Vector3 GetFaceNormal(in Source source, int start, int end)
    {
        var normal = Vector3.Zero;
        for (var corner = start; corner < end; corner++)
        {
            var next = corner + 1 == end ? start : corner + 1;
            var p0 = source.Positions[source.VertexPoints[corner]];
            var p1 = source.Positions[source.VertexPoints[next]];
            normal += new Vector3((p0.Y - p1.Y) * (p0.Z + p1.Z),
                                  (p0.Z - p1.Z) * (p0.X + p1.X),
                                  (p0.X - p1.X) * (p0.Y + p1.Y));
        }

        return normal;
    }

    /** The axis the face normal points along most, so projecting away from it keeps the outline's area. */
    private static int DominantAxis(Vector3 normal)
    {
        var x = MathF.Abs(normal.X);
        var y = MathF.Abs(normal.Y);
        var z = MathF.Abs(normal.Z);
        if (x >= y && x >= z)
            return 0;

        return y >= z ? 1 : 2;
    }

    private static Vector2 Project(in Source source, int corner, int axis)
    {
        var position = source.Positions[source.VertexPoints[corner]];
        return axis switch
                   {
                       0 => new Vector2(position.Y, position.Z),
                       1 => new Vector2(position.X, position.Z),
                       _ => new Vector2(position.X, position.Y),
                   };
    }

    private void BuildChunks(int primitiveCount, bool relativeToPartPivots)
    {
        var vertices = Vertices;
        if (_partCount == 0)
        {
            if (Chunks.Length != 1)
                Chunks = new MeshChunkDef[1];

            Chunks[0] = new MeshChunkDef
                            {
                                StartFaceIndex = 0,
                                FaceCount = Triangles.Length,
                                StartVertexIndex = 0,
                                VertexCount = vertices.Length,
                            };
            return;
        }

        if (Chunks.Length != _partCount)
            Chunks = new MeshChunkDef[_partCount];

        for (var partIndex = 0; partIndex < _partCount; partIndex++)
        {
            var first = Math.Clamp(_partStarts[partIndex], 0, primitiveCount);
            var end = Math.Clamp(first + _partCounts[partIndex], first, primitiveCount);
            var vertexStart = _primitiveVertexStart[first];
            var vertexEnd = _primitiveVertexStart[end];

            if (relativeToPartPivots)
            {
                var pivot = _partPivots[partIndex];
                for (var v = vertexStart; v < vertexEnd; v++)
                    vertices[v].Position -= pivot;
            }

            Chunks[partIndex] = new MeshChunkDef
                                    {
                                        StartFaceIndex = _primitiveTriangleStart[first],
                                        FaceCount = _primitiveTriangleStart[end] - _primitiveTriangleStart[first],
                                        StartVertexIndex = vertexStart,
                                        VertexCount = vertexEnd - vertexStart,
                                    };
        }
    }

    private void BuildPrimitiveToPartMap(int primitiveCount)
    {
        if (_primitiveToPart.Length != primitiveCount)
            _primitiveToPart = new int[primitiveCount];
        Array.Fill(_primitiveToPart, -1);

        for (var partIndex = 0; partIndex < _partCount; partIndex++)
        {
            var end = Math.Min(_partStarts[partIndex] + _partCounts[partIndex], primitiveCount);
            for (var primitive = _partStarts[partIndex]; primitive < end; primitive++)
                _primitiveToPart[primitive] = partIndex;
        }
    }

    private void SetPartCount(int count)
    {
        _partCount = count;
        if (_partStarts.Length >= count)
            return;

        _partStarts = new int[count];
        _partCounts = new int[count];
        _partPivots = new Vector3[count];
    }

    private void SetPart(int index, int primitiveStart, int primitiveCount, Vector3 pivot)
    {
        _partStarts[index] = primitiveStart;
        _partCounts[index] = primitiveCount;
        _partPivots[index] = pivot;
    }

    private readonly List<Int3> _trianglesScratch = [];
    private readonly List<V2d<double>> _delaunayVertices = [];
    private readonly List<Edge> _delaunayEdges = [];
    private readonly List<int> _delaunayCornerOffsets = [];
    private readonly Dictionary<int, int> _pointToDelaunay = [];
    private int[] _primitiveVertexStart = [];
    private int[] _primitiveTriangleStart = [];
    private int[] _primitiveToPart = [];
    private int _partCount;
    private int[] _partStarts = [];
    private int[] _partCounts = [];
    private Vector3[] _partPivots = [];
}
