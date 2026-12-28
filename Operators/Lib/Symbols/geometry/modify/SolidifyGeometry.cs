#nullable enable
using System.Threading;
using Lib.Utils;
using Lib.Utils.Solids;
using T3.Core.Utils;

namespace Lib.geometry.modify;

/// <summary>
/// Merges overlapping parts of a geometry into one closed surface without anything inside.
/// </summary>
[Guid("4892f539-1f7f-4f2d-ac0d-72b07d18bbb6")]
[ExportDependencies("ManifoldSharp.dll", "Clipper2Lib.dll", "CDT.Core.dll")]
internal sealed class SolidifyGeometry : Instance<SolidifyGeometry>, IStatusProvider, IProgressProvider
{
    [Output(Guid = "c10171f8-7774-4a0c-a612-6903324f3324")]
    public readonly Slot<Geometry> Result = new();

    /// <summary>True for one evaluation after Result received a new geometry, e.g. when an async computation finished.</summary>
    [Output(Guid = "6f378786-a4c3-49f2-8c55-860f51a642eb")]
    public readonly Slot<bool> HasChanged = new();

    public SolidifyGeometry()
    {
        Result.UpdateAction = Update;
        HasChanged.UpdateAction = context => _resultChange.Update(context, Result, HasChanged);
    }

    private void Update(EvaluationContext context)
    {
        var original = Geometry.GetValue(context);
        var isAsync = Async.GetValue(context);
        var source = original != null ? _polygons.GetPolygons(original) : null;
        if (source == null || source.PrimitiveCount == 0)
        {
            _asyncComputation.WaitForPending(Result);
            _statusMessage = string.Empty;
            Result.Value = original!;
            _resultChange.Mark();
            return;
        }

        if (isAsync)
        {
            // Keyed on the input: its polygons are a new object every time if it has curves
            var result = _asyncComputation.Update(context, Result, HashCode.Combine(original!.GetHashCode(), original.Version),
                                                  token => Compute(new Geometry(), source, token) ?? source);
            Result.Value = result != null ? _curves.Combine(result, original)! : original!;
            if (_asyncComputation.HasNewResult)
                _resultChange.Mark();

            return;
        }

        _asyncComputation.WaitForPending(Result);
        var merged = Compute(_output, source, CancellationToken.None);
        Result.Value = merged != null ? _curves.Combine(merged, original)! : original!;
        _resultChange.Mark();
    }

    private Geometry? Compute(Geometry target, Geometry source, CancellationToken token)
    {
        var hasResult = _boolean.Build(target, [source], SolidOperations.Union, string.Empty, _asyncComputation.ReportProgress, token);
        _statusMessage = _boolean.StatusMessage;
        return hasResult ? target : null;
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return _statusMessage.Length > 0 ? IStatusProvider.StatusLevel.Warning : IStatusProvider.StatusLevel.Success;
    }

    public string GetStatusMessage() => _statusMessage;

    public bool TryGetProgress(out float progress) => _asyncComputation.TryGetUiProgress(out progress);

    private readonly GeometryPolygonFilter _polygons = new();
    private readonly GeometryCurvePassThrough _curves = new();
    private readonly GeometryBoolean _boolean = new();
    private readonly Geometry _output = new();
    private readonly AsyncComputation<Geometry> _asyncComputation = new();
    private readonly ResultChangePulse _resultChange = new();
    private volatile string _statusMessage = string.Empty;

    [Input(Guid = "7b4993e3-b906-4d2a-9a4b-74245cb4b9cd")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "4dc0c535-0fe0-48ef-9cc6-a0163a56f5b8")]
    public readonly InputSlot<bool> Async = new();
}
