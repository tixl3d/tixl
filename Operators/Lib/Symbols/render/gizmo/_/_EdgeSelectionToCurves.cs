#nullable enable
namespace Lib.render.gizmo.@_;

/// <summary>
/// Edges aren't elements that can be drawn or filtered on their own, so the previews show selected ones as curves.
/// </summary>
[Guid("17391b84-3612-4738-a018-e7b5ad52e257")]
internal sealed class _EdgeSelectionToCurves : Instance<_EdgeSelectionToCurves>
{
    [Output(Guid = "cb24b9df-b5f5-4cd2-8d27-50292bfce39b")]
    public readonly Slot<Geometry?> Result = new();

    public _EdgeSelectionToCurves()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        if (source == null || !source.Attributes.TryGet<float>(GeometryAttributeNames.Selection, AttributeDomain.Edge, out var selection))
        {
            Result.Value = source;
            return;
        }

        var edges = source.Edges.Edges;
        var weights = selection.Values;
        var edgeCount = Math.Min(edges.Length, weights.Length);
        var curveCount = 0;
        for (var edge = 0; edge < edgeCount; edge++)
        {
            if (weights[edge] > 0)
                curveCount++;
        }

        _curves.Resize(curveCount * 2, curveCount, curveCount * 2);
        _curves.Attributes.Clear();
        var curveWeights = _curves.Attributes.GetOrCreate<float>(GeometryAttributeNames.Selection, AttributeDomain.Primitive, curveCount).Values;
        var curve = 0;
        for (var edge = 0; edge < edgeCount; edge++)
        {
            if (weights[edge] <= 0)
                continue;

            var start = curve * 2;
            _curves.Positions[start] = source.Positions[edges[edge].PointA];
            _curves.Positions[start + 1] = source.Positions[edges[edge].PointB];
            _curves.VertexPoints[start] = start;
            _curves.VertexPoints[start + 1] = start + 1;
            _curves.PrimitiveVertexOffsets[curve] = start;
            _curves.PrimitiveKind[curve] = PrimitiveKinds.Curve;
            _curves.PrimitiveClosed[curve] = false;
            curveWeights[curve] = weights[edge];
            curve++;
        }

        _curves.PrimitiveVertexOffsets[curveCount] = curveCount * 2;
        _curves.InvalidateTopologyCaches();
        Result.Value = _curves;
    }

    private readonly T3.Core.DataTypes.Geometry _curves = new();

    [Input(Guid = "ca85d362-3a69-48e7-95ad-84598f730707")]
    public readonly InputSlot<Geometry> Geometry = new();
}
