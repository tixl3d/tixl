using System.Numerics;
using System.Runtime.InteropServices;

namespace T3.Core.Rendering;

/// <summary>
/// Optional per-chunk data of a <see cref="T3.Core.DataTypes.MeshBuffers"/>, parallel to its chunk definitions
/// (entry n describes chunk n). Mirrors the MeshChunkAttributes struct in shared/mesh-chunks.hlsl.
/// </summary>
[StructLayout(LayoutKind.Explicit, Size = Stride)]
public struct MeshChunkAttributes
{
    /// <summary>The point the chunk's vertices are relative to; zero when they are in mesh space.</summary>
    [FieldOffset(0)]
    public Vector3 Pivot;

    /// <summary>Index into the source's material list, -1 without one.</summary>
    [FieldOffset(12)]
    public int MaterialIndex;

    /// <summary>Linear color, e.g. the base color factor of the chunk's material.</summary>
    [FieldOffset(16)]
    public Vector4 Color;

    /// <summary>Distance of the chunk's farthest vertex from <see cref="Pivot"/>.</summary>
    [FieldOffset(32)]
    public float BoundingRadius;

    /// <summary>Index of the element that generated the chunk, e.g. the character of a text, or the chunk index.</summary>
    [FieldOffset(36)]
    public int SeedIndex;

    /// <summary>Free values for the points that place the chunk, like the F1 and F2 of a point.</summary>
    [FieldOffset(40)]
    public float F1;

    /// <inheritdoc cref="F1"/>
    [FieldOffset(44)]
    public float F2;

    public const int Stride = 48;

    public static MeshChunkAttributes Default => new() { MaterialIndex = -1, Color = Vector4.One, F1 = 1 };
}
