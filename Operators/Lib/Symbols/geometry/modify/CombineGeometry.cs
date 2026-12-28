#nullable enable
using Lib.Utils;

namespace Lib.geometry.modify;

/// <summary>
/// Appends any number of geometries into one, keeping their points, primitives and point, vertex, primitive and part
/// attributes. Each input keeps its parts; an input without parts becomes one part. Inputs without an attribute get a
/// neutral value: white, no material, scale 1, their face normals or point orientations, otherwise zero. Edge attributes are dropped, since
/// edges are rebuilt from the combined topology.
/// </summary>
[Guid("1e43e19f-8fcd-40e7-8e02-928dd1d0df73")]
internal sealed class CombineGeometry : Instance<CombineGeometry>
{
    [Output(Guid = "b8b6b0ff-7d5c-4daa-ba8e-8642e000b882")]
    public readonly Slot<Geometry?> Result = new();

    public CombineGeometry()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        _sources.Clear();
        var inputs = Geometries.GetCollectedTypedInputs();
        for (var index = 0; index < inputs.Count; index++)
        {
            var geometry = inputs[index].GetValue(context);
            if (geometry != null && geometry.PointCount > 0)
                _sources.Add(geometry);
        }

        Geometries.DirtyFlag.Clear();

        Result.Value = _sources.Count == 0 ? null : _combiner.Combine(_sources);
    }

    private readonly List<Geometry> _sources = [];
    private readonly GeometryCombiner _combiner = new();

    [Input(Guid = "c0340fa2-bf70-4cd2-9779-32db528c6ef3")]
    public readonly MultiInputSlot<Geometry> Geometries = new();
}
