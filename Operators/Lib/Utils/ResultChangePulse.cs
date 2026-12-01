using T3.Core.Operator.Slots;

namespace Lib.Utils;

/// <summary>
/// Drives a bool output that is true for one evaluation after an operator published a new result, so graphs
/// can re-trigger emitters or resets once an async computation has finished.
/// </summary>
internal sealed class ResultChangePulse
{
    /// <summary>Call from the result's update whenever it publishes a new value.</summary>
    public void Mark() => _isPending = true;

    /// <summary>Update action body of the pulse output.</summary>
    public void Update<T>(EvaluationContext context, Slot<T> resultSlot, Slot<bool> pulseSlot)
    {
        // Whichever output is pulled first, a result landing in this frame must pulse in this frame.
        resultSlot.Update(context);
        pulseSlot.Value = _isPending;
        _isPending = false;

        // Re-evaluate while a computation is pending, and once after a pulse to reset it.
        var keepDirty = pulseSlot.Value || resultSlot.DirtyFlag.Trigger != DirtyFlagTrigger.None;
        pulseSlot.DirtyFlag.Trigger = keepDirty ? DirtyFlagTrigger.Animated : DirtyFlagTrigger.None;
    }

    private bool _isPending;
}
