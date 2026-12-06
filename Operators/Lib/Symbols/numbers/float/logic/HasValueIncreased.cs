using T3.Core.Animation;

namespace Lib.numbers.@float.logic;

[Guid("c513c58d-e45c-408d-a0b8-250c9af31545")]
internal sealed class HasValueIncreased : Instance<HasValueIncreased>
{
    [Output(Guid = "598E38D5-2347-4B93-A7A4-A23190D95DCD")]
    public readonly Slot<bool> HasIncreased = new();
        

    public HasValueIncreased()
    {
        HasIncreased.UpdateAction += Update;
    }

    private void Update(EvaluationContext context)
    {
        // Only once per frame: a second run would compare against the value just stored.
        // Counting frames instead of comparing time keeps detecting changes while playback is paused.
        if (Playback.FrameCount == _lastEvalFrame)
            return;

        _lastEvalFrame = Playback.FrameCount;

        var v = Value.GetValue(context);
        var increase = v > _lastValue + Threshold.GetValue(context);
        var hasIncreased = increase; 
        HasIncreased.Value = hasIncreased;
            
        _lastValue = v;

        // A hit only lasts one frame: stay dirty until the next update has reset it.
        var trigger = hasIncreased ? DirtyFlagTrigger.Animated : DirtyFlagTrigger.None;
        HasIncreased.DirtyFlag.Trigger = trigger;
            
    }

    private float _lastValue;
    private int _lastEvalFrame = -1;
        
    [Input(Guid = "ed88c6c7-1ea2-4593-9589-ec670afb4654")]
    public readonly InputSlot<float> Value = new();
        
    [Input(Guid = "2E43732B-48C4-4EE4-BF92-AF5FAB5B0597")]
    public readonly InputSlot<float> Threshold = new();

}