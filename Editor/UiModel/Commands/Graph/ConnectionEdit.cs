#nullable enable
using System;
using T3.Core.Operator;

namespace T3.Editor.UiModel.Commands.Graph;

/// <summary>Tracks one wire through removal and reinsertion, even when other rows move.</summary>
internal sealed class ConnectionEdit(Symbol.Connection connection, int? insertionIndex)
{
    public bool TryRemove(Symbol symbol)
    {
        if (_insertionIndex != null)
            return false;

        var index = 0;
        _previous = _next = null;
        foreach (var current in symbol.Connections)
        {
            if (!current.IsTargetOf(connection.TargetParentOrChildId, connection.TargetSlotId))
                continue;

            if (_insertionIndex.HasValue)
            {
                _next = current;
                break;
            }

            // Equal endpoints can belong to another occurrence, even at the original index.
            if (ReferenceEquals(current, connection))
            {
                _insertionIndex = index;
            }
            else
            {
                _previous = current;
                index++;
            }
        }

        if (!_insertionIndex.HasValue)
            return false;

        _wasMultiInput = symbol.IsTargetMultiInput(connection);
        symbol.RemoveConnection(connection, index);
        if (_replaced != null && HasEndpoints(symbol, _replaced))
            symbol.AddConnection(_replaced);
        return true;
    }

    public bool TryAdd(Symbol symbol)
    {
        if (_insertionIndex is not { } index || index < 0 || !HasEndpoints(symbol, connection))
            return false;

        var multi = symbol.IsTargetMultiInput(connection);
        if (_wasMultiInput.HasValue && _wasMultiInput != multi)
            return false;

        var count = 0;
        int? anchoredIndex = null;
        Symbol.Connection? occupant = null;
        foreach (var current in symbol.Connections)
        {
            if (!current.IsTargetOf(connection.TargetParentOrChildId, connection.TargetSlotId))
                continue;
            if (ReferenceEquals(current, connection))
                return false;

            if (ReferenceEquals(current, _next))
            {
                anchoredIndex = count;
            }
            else if (ReferenceEquals(current, _previous))
            {
                anchoredIndex ??= count + 1;
            }

            occupant = current;
            count++;
        }

        if (!_wasMultiInput.HasValue && index > count)
            return false;

        if (!multi)
        {
            // A new connection can replace a single input. Replay must not evict a later edit.
            if (_wasMultiInput.HasValue && !ReferenceEquals(occupant, _replaced))
                return false;
            _replaced = occupant;
        }

        symbol.AddConnection(connection, anchoredIndex ?? Math.Min(index, count));
        _insertionIndex = null;
        return true;
    }

    private static bool HasEndpoints(Symbol symbol, Symbol.Connection wire)
    {
        var sourceExists = wire.IsConnectedToSymbolInput
                               ? symbol.InputDefinitions.Exists(input => input.Id == wire.SourceSlotId)
                               : symbol.Children.TryGetValue(wire.SourceParentOrChildId, out var source) && source.Outputs.ContainsKey(wire.SourceSlotId);
        if (!sourceExists)
            return false;

        return wire.IsConnectedToSymbolOutput
                   ? symbol.OutputDefinitions.Exists(output => output.Id == wire.TargetSlotId)
                   : symbol.Children.TryGetValue(wire.TargetParentOrChildId, out var target) && target.Inputs.ContainsKey(wire.TargetSlotId);
    }

    private int? _insertionIndex = insertionIndex;
    private bool? _wasMultiInput;
    private Symbol.Connection? _previous;
    private Symbol.Connection? _next;
    private Symbol.Connection? _replaced;
}
