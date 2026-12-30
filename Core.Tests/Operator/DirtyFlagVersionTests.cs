using T3.Core.Operator.Slots;
using Xunit;

namespace Core.Tests.Operator;

public class DirtyFlagVersionTests
{
    /// <summary>
    /// A connected input takes over the version of whatever it is connected to. If a newly connected source happens
    /// to carry the version the consumer already cached, the consumer must still pick up the new value.
    /// </summary>
    [Fact]
    public void ReconnectingToSourceWithMatchingVersion_UpdatesConsumer()
    {
        var oldSource = CreateSource(1);
        var newSource = CreateSource(2);

        var compositionInput = new InputSlot<int>();
        var childInput = new InputSlot<int>();
        childInput.AddConnection(compositionInput);
        compositionInput.AddConnection(oldSource);

        Assert.Equal(1, EvaluateFrame(childInput));

        compositionInput.RemoveConnection();
        compositionInput.AddConnection(newSource);

        Assert.Equal(2, EvaluateFrame(childInput));
    }

    [Fact]
    public void RewiringADisabledOutputTakesEffectOnlyWhenEnabled()
    {
        var output = new Slot<int>();
        var consumer = new InputSlot<int>();
        output.AddConnection(CreateSource(7));
        consumer.AddConnection(output);
        Assert.Equal(7, EvaluateFrame(consumer));

        output.IsDisabled = true;
        output.RemoveConnection();
        Assert.Equal(7, EvaluateFrame(consumer));
        output.AddConnection(CreateSource(42));
        Assert.Equal(7, EvaluateFrame(consumer));

        output.IsDisabled = false;
        Assert.Equal(42, EvaluateFrame(consumer));
    }

    [Fact]
    public void RewiringDuringBypassDoesNotCacheTheNewSourceVersion()
    {
        var output = new Slot<int>();
        var consumer = new InputSlot<int>();
        output.AddConnection(CreateSource(1));
        consumer.AddConnection(output);
        Assert.True(output.TrySetBypassToInput(CreateSource(7)));
        Assert.Equal(7, EvaluateFrame(consumer));

        // Read in the same tick as the rewire, before the next upstream walk.
        DirtyFlag.GlobalInvalidationTick++;
        output.RemoveConnection();
        output.AddConnection(CreateSource(42));
        consumer.InvalidateGraph();
        Assert.Equal(7, consumer.GetValue(null!));
        Assert.Equal(7, EvaluateFrame(consumer));

        output.RestoreUpdateAction();
        Assert.Equal(42, EvaluateFrame(consumer));
    }

    [Fact]
    public void NewSlotsStartWithDistinctVersions()
    {
        Assert.NotEqual(new DirtyFlag().SourceVersion, new DirtyFlag().SourceVersion);
    }

    private static InputSlot<int> CreateSource(int value)
    {
        var slot = new InputSlot<int>();
        slot.UpdateAction = _ => slot.Value = value;
        return slot;
    }

    private static int EvaluateFrame(Slot<int> slot)
    {
        DirtyFlag.GlobalInvalidationTick++;
        slot.InvalidateGraph();
        return slot.GetValue(null!);
    }
}
