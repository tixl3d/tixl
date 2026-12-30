#nullable enable
using System;
using System.Linq;
using System.Runtime.CompilerServices;
using T3.Core.DataTypes;
using T3.Core.Logging;
using T3.Core.Operator.Interfaces;
using T3.Core.Stats;
using T3.Core.Utils;
// ReSharper disable FieldCanBeMadeReadOnly.Local
// ReSharper disable InconsistentNaming

// ReSharper disable ConvertToAutoPropertyWhenPossible
// ReSharper disable ForCanBeConvertedToForeach
// ReSharper disable InlineTemporaryVariable

namespace T3.Core.Operator.Slots;

/// <summary>Lets <see cref="CachedGizmos"/> walk upstream without knowing the slots' generic types.</summary>
internal interface ICachedGizmoSlot
{
    void ReportCachedGizmos(EvaluationContext context);
}

/// <summary>
/// Lets instantiation code hand a child's <see cref="Animation.TimeClip"/> to its non-clip output
/// slots without knowing the slot's generic type. See <see cref="TimeClipSlot{T}"/>.
/// </summary>
internal interface ITimeClipRemapTarget
{
    void SetTimeClipForOutputRemap(Animation.TimeClip timeClip);
}

public class Slot<T> : ISlot, ITimeClipRemapTarget, ICachedGizmoSlot
{
    public Guid Id;
    private readonly Type _valueType;
    Type ISlot.ValueType => _valueType;
    
    public Instance Parent
    {
        get => _parent;
        set
        {
            _parent = value;
            _parentIsICompoundWithUpdate = _parent is ICompoundWithUpdate;
        }
    }

    public DirtyFlag DirtyFlag => _dirtyFlag;
    // ReSharper disable once FieldCanBeMadeReadOnly.Local
    private protected DirtyFlag _dirtyFlag = new();
        
    public T Value;

    protected bool _isDisabled;

    protected virtual void SetDisabled(bool shouldBeDisabled)
    {
        if (shouldBeDisabled == _isDisabled)
            return;

        if (shouldBeDisabled)
        {
            if (_keepOriginalUpdateAction != null)
            {
                Log.Warning("Is already bypassed or disabled");
                return;
            }
                
            _keepOriginalUpdateAction = UpdateAction;
            _keepDirtyFlagTrigger = _dirtyFlag.Trigger;
            UpdateAction = EmptyAction;
            _dirtyFlag.Invalidate();
        }
        else
        {
            RestoreUpdateAction();
        }

        _isDisabled = shouldBeDisabled;
    }

    internal bool TryGetAsMultiInputTyped(out MultiInputSlot<T> multiInput)
    {
        multiInput = _thisAsMultiInputSlot;
        return _isMultiInput;
    }

    internal virtual bool TrySetBypassToInput(Slot<T> targetSlot)
    {
        if (_keepOriginalUpdateAction != null)
        {
            //Log.Warning("Already disabled or bypassed");
            return false;
        }

        _keepOriginalUpdateAction = UnwrappedUpdateAction;
        _keepDirtyFlagTrigger = _dirtyFlag.Trigger;
        StashValueForBypass();
        UpdateAction = ByPassUpdate;
        // Force: a UI toggle lands after this frame's invalidation pass already visited the slot, and the
        // per-tick de-duplication would drop a plain Invalidate - the op would keep its stale value until
        // something else dirtied it.
        _dirtyFlag.ForceInvalidate();
        _targetInputForBypass = targetSlot;
        return true;
    }

    /// <summary>
    /// Remembers the slot's own value before <see cref="ByPassUpdate"/> replaces it with the upstream one.
    /// Most slots recompute their value from the restored update action and never need this — but a slot whose
    /// value is a constant object assigned once in the operator's constructor (the graph-node types) has
    /// nothing to recompute it from, so without the stash un-bypassing would leave it pointing at its upstream
    /// neighbour forever, silently detaching the operator from its own node.
    /// </summary>
    protected void StashValueForBypass()
    {
        _valueBeforeBypass = Value;
        _hasValueBeforeBypass = true;
    }

    private T _valueBeforeBypass = default!;
    private bool _hasValueBeforeBypass;

    internal void OverrideWithAnimationAction(Action<EvaluationContext> newAction)
    {
        // Animation actions are updated regardless if operator was already animated
        if (_keepOriginalUpdateAction == null)
        {
            _keepOriginalUpdateAction = UpdateAction;
            _keepDirtyFlagTrigger = _dirtyFlag.Trigger;
        }

        UpdateAction = newAction;
        _dirtyFlag.Invalidate();
    }
        
    public virtual void RestoreUpdateAction()
    {
        // Symmetric to the stash in TrySetBypassToInput — see StashValueForBypass for why the value has to be
        // put back rather than left to the update action to recompute.
        if (_hasValueBeforeBypass)
        {
            Value = _valueBeforeBypass;
            _valueBeforeBypass = default!;
            _hasValueBeforeBypass = false;
        }

        _targetInputForBypass = null;

        UpdateAction = _keepOriginalUpdateAction;
        if (_keepOriginalUpdateAction != null)
            _dirtyFlag.Trigger = _keepDirtyFlagTrigger;
        _keepOriginalUpdateAction = null;

        // A restored constant needs to invalidate consumers even without an update action.
        _dirtyFlag.ForceInvalidate();
    }

    public bool IsDisabled 
    {
        get => _isDisabled;
        set => SetDisabled(value);
    }

    // ReSharper disable once StaticMemberInGenericType
    protected static readonly Action<EvaluationContext> EmptyAction = _ => { };

    public Slot()
    {
        Value = default!;  // tells the compiler it's intentionally initialized
        
        // UpdateAction = Update;
        _valueType = typeof(T);
        _valueIsCommand = _valueType == typeof(Command);
            
        if (this is IInputSlot)
        {
            _isInputSlot = true;
        }
    }

    public Slot(T defaultValue) : this()
    {
        Value = defaultValue;
    }
        
    // dummy constructor to initialize input slot values
    // ReSharper disable once UnusedParameter.Local
    protected Slot(bool _) : this()
    {
        _isInputSlot = true;
        if (this is MultiInputSlot<T> multiInputSlot)
        {
            _isMultiInput = true;
            _thisAsMultiInputSlot = multiInputSlot;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Update(EvaluationContext context)
    {
        if (_dirtyFlag.IsDirty || _valueIsCommand)
        {
            OpUpdateCounter.CountUp();
            _effectiveUpdateAction?.Invoke(context);
            _dirtyFlag.Clear();
            _dirtyFlag.SetUpdated();
        }
        else if (_dirtyFlag.LeadsToGizmo && CachedGizmos.IsActive && context.ShowGizmos != GizmoVisibility.Off)
        {
            ReportCachedGizmos(context);
        }
    }

    private void ReportCachedGizmos(EvaluationContext context)
    {
        if (!_dirtyFlag.LeadsToGizmo || _dirtyFlag.LastGizmoReportView == CachedGizmos.ViewIndex)
            return;

        // A dirty slot was not read when the cached value was computed, e.g. the unused branch of a switch.
        // Commands are evaluated on every read, with a context that isn't known here.
        if (_valueIsCommand || _dirtyFlag.IsDirty)
            return;

        _dirtyFlag.LastGizmoReportView = CachedGizmos.ViewIndex;

        if (IsGizmoOutput)
            CachedGizmos.ShowGizmo?.Invoke(_parent, context);

        if (_targetInputForBypass != null)
        {
            ((ICachedGizmoSlot)_targetInputForBypass).ReportCachedGizmos(context);
            return;
        }

        if (_isMultiInput)
        {
            var collectedInputs = _thisAsMultiInputSlot.CollectedInputs;
            var limitToIndices = _thisAsMultiInputSlot.LimitMultiInputInvalidationToIndices;
            var count = limitToIndices?.Length ?? collectedInputs.Count;
            for (var i = 0; i < count; i++)
            {
                var index = limitToIndices?[i] ?? i;
                if (index < collectedInputs.Count)
                    collectedInputs[index].ReportCachedGizmos(context);
            }

            return;
        }

        if (InputConnections.Length > 0)
        {
            InputConnections[0].ReportCachedGizmos(context);
            return;
        }

        if (_isInputSlot)
            return;

        var parentInputs = _parent.Inputs;
        for (var i = 0; i < parentInputs.Count; i++)
        {
            (parentInputs[i] as ICachedGizmoSlot)?.ReportCachedGizmos(context);
        }
    }

    void ICachedGizmoSlot.ReportCachedGizmos(EvaluationContext context) => ReportCachedGizmos(context);

    private bool IsGizmoOutput => !_isInputSlot && !_isDisabled && _targetInputForBypass == null
                                  && _parent is ITransformable { TransformCallback: not null };

    private protected virtual bool ReadsInputs => true;

    /// <summary>
    /// Passes the mark of the slots that were just walked on to this one. An output that evaluates a marked command
    /// also gets a new version, because only updating it shows the gizmo.
    /// </summary>
    private int UpdateLeadsToGizmo(int version)
    {
        var leadsToGizmo = false;
        var evaluatesCommandWithGizmo = false;

        if (_targetInputForBypass != null)
        {
            leadsToGizmo = _targetInputForBypass._dirtyFlag.LeadsToGizmo;
        }
        else if (!_isDisabled && ReadsInputs)
        {
            leadsToGizmo = IsGizmoOutput;

            if (_isMultiInput)
            {
                var collectedInputs = _thisAsMultiInputSlot.CollectedInputs;
                var limitToIndices = _thisAsMultiInputSlot.LimitMultiInputInvalidationToIndices;
                var count = limitToIndices?.Length ?? collectedInputs.Count;
                for (var i = 0; i < count; i++)
                {
                    var index = limitToIndices?[i] ?? i;
                    if (index < collectedInputs.Count)
                        leadsToGizmo |= collectedInputs[index]._dirtyFlag.LeadsToGizmo;
                }
            }
            else if (InputConnections.Length > 0)
            {
                leadsToGizmo |= InputConnections[0]._dirtyFlag.LeadsToGizmo;
            }
            else if (!_isInputSlot)
            {
                var parentInputs = _parent.Inputs;
                for (var i = 0; i < parentInputs.Count; i++)
                {
                    var input = parentInputs[i];
                    if (!input.DirtyFlag.LeadsToGizmo)
                        continue;

                    leadsToGizmo = true;
                    evaluatesCommandWithGizmo |= !_valueIsCommand && input.ValueType == typeof(Command);
                }
            }
        }

        _dirtyFlag.LeadsToGizmo = leadsToGizmo;

        // Loops walk their subgraph repeatedly within a view
        if (!evaluatesCommandWithGizmo || _dirtyFlag.LastGizmoUpdateView == CachedGizmos.ViewIndex)
            return version;

        _dirtyFlag.LastGizmoUpdateView = CachedGizmos.ViewIndex;
        _dirtyFlag.ForceInvalidate();
        return _dirtyFlag.SourceVersion;
    }

    void ITimeClipRemapTarget.SetTimeClipForOutputRemap(Animation.TimeClip timeClip)
    {
        _timeClipForOutputRemap = timeClip;
        RebuildEffectiveUpdateAction();
    }

    /// <summary>
    /// A time clip remaps time for the whole operator, so sibling outputs of a <see cref="TimeClipSlot{T}"/>
    /// get the same source-time remap — but without the out-of-range gate, so consumers can pre-roll
    /// content slightly outside the clip (e.g. warming a video decoder before the cut).
    /// The wrap is baked into <see cref="_effectiveUpdateAction"/> here, at assignment time, so
    /// <see cref="Update"/> stays a single delegate invocation for every slot.
    /// </summary>
    private void RebuildEffectiveUpdateAction()
    {
        var action = _updateAction;
        if (_timeClipForOutputRemap == null || action == null)
        {
            _effectiveUpdateAction = action;
            return;
        }

        var timeClip = _timeClipForOutputRemap;
        _effectiveUpdateAction = context =>
                                 {
                                     var prevTime = context.LocalTime;
                                     var prevFxTime = context.LocalFxTime;
                                     context.LocalTime = timeClip.MapTimelineToSource(prevTime);
                                     context.LocalFxTime = timeClip.MapTimelineToSource(prevFxTime);

                                     action(context);

                                     context.LocalTime = prevTime;
                                     context.LocalFxTime = prevFxTime;
                                 };
    }

    public void ConnectedUpdate(EvaluationContext context)
    {
        Value = InputConnections[0].GetValue(context)!;
    }
        
    protected void ByPassUpdate(EvaluationContext context)
    {
        Value = _targetInputForBypass!.GetValue(context)!;
    }

    public T? GetValue(EvaluationContext context)
    {
        Update(context);

        return Value;
    }

    public void AddConnection(ISlot sourceSlot, int index = 0)
    {
        // Checked before any state changes: a rejected first connection must not leave ConnectedUpdate without a source.
        if (sourceSlot.ValueType != _valueType)
        {
            Log.Warning($"Type mismatch during connection: {sourceSlot.ValueType.Name} can't connect to {_valueType.Name}");
            return;
        }

        if (!HasInputConnections)
        {
            _actionBeforeAddingConnecting = HasOutputOverride ? _keepOriginalUpdateAction : UnwrappedUpdateAction;
            var keepCompoundUpdate = _actionBeforeAddingConnecting != null && _parentIsICompoundWithUpdate && !_isInputSlot && _parent.Children.Count > 0;
            if (!keepCompoundUpdate)
            {
                if (HasOutputOverride)
                    _keepOriginalUpdateAction = ConnectedUpdate;
                else
                    UpdateAction = ConnectedUpdate;
            }

            _dirtyFlag.SourceVersion = sourceSlot.DirtyFlag.SourceVersion;
        }
            
        ArrayUtils.InsertAtIndexOrEnd(ref InputConnections, (Slot<T>)sourceSlot, index);

        // A multi-input that limits its invalidation walk would not notice the new connection by its version.
        _dirtyFlag.ValueVersion = -1;
    }

    // A wrapping setter must never receive its own wrapper on restore.
    internal virtual Action<EvaluationContext>? UnwrappedUpdateAction => UpdateAction;

    // Rewiring changes what the output resumes, not its active bypass or disable action.
    private bool HasOutputOverride => _isDisabled || _targetInputForBypass != null;
    private Action<EvaluationContext>? _actionBeforeAddingConnecting;

    public void RemoveConnection(int index = 0)
    {
        if (HasInputConnections)
        {
            if (index < InputConnections.Length)
            {
                ArrayUtils.RemoveAt(ref InputConnections, index);
            }
            else
            {
                Log.Error($"{Parent} trying to delete connection at index {index}, but {GetType()} only has {InputConnections.Length} connections");
            }

            _dirtyFlag.ValueVersion = -1;
        }

        if (!HasInputConnections)
        {
            if (HasOutputOverride)
            {
                _keepOriginalUpdateAction = _actionBeforeAddingConnecting;
            }
            else if (_actionBeforeAddingConnecting != null)
            {
                UpdateAction = _actionBeforeAddingConnecting;
            }
            else
            {
                RestoreUpdateAction();
                return;
            }
            _dirtyFlag.ForceInvalidate();
        }
    }

    public bool HasInputConnections => InputConnections.Length > 0;

    public ISlot? FirstConnection => InputConnections.Length > 0 ? InputConnections[0] : null;

    public bool TryGetFirstConnection(out ISlot? connectedSlot)
    {
        if(InputConnections.Length > 0)
        {
            connectedSlot = InputConnections[0];
            return true;
        }
            
        connectedSlot = null;
        return false;
    }

    protected Slot<T>[] InputConnections = [];

    public int InvalidateGraph()
    {
        var globalTick = DirtyFlag.GlobalInvalidationTick;
        if (globalTick == _dirtyFlag.InvalidationTick)
        {
            // do nothing
            return _dirtyFlag.SourceVersion;
        }

        DirtyFlag.InvalidationVisits++;

        var version = InvalidateUpstream(globalTick);
        return CachedGizmos.IsActive ? UpdateLeadsToGizmo(version) : version;
    }

    private int InvalidateUpstream(int globalTick)
    {
        // Must precede the connected and override branches: those copy the version of the graph the bypassed op
        // no longer reads, which drops the toggle's ForceInvalidate and hides upstream changes from consumers.
        if (_targetInputForBypass != null)
        {
            _targetInputForBypass.InvalidateGraph();
            if (_dirtyFlag.IsDirty || _targetInputForBypass.DirtyFlag.IsDirty)
                return _dirtyFlag.Invalidate();

            _dirtyFlag.InvalidationTick = globalTick;
            return _dirtyFlag.SourceVersion;
        }

        // MultiInputSlot, TimeClipSlot, TransformCallbackSlot, etc
        if (HasInvalidationOverride) 
        {
            var target = InvalidationOverride();
            _dirtyFlag.SourceVersion = target;
            _dirtyFlag.InvalidationTick = globalTick;
            return target;
        }

        // connected
        if (InputConnections.Length > 0)
        {
            var target = InputConnections[0].InvalidateGraph();
            _dirtyFlag.SourceVersion = target;
            _dirtyFlag.InvalidationTick = globalTick;
            return target;
        }
 
        // unconnected input slots
        if (_isInputSlot)
        {
            if(_dirtyFlag.TriggerIsEnabled)
            {
                return _dirtyFlag.Invalidate();
            }
            _dirtyFlag.InvalidationTick = globalTick;
            return _dirtyFlag.SourceVersion;
        }

        // A disabled output returns its cached value without reading the operator's inputs.
        // Keep its current version so consumers can still see changes already made to the slot.
        if (_isDisabled && ReferenceEquals(_updateAction, EmptyAction))
        {
            _dirtyFlag.InvalidationTick = globalTick;
            return _dirtyFlag.SourceVersion;
        }

        // unconnected output slots
        var parentInputs = _parent.Inputs;
        var parentInputCount = parentInputs.Count;
                
        bool outputDirty = _dirtyFlag.IsDirty;
        for (var i = 0; i < parentInputCount; i++)
        {
            var input = parentInputs[i];
            input.InvalidateGraph();
            outputDirty |= input.IsDirty;
        }

        if (outputDirty)
        {
            return _dirtyFlag.Invalidate();
        }

        _dirtyFlag.InvalidationTick = globalTick;
        return _dirtyFlag.SourceVersion;
    }
        
    protected void SetVisited() => _dirtyFlag.InvalidationTick = DirtyFlag.GlobalInvalidationTick;
        
    protected virtual int InvalidationOverride() => 0;

    Guid ISlot.Id { get => Id; set => Id = value; }
    DirtyFlag ISlot.DirtyFlag => DirtyFlag;

    // todo - this should be an action list or event? ordered execution can be important
    public virtual Action<EvaluationContext>? UpdateAction
    {
        get => _updateAction;
        set
        {
            _updateAction = value;
            RebuildEffectiveUpdateAction();
        }
    }

    protected Action<EvaluationContext>? _keepOriginalUpdateAction;
    private protected DirtyFlagTrigger _keepDirtyFlagTrigger;
    protected Slot<T>? _targetInputForBypass;
        
    private bool _isInputSlot;
    private bool _isMultiInput;
    public bool IsMultiInput => _isMultiInput;
    private MultiInputSlot<T> _thisAsMultiInputSlot = null!;
    protected MultiInputSlot<T> ThisAsMultiInputSlot => _thisAsMultiInputSlot;
    private Instance _parent = null!;
    private bool _valueIsCommand;
    private protected bool HasInvalidationOverride;
    private bool _parentIsICompoundWithUpdate;
    private Animation.TimeClip? _timeClipForOutputRemap;
    private Action<EvaluationContext>? _updateAction;

    /// <summary>What <see cref="Update"/> actually invokes: <see cref="_updateAction"/>, wrapped with the
    /// sibling-output time remap when <see cref="_timeClipForOutputRemap"/> is set. Rebuilt on assignment,
    /// never per frame.</summary>
    private Action<EvaluationContext>? _effectiveUpdateAction;

    public override string ToString()
    {
        if (_isInputSlot)
        {
            var i =  Parent.Inputs.FirstOrDefault(i => i.Id == Id);
            return i != null 
                       ? $"{i.Parent.Symbol.Name}.{i.Input.Name}" 
                       : "ISlot";
        }

        var symbol = Parent.Symbol;
        var outputDef =  Parent.Symbol.OutputDefinitions.FirstOrDefault(o => o.Id == Id);
        return outputDef != null 
                   ? $"{symbol.Name}.{outputDef.Name} (Output)" 
                   : "IOutputSlot";
    }
}