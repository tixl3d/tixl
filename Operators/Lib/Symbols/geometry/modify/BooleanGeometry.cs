#nullable enable
using System.Threading;
using Lib.Utils;
using Lib.Utils.Solids;
using T3.Core.Utils;

namespace Lib.geometry.modify;

/// <summary>
/// Combines closed surfaces as solids: joins them, cuts one out of the other or keeps what they share. Faces keep their
/// polygons, attributes, materials and UVs as far as possible.
/// </summary>
[Guid("9c7967f7-9d8f-4e7c-a6ce-b3b52cefe7b1")]
[ExportDependencies("ManifoldSharp.dll", "Clipper2Lib.dll", "CDT.Core.dll")]
internal sealed class BooleanGeometry : Instance<BooleanGeometry>, IStatusProvider, IProgressProvider
{
    [Output(Guid = "0aaf2080-49c0-4d44-bed8-bbf367b8a2fa")]
    public readonly Slot<Geometry> Result = new();

    /// <summary>True for one evaluation after Result received a new geometry, e.g. when an async computation finished.</summary>
    [Output(Guid = "686bf8b2-f140-493f-a21b-5e2c5ab4db86")]
    public readonly Slot<bool> HasChanged = new();

    public BooleanGeometry()
    {
        Result.UpdateAction = Update;
        HasChanged.UpdateAction = context => _resultChange.Update(context, Result, HasChanged);
    }

    private void Update(EvaluationContext context)
    {
        var original = Geometry.GetValue(context);
        var operation = (SolidOperations)Operation.GetValue(context).Clamp(0, (int)SolidOperations.Intersect);
        var cutAttribute = SetCut.GetValue(context)?.Trim() ?? string.Empty;
        var isAsync = Async.GetValue(context);

        var inputsVersion = new HashCode();
        inputsVersion.Add(operation);
        inputsVersion.Add(cutAttribute);
        _sources.Clear();
        AddSource(original, 0, ref inputsVersion);
        var hasGeometry = _sources.Count > 0;
        var others = OtherGeometries.GetCollectedTypedInputs();
        for (var index = 0; index < others.Count; index++)
            AddSource(others[index].GetValue(context), index + 1, ref inputsVersion);

        OtherGeometries.DirtyFlag.Clear();
        if (!hasGeometry || _sources.Count < 2)
        {
            _asyncComputation.WaitForPending(Result);
            _statusMessage = string.Empty;
            Result.Value = original!;
            _resultChange.Mark();
            return;
        }

        if (isAsync)
        {
            // The worker gets its own copy, because the list is filled again on the next update
            var sources = _sources.ToArray();
            var result = _asyncComputation.Update(context, Result, inputsVersion.ToHashCode(),
                                                  token => Compute(new Geometry(), sources, operation, cutAttribute, token) ?? sources[0]);
            Result.Value = result != null ? _curves.Combine(result, original)! : original!;
            if (_asyncComputation.HasNewResult)
                _resultChange.Mark();

            return;
        }

        _asyncComputation.WaitForPending(Result);
        var combined = Compute(_output, _sources, operation, cutAttribute, CancellationToken.None);
        Result.Value = combined != null ? _curves.Combine(combined, original)! : original!;
        _resultChange.Mark();
    }

    private void AddSource(Geometry? geometry, int index, ref HashCode inputsVersion)
    {
        if (geometry == null)
            return;

        // Inputs before this one can be empty
        while (_filters.Count <= index)
            _filters.Add(new GeometryPolygonFilter());

        // Keyed on the input: its polygons are a new object every time if it has curves
        inputsVersion.Add(geometry.GetHashCode());
        inputsVersion.Add(geometry.Version);
        var polygons = _filters[index].GetPolygons(geometry);
        if (polygons.PrimitiveCount > 0)
            _sources.Add(polygons);
    }

    private Geometry? Compute(Geometry target, IReadOnlyList<Geometry> sources, SolidOperations operation, string cutAttribute, CancellationToken token)
    {
        var hasResult = _boolean.Build(target, sources, operation, cutAttribute, _asyncComputation.ReportProgress, token);
        _statusMessage = _boolean.StatusMessage;
        return hasResult ? target : null;
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return _statusMessage.Length > 0 ? IStatusProvider.StatusLevel.Warning : IStatusProvider.StatusLevel.Success;
    }

    public string GetStatusMessage() => _statusMessage;

    public bool TryGetProgress(out float progress) => _asyncComputation.TryGetUiProgress(out progress);

    private readonly List<Geometry> _sources = [];
    private readonly List<GeometryPolygonFilter> _filters = [];
    private readonly GeometryCurvePassThrough _curves = new();
    private readonly GeometryBoolean _boolean = new();
    private readonly Geometry _output = new();
    private readonly AsyncComputation<Geometry> _asyncComputation = new();
    private readonly ResultChangePulse _resultChange = new();
    private volatile string _statusMessage = string.Empty;

    [Input(Guid = "f36d3242-d7fd-4779-b5f3-1ac0aa60d3f6")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "bdee449e-e570-4cb9-b22b-02aa783c5170")]
    public readonly MultiInputSlot<Geometry> OtherGeometries = new();

    [Input(Guid = "b500d545-10bc-4db6-a8e3-a2385bc1a636", MappedType = typeof(SolidOperations))]
    public readonly InputSlot<int> Operation = new();

    [Input(Guid = "2d8e0c3e-589f-4029-9b8a-dd642fed2022")]
    public readonly InputSlot<bool> Async = new();

    [Input(Guid = "baa254a4-0e36-42ff-be18-941fcabd47d8")]
    public readonly InputSlot<string> SetCut = new();
}
