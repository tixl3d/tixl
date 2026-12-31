#nullable enable
using Lib.Utils;
using T3.Core.Utils;

namespace Lib.geometry.attribute;

/// <summary>
/// Selects the elements of a Geometry inside a sphere or box or on one side of a plane, fading out towards its
/// surface; the CPU counterpart of [SelectPoints].
/// </summary>
[Guid("9d44fc12-3582-4d05-9c62-226c4dd4fe5b")]
internal sealed class SelectGeoByVolume : Instance<SelectGeoByVolume>, IStatusProvider, ITransformable
{
    [Output(Guid = "608bd9b9-0578-428a-bf16-b2bf45388d53")]
    public readonly TransformCallbackSlot<Geometry?> Result = new();

    public SelectGeoByVolume()
    {
        Result.TransformableOp = this;
        Result.UpdateAction = Update;
    }

    IInputSlot ITransformable.TranslationInput => Center;
    IInputSlot ITransformable.RotationInput => Rotation;
    IInputSlot ITransformable.ScaleInput => Size;

    public Action<Instance, EvaluationContext>? TransformCallback { get; set; }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var domain = (GeometrySelectionWriter.Domains)Domain.GetValue(context).Clamp(0, 4);
        var shape = (Shapes)Shape.GetValue(context).Clamp(0, 2);
        var center = Center.GetValue(context);
        var size = Size.GetValue(context) * UniformScale.GetValue(context);
        var rotationDegrees = Rotation.GetValue(context);
        var fallOff = FallOff.GetValue(context);
        var gainAndBias = GainAndBias.GetValue(context);
        var scatter = Scatter.GetValue(context);
        var seedHash = MathUtils.XxHash((uint)Seed.GetValue(context));
        var combine = (GeometrySelectionWriter.Combinations)Combine.GetValue(context).Clamp(0, 3);
        var invert = Invert.GetValue(context);
        var name = SetAttribute.GetValue(context);
        _statusMessage = string.Empty;

        if (source == null)
        {
            Result.Value = null;
            return;
        }

        var count = _writer.Begin(source, domain);
        if (count == 0 && domain == GeometrySelectionWriter.Domains.Parts)
        {
            _statusMessage = "The geometry has no parts.";
        }
        else if (count == 0 && domain == GeometrySelectionWriter.Domains.Edges)
        {
            _statusMessage = "The geometry has no edges. Only polygons have them.";
        }

        // A sphere or box reaches from -1 to 1 in its own space. A plane has no size, so its distances stay in scene units.
        var extent = shape == Shapes.Plane ? Vector3.One : size * 0.5f;
        var rotation = Quaternion.CreateFromYawPitchRoll(rotationDegrees.Y.ToRadians(), rotationDegrees.X.ToRadians(), rotationDegrees.Z.ToRadians());
        var volumeToObject = Matrix4x4.CreateScale(extent) * Matrix4x4.CreateFromQuaternion(rotation) * Matrix4x4.CreateTranslation(center);
        var hasVolume = Matrix4x4.Invert(volumeToObject, out var objectToVolume);

        var applyGainAndBias = gainAndBias != new Vector2(0.5f);
        var weights = _writer.Weights;
        for (var i = 0; i < count; i++)
        {
            if (!hasVolume)
            {
                weights[i] = 0;
                continue;
            }

            var p = Vector3.Transform(_writer.GetPosition(i), objectToVolume);
            var depth = shape switch
                            {
                                Shapes.Sphere => 1 - p.Length(),
                                Shapes.Box    => 1 - MathF.Max(MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Y)), MathF.Abs(p.Z)),
                                _             => -p.Y,
                            };

            if (scatter != 0)
                depth += scatter * (MathUtils.Hash01((uint)i + seedHash) - 0.5f);

            // Elements exactly on the surface count as inside; without the tolerance rounding would decide
            var weight = fallOff > 0.0001f
                             ? (depth / fallOff).Clamp(0, 1)
                             : depth >= -0.00001f ? 1 : 0;

            weights[i] = applyGainAndBias && weight is > 0 and < 1
                             ? weight.ApplyGainAndBias(gainAndBias.X, gainAndBias.Y)
                             : weight;
        }

        Result.Value = _writer.Finish(name, combine, invert);
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return string.IsNullOrEmpty(_statusMessage) ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;
    }

    public string GetStatusMessage() => _statusMessage;

    private enum Shapes
    {
        Sphere,
        Box,
        Plane,
    }

    private readonly GeometrySelectionWriter _writer = new();
    private string _statusMessage = string.Empty;

    [Input(Guid = "f044029d-013c-4b0c-8cfd-1fbdab07ec3b")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "2e52bd26-e7b7-489d-83e1-9e640ece8ee4", MappedType = typeof(GeometrySelectionWriter.Domains))]
    public readonly InputSlot<int> Domain = new();

    [Input(Guid = "7274a6de-c8c2-4794-9c5e-6b50a320698a", MappedType = typeof(Shapes))]
    public readonly InputSlot<int> Shape = new();

    [Input(Guid = "c28954e2-a652-4174-b5d5-d400cc685603")]
    public readonly InputSlot<Vector3> Center = new();

    [Input(Guid = "3eec455f-66a8-4057-a189-710acb359427")]
    public readonly InputSlot<Vector3> Size = new();

    [Input(Guid = "2a2ee375-408d-43f6-8409-99c8647f29af")]
    public readonly InputSlot<float> UniformScale = new();

    [Input(Guid = "bc372762-3423-46d4-a5da-7a81060cf1b2")]
    public readonly InputSlot<Vector3> Rotation = new();

    [Input(Guid = "ee57819c-6e40-4cb1-9370-fca5744325a6")]
    public readonly InputSlot<float> FallOff = new();

    [Input(Guid = "2ad3f954-c434-49f5-aa56-83764f2b7fc1")]
    public readonly InputSlot<Vector2> GainAndBias = new();

    [Input(Guid = "9e811d9c-b622-451e-9abe-c0aed07bc72b")]
    public readonly InputSlot<float> Scatter = new();

    [Input(Guid = "c8398d71-8a10-4936-8f92-2c36cab8e162")]
    public readonly InputSlot<int> Seed = new();

    [Input(Guid = "c9b64234-aaf2-4255-8707-3ff2982e747c", MappedType = typeof(GeometrySelectionWriter.Combinations))]
    public readonly InputSlot<int> Combine = new();

    [Input(Guid = "8d09ae28-d709-463c-bdf3-b3c25d07448b")]
    public readonly InputSlot<bool> Invert = new();

    [Input(Guid = "5f8a754b-a603-438c-837e-862f1075b200")]
    public readonly InputSlot<string> SetAttribute = new();
}
