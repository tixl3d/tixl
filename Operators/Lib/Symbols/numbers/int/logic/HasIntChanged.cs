using T3.Core.Animation;

namespace Lib.numbers.@int.logic;

[Guid("62f7408a-a34a-459a-bd7d-bb349196df9b")]
internal sealed class HasIntChanged : Instance<HasIntChanged>
{
    [Output(Guid = "d8ce2d08-4fd3-4a56-92c3-469d661dab8b")]
    public readonly Slot<bool> HasChanged = new();
        

    public HasIntChanged()
    {
        HasChanged.UpdateAction += Update;
    }

    private void Update(EvaluationContext context)
    {
        // Motion blur subframes and further cube faces repeat this frame: keep the first pass's result.
        if (context.RenderPass.IsRepeatOfFrame)
            return;

        // Only once per frame: a second run would compare against the value just stored.
        // Counting frames instead of comparing time keeps detecting changes while playback is paused.
        if (Playback.FrameCount == _lastEvalFrame)
            return;

        _lastEvalFrame = Playback.FrameCount;
        
        var v = Value.GetValue(context);
        var result = false;
            
        switch ((Modes)ReturnTrueIf.GetValue(context))
        {
            case Modes.Increased:
                result = v > _lastValue;
                break;
                    
            case Modes.Decreased:
                result = v < _lastValue;
                break;
                    
            case Modes.Changed:
                result = v != _lastValue;
                break;
        }
        HasChanged.Value = result;
        _lastValue = v;

        // A hit only lasts one frame: stay dirty until the next update has reset it.
        var trigger = result ? DirtyFlagTrigger.Animated : DirtyFlagTrigger.None;
        HasChanged.DirtyFlag.Trigger = trigger;
    }

    private enum Modes
    {
        Never,
        Increased,
        Decreased,
        Changed
    }

    private int _lastValue;
    private int _lastEvalFrame = -1;
        
    [Input(Guid = "A1462674-13D2-4380-8A93-11D0A23DA5AC")]
    public readonly InputSlot<int> Value = new();
        
    [Input(Guid = "B68B0839-156E-4F31-916D-13D066C13831", MappedType = typeof(Modes))]
    public readonly InputSlot<int> ReturnTrueIf = new();

}