#nullable enable
using System.Collections.Generic;
using System.Numerics;

namespace Lib.Utils.Solids;

/// <summary>A closed triangle mesh. Every triangle knows the face it was made from, also after a boolean cut it.</summary>
internal sealed class SolidMesh
{
    public readonly List<Vector3> Positions = [];

    /// <summary>Three indices into <see cref="Positions"/> per triangle.</summary>
    public readonly List<int> Triangles = [];

    /// <summary>Per triangle: a number that is unique across all meshes of an operation. Its triangles must share a plane.</summary>
    public readonly List<int> Faces = [];

    public int TriangleCount => Faces.Count;

    public void AddTriangle(int a, int b, int c, int face)
    {
        Triangles.Add(a);
        Triangles.Add(b);
        Triangles.Add(c);
        Faces.Add(face);
    }
}
