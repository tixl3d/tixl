using T3.Core.Stats;

namespace Lib.Utils;

internal struct FileLoadStatus
{
    public string FailedPath { get; private set; }
    public readonly string Message => _problem?.Message;
    public readonly IStatusProvider.StatusLevel Level => _problem == null ? IStatusProvider.StatusLevel.Success
        : _problem.Statuses == OperatorDiagnostics.Statuses.HasWarning ? IStatusProvider.StatusLevel.Warning
        : IStatusProvider.StatusLevel.Error;

    public void ReportFailure(Instance owner, string path)
    {
        // A failed decode publishes a new diagnostic. Cache hits and unresolved paths can leave the old one in place.
        if (!OperatorDiagnostics.TryGetOwnProblem(owner, out var current) || (path != FailedPath && ReferenceEquals(current, _problem)))
        {
            owner.LogErrorState(FileResource.TryGetFileResource(path, owner, out _)
                                    ? $"Failed to load file: {path}"
                                    : $"File not found: {path}");
            OperatorDiagnostics.TryGetOwnProblem(owner, out current);
        }

        _problem = current;
        FailedPath = path;
    }

    public void Restore(Instance owner)
    {
        if (_problem == null || (OperatorDiagnostics.TryGetOwnProblem(owner, out var current) && ReferenceEquals(current, _problem)))
            return;

        owner.LogErrorState(_problem.Message);
        OperatorDiagnostics.TryGetOwnProblem(owner, out _problem);
    }

    public void Clear(Instance owner)
    {
        if (FailedPath == null)
            return;

        owner.ClearErrorState();
        this = default;
    }

    private OperatorDiagnostics.StatusUpdate _problem;
}
