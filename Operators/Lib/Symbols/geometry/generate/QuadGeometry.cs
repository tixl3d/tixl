#nullable enable
using T3.Core.Utils;

namespace Lib.geometry.generate;

/// <summary>
/// Generates a flat rectangle, split into a grid of quads. Without rotation it faces +Z and has the same UVs as
/// [QuadMesh]: U runs along +X and V along +Y.
/// </summary>
[Guid("b81f4c6d-27e9-4a53-9d0c-6e5a3f7b1c28")]
internal sealed class QuadGeometry : Instance<QuadGeometry>
{
    [Output(Guid = "4e9c2a75-d13b-4f86-a7e0-c85b1d3f6924")]
    public readonly Slot<Geometry> Result = new();

    public QuadGeometry()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var size = Size.GetValue(context) * UniformScale.GetValue(context);
        var pivot = Pivot.GetValue(context);
        var center = Center.GetValue(context);
        var segments = Segments.GetValue(context);
        var rotationDegrees = Rotation.GetValue(context);
        var columns = Math.Clamp(segments.X, 1, MaxSegments);
        var rows = Math.Clamp(segments.Y, 1, MaxSegments);
        if (columns != _columns || rows != _rows)
        {
            _columns = columns;
            _rows = rows;
            BuildTopology(columns, rows);
        }

        var rotation = Quaternion.CreateFromYawPitchRoll(rotationDegrees.Y.ToRadians(), rotationDegrees.X.ToRadians(), rotationDegrees.Z.ToRadians());
        var right = Vector3.Transform(Vector3.UnitX, rotation);
        var up = Vector3.Transform(Vector3.UnitY, rotation);
        if (_geometry.Attributes.TryGet<Vector3>(GeometryAttributeNames.Normal, AttributeDomain.Vertex, out var normals))
            Array.Fill(normals.Values, Vector3.Transform(Vector3.UnitZ, rotation));

        var positions = _geometry.Positions;
        for (var row = 0; row <= rows; row++)
        {
            var y = ((float)row / rows - 0.5f + pivot.Y) * size.Y;
            for (var column = 0; column <= columns; column++)
            {
                var x = ((float)column / columns - 0.5f + pivot.X) * size.X;
                positions[row * (columns + 1) + column] = center + right * x + up * y;
            }
        }

        // The instance is reused, so bump its Version or caching consumers keep stale results.
        _geometry.InvalidateTopologyCaches();
        Result.Value = _geometry;
    }

    private void BuildTopology(int columns, int rows)
    {
        var quadCount = columns * rows;
        _geometry.Resize((columns + 1) * (rows + 1), quadCount, quadCount * 4);
        _geometry.SetAllPrimitiveKinds(PrimitiveKinds.Polygon);
        _geometry.Parts = [];
        _geometry.Attributes.Clear();
        _geometry.Attributes.GetOrCreate<Vector3>(GeometryAttributeNames.Normal, AttributeDomain.Vertex, quadCount * 4);
        var texCoords = _geometry.Attributes.GetOrCreate<Vector2>(GeometryAttributeNames.TexCoord, AttributeDomain.Vertex, quadCount * 4).Values;

        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var quad = row * columns + column;
                _geometry.PrimitiveVertexOffsets[quad] = quad * 4;
                for (var corner = 0; corner < 4; corner++)
                {
                    // Counter-clockwise: (0,0), (1,0), (1,1), (0,1) in grid steps
                    var gridX = column + (corner is 1 or 2 ? 1 : 0);
                    var gridY = row + (corner is 2 or 3 ? 1 : 0);
                    var vertex = quad * 4 + corner;
                    _geometry.VertexPoints[vertex] = gridY * (columns + 1) + gridX;
                    texCoords[vertex] = new Vector2((float)gridX / columns, (float)gridY / rows);
                }
            }
        }

        _geometry.PrimitiveVertexOffsets[quadCount] = quadCount * 4;
    }

    private const int MaxSegments = 1024;

    private readonly Geometry _geometry = new();
    private int _columns;
    private int _rows;

    [Input(Guid = "72c8e0f4-9b15-4d3a-86fc-0a4d7e2b5913")]
    public readonly InputSlot<Vector2> Size = new();

    [Input(Guid = "a5f36b1e-c8d7-4290-9e4b-2b7c60d1f83a")]
    public readonly InputSlot<float> UniformScale = new();

    [Input(Guid = "1d7b5e93-6a2f-4c08-b4d9-f3e18a70c5b6")]
    public readonly InputSlot<Int2> Segments = new();

    [Input(Guid = "e90d4a28-3f7c-4b61-8a15-d6c2f95e7b04")]
    public readonly InputSlot<Vector2> Pivot = new();

    [Input(Guid = "c47e19d2-8b36-4fa0-95d1-7e2a0c6b84f3")]
    public readonly InputSlot<Vector3> Center = new();

    [Input(Guid = "6b2ea4d8-91c7-4f35-8d06-c7e4a1f3509b")]
    public readonly InputSlot<Vector3> Rotation = new();
}
