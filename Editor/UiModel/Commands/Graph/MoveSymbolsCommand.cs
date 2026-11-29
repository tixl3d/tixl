#nullable enable
using T3.Core.SystemUi;

namespace T3.Editor.UiModel.Commands.Graph;

/// <summary>
/// Moves operators to other namespaces or another project as one undo step. Undo moves them back the same way,
/// helper code included.
/// </summary>
internal sealed class MoveSymbolsCommand : ICommand
{
    /** An operator and the namespaces it moves between. */
    internal readonly record struct Move(Guid SymbolId, string OldNamespace, string NewNamespace);

    public string Name => "Move Operators";
    public bool IsUndoable => true;

    /// <summary>
    /// Moves the operators and records the move for undo only if it succeeded; a refused or failed move changes
    /// nothing and leaves the undo stack as it was.
    /// </summary>
    public static bool TryMoveAndRecord(EditableSymbolProject source, EditableSymbolProject target, IReadOnlyList<Move> moves, out string reason)
    {
        if (!TryMove(source.Id, target.Id, moves, toNewNamespaces: true, out reason))
            return false;

        UndoRedoStack.Add(new MoveSymbolsCommand(source.Id, target.Id, moves));
        return true;
    }

    public void Do()
    {
        if (!TryMove(_sourceProjectId, _targetProjectId, _moves, toNewNamespaces: true, out var reason))
            BlockingWindow.Instance.ShowMessageBox(reason, "Could not move operators");
    }

    public void Undo()
    {
        if (!TryMove(_targetProjectId, _sourceProjectId, _moves, toNewNamespaces: false, out var reason))
            BlockingWindow.Instance.ShowMessageBox(reason, "Could not move operators back");
    }

    private MoveSymbolsCommand(Guid sourceProjectId, Guid targetProjectId, IReadOnlyList<Move> moves)
    {
        _sourceProjectId = sourceProjectId;
        _targetProjectId = targetProjectId;
        _moves = moves;
    }

    private static bool TryMove(Guid fromProjectId, Guid toProjectId, IReadOnlyList<Move> moves, bool toNewNamespaces, out string reason)
    {
        if (!TryGetProject(fromProjectId, out var from) || !TryGetProject(toProjectId, out var to))
        {
            reason = "One of the projects is no longer loaded.";
            return false;
        }

        var symbolMoves = new List<EditableSymbolProject.SymbolMove>(moves.Count);
        foreach (var move in moves)
            symbolMoves.Add(new EditableSymbolProject.SymbolMove(move.SymbolId, toNewNamespaces ? move.NewNamespace : move.OldNamespace));

        return from.TryMoveSymbols(symbolMoves, to, out reason);
    }

    private static bool TryGetProject(Guid projectId, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out EditableSymbolProject? project)
    {
        foreach (var candidate in EditableSymbolProject.AllProjects)
        {
            if (candidate.Id != projectId)
                continue;

            project = candidate;
            return true;
        }

        project = null;
        return false;
    }

    private readonly Guid _sourceProjectId;
    private readonly Guid _targetProjectId;
    private readonly IReadOnlyList<Move> _moves;
}
