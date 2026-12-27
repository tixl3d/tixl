#nullable enable
using Lib.Utils;

namespace Lib.geometry.convert;

/// <summary>
/// Turns a CPU point list into the points of a Geometry without primitives. The point's fields become the point
/// attributes Orientation, Scale, Color, F1 and F2; separator points are skipped.
/// </summary>
[Guid("1e8d4b67-c2f5-4093-a7b1-5d9e0c36f284")]
internal sealed class PointsToGeometry : Instance<PointsToGeometry>, IStatusProvider
{
    [Output(Guid = "93a7f0d5-6b1e-4c82-8e4f-27c5b9d10a36")]
    public readonly Slot<Geometry?> Result = new();

    public PointsToGeometry()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var list = Points.GetValue(context);
        _statusMessage = string.Empty;
        if (list is not StructuredList<Point> points)
        {
            if (list != null)
                _statusMessage = "The list doesn't contain points.";

            Result.Value = null;
            return;
        }

        var sourcePoints = points.TypedElements;
        var count = 0;
        for (var index = 0; index < points.NumElements; index++)
        {
            if (!Point.IsSeparator(sourcePoints[index]))
                count++;
        }

        _output.Resize(count, 0, 0);
        var attributes = _output.Attributes;
        var orientations = attributes.GetOrCreate<Vector4>(GeometryAttributeNames.Orientation, AttributeDomain.Point, count).Values;
        var scales = attributes.GetOrCreate<Vector3>(GeometryAttributeNames.Scale, AttributeDomain.Point, count).Values;
        var colors = attributes.GetOrCreate<Vector4>(GeometryAttributeNames.Color, AttributeDomain.Point, count).Values;
        var f1 = attributes.GetOrCreate<float>("F1", AttributeDomain.Point, count).Values;
        var f2 = attributes.GetOrCreate<float>("F2", AttributeDomain.Point, count).Values;

        var target = 0;
        for (var index = 0; index < points.NumElements; index++)
        {
            ref readonly var point = ref sourcePoints[index];
            if (Point.IsSeparator(point))
                continue;

            _output.Positions[target] = point.Position;
            orientations[target] = new Vector4(point.Orientation.X, point.Orientation.Y, point.Orientation.Z, point.Orientation.W);
            scales[target] = point.Scale;
            colors[target] = point.Color;
            f1[target] = point.F1;
            f2[target] = point.F2;
            target++;
        }

        _output.InvalidateTopologyCaches();
        Result.Value = _output;
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
        => string.IsNullOrEmpty(_statusMessage) ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;

    public string GetStatusMessage() => _statusMessage;

    private readonly Geometry _output = new();
    private string _statusMessage = string.Empty;

    [Input(Guid = "b85c1f39-04ae-4d7b-9c62-e1f7a3d8054b")]
    public readonly InputSlot<StructuredList> Points = new();
}
