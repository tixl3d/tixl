using T3.Core.Operator;
using Xunit;

namespace Core.Tests.Operator;

public sealed class MultiInputIndexTests
{
    [Fact]
    public void DisconnectingRepeatedSourceLeavesOtherSourcesInPlace()
    {
        using var symbol = new Symbol(typeof(object), Guid.NewGuid(), null);
        var target = Guid.NewGuid();
        var slot = Guid.NewGuid();
        var first = new Symbol.Connection(Guid.NewGuid(), Guid.NewGuid(), target, slot);
        var middle = new Symbol.Connection(Guid.NewGuid(), Guid.NewGuid(), target, slot);
        var last = first.Clone();
        var unrelated = new Symbol.Connection(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), slot);
        symbol.Connections.AddRange([first, unrelated, middle, last]);

        Assert.True(symbol.TryGetMultiInputIndexFor(first, out var firstIndex));
        Assert.True(symbol.TryGetMultiInputIndexFor(last, out var lastIndex));
        symbol.RemoveConnection(last, lastIndex);
        symbol.RemoveConnection(first, firstIndex);

        Assert.Equal([unrelated, middle], symbol.Connections);
    }

    [Fact]
    public void DetachedConnectionDoesNotMatchAnIdenticalWire()
    {
        using var symbol = new Symbol(typeof(object), Guid.NewGuid(), null);
        var wire = new Symbol.Connection(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        symbol.Connections.Add(wire);

        Assert.False(symbol.TryGetMultiInputIndexFor(wire.Clone(), out _));
    }
}
