#nullable enable
using Lib.Utils;
using T3.Core.Utils;

namespace Lib.geometry.modify;

/// <summary>
/// Removes everything on one side of a plane and closes the openings with flat polygons, so a solid stays a solid. The
/// plane is the one [MirrorGeometry] mirrors at along X.
/// </summary>
[Guid("52722a54-d640-46e9-97d2-aa783463fc72")]
[ExportDependencies("CDT.Core.dll")]
internal sealed class CutGeometry : Instance<CutGeometry>, ITransformable, IStatusProvider
{
    [Output(Guid = "eea15e49-29a7-4bf1-8c3c-fa229abbfaf4")]
    public readonly TransformCallbackSlot<Geometry?> Result = new();

    public CutGeometry()
    {
        Result.TransformableOp = this;
        Result.UpdateAction = Update;
    }

    IInputSlot ITransformable.TranslationInput => Center;
    IInputSlot ITransformable.RotationInput => Rotation;
    IInputSlot? ITransformable.ScaleInput => null;

    public Action<Instance, EvaluationContext>? TransformCallback { get; set; }

    private void Update(EvaluationContext context)
    {
        var geometry = Geometry.GetValue(context);
        var center = Center.GetValue(context);
        var rotationDegrees = Rotation.GetValue(context);
        var side = Flip.GetValue(context) ? -1 : 1;
        var fills = FillCut.GetValue(context);
        var cutAttribute = SetCut.GetValue(context)?.Trim() ?? string.Empty;
        var rimAttribute = SetCutEdges.GetValue(context)?.Trim() ?? string.Empty;

        _statusMessage = string.Empty;
        if (geometry == null)
        {
            Result.Value = null;
            return;
        }

        var rotation = Quaternion.CreateFromYawPitchRoll(rotationDegrees.Y.ToRadians(), rotationDegrees.X.ToRadians(), rotationDegrees.Z.ToRadians());
        var normal = Vector3.Transform(Vector3.UnitX, rotation) * side;
        var right = Vector3.Transform(Vector3.UnitZ, rotation) * side;
        var tolerance = GeometryPlaneCut.GetTolerance(geometry, center);
        var cut = _cut.Apply(geometry, center, normal, tolerance);
        Result.Value = _fill.Apply(_cut, geometry, cut, new GeometryCutFill.Settings(center, normal, right, tolerance, fills, cutAttribute, rimAttribute));

        if (geometry.PointCount > 0 && cut.PointCount == 0)
        {
            _statusMessage = "The cut removed everything. Turn on Flip to keep the other side, or move the Center.";
        }
        else if (_fill.HasOpenRim)
        {
            _statusMessage = "Some openings can't be filled because the surface has gaps there. Fill or join them before the cut.";
        }
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return _statusMessage.Length > 0 ? IStatusProvider.StatusLevel.Warning : IStatusProvider.StatusLevel.Success;
    }

    public string GetStatusMessage() => _statusMessage;

    private readonly GeometryPlaneCut _cut = new() { SplitsTouchingFaces = true };
    private readonly GeometryCutFill _fill = new();
    private string _statusMessage = string.Empty;

    [Input(Guid = "854154db-e5b3-46e3-b69a-c8e111721922")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "c4fa0f21-a832-4c35-8197-fc1a1170be4d")]
    public readonly InputSlot<Vector3> Center = new();

    [Input(Guid = "efbce098-eb0d-4f29-9336-0484b5d7568a")]
    public readonly InputSlot<Vector3> Rotation = new();

    [Input(Guid = "fde6f49f-cf6d-414f-b0a4-5016368b03a0")]
    public readonly InputSlot<bool> Flip = new();

    [Input(Guid = "7497b250-d8dd-49bd-878e-b9250fe687b1")]
    public readonly InputSlot<bool> FillCut = new();

    [Input(Guid = "5b166663-dcfc-4058-bf24-f91540690ef9")]
    public readonly InputSlot<string> SetCut = new();

    [Input(Guid = "d85f4bca-5931-4bf7-8423-48e103fd3415")]
    public readonly InputSlot<string> SetCutEdges = new();
}
