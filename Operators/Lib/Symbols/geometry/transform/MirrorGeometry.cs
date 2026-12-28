#nullable enable
using Lib.Utils;
using T3.Core.Utils;

namespace Lib.geometry.transform;

/// <summary>
/// Mirrors a Geometry at up to three perpendicular planes and joins the halves, like Blender's mirror modifier. The
/// planes are applied one after the other, so two of them give four copies. Cut first removes one side of each plane.
/// </summary>
[Guid("a7c3e518-4f0b-4d92-8b66-3e1d95f7c02a")]
[ExportDependencies("CDT.Core.dll")]
internal sealed class MirrorGeometry : Instance<MirrorGeometry>, ITransformable, IStatusProvider
{
    [Output(Guid = "5e90b2d7-1c48-4a3f-97e5-d06b8f41c7a3")]
    public readonly TransformCallbackSlot<Geometry?> Result = new();

    public MirrorGeometry()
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
        var mirrorX = MirrorX.GetValue(context);
        var mirrorY = MirrorY.GetValue(context);
        var mirrorZ = MirrorZ.GetValue(context);
        var center = Center.GetValue(context);
        var rotationDegrees = Rotation.GetValue(context);
        var cut = (CutModes)Cut.GetValue(context).Clamp(0, (int)CutModes.KeepNegative);
        var keepsOriginal = KeepOriginal.GetValue(context);
        var merges = Merge.GetValue(context);
        var mergeDistance = MathF.Max(MergeDistance.GetValue(context), 0);
        var mirroredAttribute = SetMirrored.GetValue(context)?.Trim() ?? string.Empty;

        _statusMessage = mirrorX || mirrorY || mirrorZ ? string.Empty : "Turn on at least one axis to mirror the geometry.";
        if (geometry == null)
        {
            Result.Value = null;
            return;
        }

        var rotation = Quaternion.CreateFromYawPitchRoll(rotationDegrees.Y.ToRadians(), rotationDegrees.X.ToRadians(), rotationDegrees.Z.ToRadians());
        var x = Vector3.Transform(Vector3.UnitX, rotation);
        var y = Vector3.Transform(Vector3.UnitY, rotation);
        var z = Vector3.Transform(Vector3.UnitZ, rotation);
        if (cut != CutModes.Off)
        {
            // All cuts come first, so there is less to mirror. The points they create must be close enough to be merged.
            var tolerance = GeometryPlaneCut.GetTolerance(geometry, center);
            mergeDistance = MathF.Max(mergeDistance, tolerance);
            if (merges)
                tolerance = mergeDistance;

            var side = cut == CutModes.KeepPositive ? 1 : -1;
            var hadPoints = geometry.PointCount > 0;
            if (mirrorX)
                geometry = _cutX.Apply(geometry, center, x * side, tolerance);

            if (mirrorY)
                geometry = _cutY.Apply(geometry, center, y * side, tolerance);

            if (mirrorZ)
                geometry = _cutZ.Apply(geometry, center, z * side, tolerance);

            if (hadPoints && geometry.PointCount == 0)
                _statusMessage = "Cut removed everything. Keep the other side or move the Center.";
        }

        var settings = new GeometryMirror.Settings(center, x, keepsOriginal, merges ? mergeDistance : -1, mirroredAttribute);
        if (mirrorX)
            geometry = _mirrorX.Apply(geometry, settings);

        if (mirrorY)
            geometry = _mirrorY.Apply(geometry, settings with { Normal = y });

        if (mirrorZ)
            geometry = _mirrorZ.Apply(geometry, settings with { Normal = z });

        Result.Value = geometry;
    }

    private enum CutModes
    {
        Off,
        KeepPositive,
        KeepNegative,
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return _statusMessage.Length > 0 ? IStatusProvider.StatusLevel.Warning : IStatusProvider.StatusLevel.Success;
    }

    public string GetStatusMessage() => _statusMessage;

    private readonly GeometryPlaneCut _cutX = new();
    private readonly GeometryPlaneCut _cutY = new();
    private readonly GeometryPlaneCut _cutZ = new();
    private readonly GeometryMirror _mirrorX = new();
    private readonly GeometryMirror _mirrorY = new();
    private readonly GeometryMirror _mirrorZ = new();
    private string _statusMessage = string.Empty;

    [Input(Guid = "c81f6a04-e25d-47b9-a3f0-9b7e2c64d185")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "0d5b73e9-86a1-4c2e-b7f4-e8306d91fa5c")]
    public readonly InputSlot<bool> MirrorX = new();

    [Input(Guid = "2f94c8a6-b37e-4105-8dc9-51f7e0a6b34d")]
    public readonly InputSlot<bool> MirrorY = new();

    [Input(Guid = "47e2d0b5-9f6c-4b83-a01e-c6d85f39e7b2")]
    public readonly InputSlot<bool> MirrorZ = new();

    [Input(Guid = "6ab91f3d-05c7-4e68-92bd-f4e7a183c50e")]
    public readonly InputSlot<Vector3> Center = new();

    [Input(Guid = "83d6e4f2-7a1b-4950-bc38-0f5c9e2db761")]
    public readonly InputSlot<Vector3> Rotation = new();

    [Input(Guid = "e5a2c70f-6d18-4b93-8f4e-10c7b9d3a862", MappedType = typeof(CutModes))]
    public readonly InputSlot<int> Cut = new();

    [Input(Guid = "9c08a75e-d4f3-4162-8e9b-7b21c6f0e5d8")]
    public readonly InputSlot<bool> KeepOriginal = new();

    [Input(Guid = "b2f75d16-3e8a-4c09-a5d1-68e94b0c7f23")]
    public readonly InputSlot<bool> Merge = new();

    [Input(Guid = "d96e0c4b-a182-4f57-b30c-25a8f7d1e694")]
    public readonly InputSlot<float> MergeDistance = new();

    [Input(Guid = "f13b8e60-5cd9-42a7-86f2-a90d4e7b1c35")]
    public readonly InputSlot<string> SetMirrored = new();
}
