#nullable enable
using T3.Core.Operator;

namespace T3.Editor.UiModel.Commands.Graph;

internal sealed class AddConnectionCommand(Symbol compositionSymbol, Symbol.Connection connection, int multiInputIndex)
    : ConnectionCommand(compositionSymbol.Id, new ConnectionEdit(connection, multiInputIndex))
{
    public override string Name => "Add Connection";
    public override void Do() => Add();
    public override void Undo() => Remove();
}

internal sealed class DeleteConnectionCommand(Symbol compositionSymbol, Symbol.Connection connection)
    : ConnectionCommand(compositionSymbol.Id, new ConnectionEdit(connection, null))
{
    public override string Name => "Delete Connection";
    public override void Do() => Remove();
    public override void Undo() => Add();
}

internal abstract class ConnectionCommand(Guid symbolId, ConnectionEdit edit) : ICommand
{
    public abstract string Name { get; }
    public bool IsUndoable => true;
    public abstract void Do();
    public abstract void Undo();

    protected void Add()
    {
        if (Resolve() is { } ui && edit.TryAdd(ui.Symbol))
            ui.FlagAsModified();
    }

    protected void Remove()
    {
        if (Resolve() is { } ui && edit.TryRemove(ui.Symbol))
            ui.FlagAsModified();
    }

    private SymbolUi? Resolve()
    {
        if (SymbolUiRegistry.TryGetSymbolUi(symbolId, out var ui))
            return ui;

        Log.Warning($"Can't edit connection - symbol {symbolId} is no longer available.");
        return null;
    }
}