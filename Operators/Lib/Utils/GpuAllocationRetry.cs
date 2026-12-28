using System;
using T3.Core.Animation;
using T3.Core.Operator.Slots;

namespace Lib.Utils;

/// <summary>
/// Lets an operator recreate textures that found no GPU memory. While a failure is pending, its outputs update every
/// frame, because freed memory does not invalidate anything in the graph.
/// </summary>
internal sealed class GpuAllocationRetry(params ISlot[] outputs)
{
    public bool IsPending { get; private set; }

    /// <summary>Call whenever an update ends without all of its textures; repeated calls don't postpone the retry.</summary>
    public void ReportFailure()
    {
        if (IsPending)
            return;

        IsPending = true;
        _delaySec = MinDelaySec;
        _nextAttemptTime = Playback.RunTimeInSecs + _delaySec;
        for (var index = 0; index < outputs.Length; index++)
        {
            _originalTriggers[index] = outputs[index].DirtyFlag.Trigger;
            outputs[index].DirtyFlag.Trigger = DirtyFlagTrigger.Animated;
        }
    }

    /// <summary>Call when all textures exist or are no longer wanted.</summary>
    public void Reset()
    {
        if (!IsPending)
            return;

        IsPending = false;
        for (var index = 0; index < outputs.Length; index++)
        {
            outputs[index].DirtyFlag.Trigger = _originalTriggers[index];
        }
    }

    /// <summary>
    /// True if the caller should try again now. Every failed attempt logs an error, so attempts wait until the
    /// missing bytes fit into the budget and become rarer when they still fail.
    /// </summary>
    public bool TryBeginAttempt(long missingBytes)
    {
        var now = Playback.RunTimeInSecs;
        if (!IsPending || now < _nextAttemptTime)
            return false;

        if (!GpuTextureMemory.HasRoomFor(missingBytes))
        {
            _nextAttemptTime = now + MinDelaySec;
            return false;
        }

        _delaySec = Math.Min(_delaySec * 2, MaxDelaySec);
        _nextAttemptTime = now + _delaySec;
        return true;
    }

    private const double MinDelaySec = 1;
    private const double MaxDelaySec = 10;

    private readonly DirtyFlagTrigger[] _originalTriggers = new DirtyFlagTrigger[outputs.Length];
    private double _delaySec;
    private double _nextAttemptTime;
}
