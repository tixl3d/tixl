using T3.Core.Operator;
using T3.Core.Operator.Slots;
using T3.Editor.UiModel.Commands.Graph;
using Xunit;

namespace Core.Tests.Operator;

public sealed class ConnectionEditTests
{
    [Fact]
    public void UndoAddFollowsTheExactOccurrenceAfterRowsShift()
    {
        using var graph = CreateGraph(out var a, out var b);
        var repeat = a.Clone();
        graph.Connections.AddRange([a, b]);
        var add = new ConnectionEdit(repeat, 2);
        add.TryAdd(graph);
        graph.AddConnection(b.Clone(), 0);

        add.TryRemove(graph);
        Assert.Equal([b, a, b], graph.Connections);
        Assert.Same(a, graph.Connections[1]);

        graph.RemoveConnection(b, 0);
        add.TryAdd(graph);
        Assert.Equal([a, b, repeat], graph.Connections);
        Assert.Same(repeat, graph.Connections[2]);
    }

    [Fact]
    public void UndoDeleteFollowsSurvivingNeighborAndRedoIgnoresEqualReplacement()
    {
        using var graph = CreateGraph(out var a, out var b);
        var repeat = a.Clone();
        graph.Connections.AddRange([a, b, repeat]);
        var delete = new ConnectionEdit(b, null);
        delete.TryRemove(graph);
        graph.RemoveConnection(a, 0);
        delete.TryAdd(graph);
        Assert.Equal([b, repeat], graph.Connections);

        var replacement = b.Clone();
        graph.Connections[0] = replacement;
        delete.TryRemove(graph);
        delete.TryAdd(graph);
        Assert.Same(replacement, graph.Connections[0]);
        Assert.Equal([replacement, repeat], graph.Connections);
    }

    [Fact]
    public void UndoAddRestoresASingleInputWithoutOverwritingLaterEdits()
    {
        using var graph = CreateGraph(out var a, out var b, multi: false);
        graph.AddConnection(a);
        var add = new ConnectionEdit(b, 0);
        add.TryAdd(graph);
        Assert.Same(b, Assert.Single(graph.Connections));
        add.TryRemove(graph);
        Assert.Same(a, Assert.Single(graph.Connections));

        var replacement = a.Clone();
        graph.AddConnection(replacement);
        add.TryAdd(graph);
        Assert.Same(replacement, Assert.Single(graph.Connections));
    }

    [Fact]
    public void UndoDeleteDoesNotDisplaceANewSingleInputOrRestoreARemovedSlot()
    {
        using var graph = CreateGraph(out var a, out var b, multi: false);
        graph.AddConnection(a);
        var delete = new ConnectionEdit(a, null);
        delete.TryRemove(graph);
        graph.AddConnection(b);
        delete.TryAdd(graph);
        Assert.Same(b, Assert.Single(graph.Connections));

        graph.RemoveConnection(b);
        graph.InputDefinitions.Clear();
        delete.TryAdd(graph);
        Assert.Empty(graph.Connections);
    }

    private static Symbol CreateGraph(out Symbol.Connection a, out Symbol.Connection b, bool multi = true)
    {
        var graph = new Symbol(typeof(object), Guid.NewGuid(), null);
        var target = new Symbol(typeof(object), Guid.NewGuid(), null);
        var slot = Guid.NewGuid();
        target.InputDefinitions.Add(new Symbol.InputDefinition { Id = slot, IsMultiInput = multi, DefaultValue = new InputValue<float>() });
        var child = new Symbol.Child(target, Guid.NewGuid(), graph, null, false, new object());
        // Register both ends without loading an operator package.
        ((IDictionary<Guid, Symbol.Child>)graph.Children).Add(child.Id, child);
        ((IDictionary<Guid, Symbol.Child>)target.ChildrenCreatedFromMe).Add(child.Id, child);
        a = new Symbol.Connection(Guid.Empty, Guid.NewGuid(), child.Id, slot);
        b = new Symbol.Connection(Guid.Empty, Guid.NewGuid(), child.Id, slot);
        graph.InputDefinitions.Add(new Symbol.InputDefinition { Id = a.SourceSlotId, DefaultValue = new InputValue<float>() });
        graph.InputDefinitions.Add(new Symbol.InputDefinition { Id = b.SourceSlotId, DefaultValue = new InputValue<float>() });
        return graph;
    }
}
