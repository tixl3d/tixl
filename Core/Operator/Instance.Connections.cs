using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using T3.Core.DataTypes;
using T3.Core.Logging;
using T3.Core.Operator.Slots;
using T3.Core.Utils;

namespace T3.Core.Operator;

public abstract partial class Instance
{
    internal void ReconnectChildren()
    {
        if (!NeedsInternalReconnections)
            return;

        if (TryGetParentInstance(out var parent, false) && parent is { NeedsInternalReconnections: true })
        {
            // if the parent instance also needs reconnections, we return early
            // as the parent will trigger this method in its children as well
            parent.ReconnectChildren();
            return;
        }
        
        // prevent recursion by setting the connection status prematurely
        _status |= InstanceStatus.ConnectedInternally;
        _status |= InstanceStatus.IsReconnecting;

        // first removes all connections from direct children
        // we do this so we can blindly re-apply all of our connections
        foreach (var childInst in Children.PreExistingValues)
        {
            childInst.DisconnectInputs();
        }

        // Resolve once: retrying a failed constructor mid-replay could bind only its later wires.
        var children = Children.Values;
        foreach (var child in children)
        {
            if (child.NeedsInternalReconnections)
                child.ReconnectChildren();
        }

        _unboundInputs = null;
        var connections = Symbol.Connections;
        if (connections.Count > 0)
        {
            var counts = new Dictionary<(Guid, Guid), int>(connections.Count);
            foreach (var connection in connections)
            {
                var target = (connection.TargetParentOrChildId, connection.TargetSlotId);
                counts.TryGetValue(target, out var index);
                AddConnection(connection, index, out _);
                counts[target] = index + 1;
            }
        }

        Symbol.Animator.CreateUpdateActionsForExistingCurves(children);
        if (SymbolChild.IsBypassed && !SymbolChild.IsMainOutputDisabled)
            SetBypassFor(this, true, invalidate: false);

        _status &= ~InstanceStatus.IsReconnecting;
    }

    // disconnects all inputs of this instance - all considered "external" connections
    private int DisconnectInputs()
    {
        // clear our connections - we may be reassigned to another parent
        int disconnectCount = 0;
        for (var index = 0; index < _inputs.Count; index++)
        {
            var input = _inputs[index];
            while (input.HasInputConnections)
            {
                input.RemoveConnection();
                ++disconnectCount;
            }
        }

        return disconnectCount;
    }

    internal bool TryGetTargetSlot(Symbol.Connection connection, [NotNullWhen(true)] out ISlot targetSlot, bool allowCreate)
    {
        // Get target Instance
        var targetParentOrChildId = connection.TargetParentOrChildId;
        IEnumerable<ISlot> targetSlotList;

        if (targetParentOrChildId == Guid.Empty)
        {
            targetSlotList = Outputs;
        }
        else
        {
            if (!Children.TryGetChildInstance(targetParentOrChildId, out var targetInstance, allowCreate))
            {
                targetSlot = null;
                return false;
            }

            targetSlotList = targetInstance.Inputs;
        }

        foreach (var slot in targetSlotList)
        {
            if (slot.Id != connection.TargetSlotId)
                continue;

            targetSlot = slot;
            return true;
        }

        targetSlot = null;
        return false;
    }

    internal static void SortInputSlotsByDefinitionOrder(Instance instance)
    {
        // order the inputs by the given input definitions. original order is coming from code, but input def order is the relevant one
        var inputs = instance._inputs;
        var inputDefinitions = instance.Symbol.InputDefinitions;
        int numInputs = inputs.Count;
        var lastIndex = numInputs - 1;

        for (int i = 0; i < lastIndex; i++)
        {
            Guid inputId = inputDefinitions[i].Id;
            if (inputs[i].Id != inputId)
            {
                int index = inputs.FindIndex(i + 1, input => input.Id == inputId);
                if (index == -1)
                    continue;
                //Debug.Assert(index >= 0);
                inputs.Swap(i, index);
                Debug.Assert(inputId == inputs[i].Id);
            }
        }

        #if DEBUG
        if (numInputs > 0)
        {
            #if SKIP_ASSERTS
                Debug.Assert(inputs.Count == inputDefinitions.Count);
            #endif
        }
        #endif
    }

    private bool TryGetSourceSlot(Symbol.Connection connection, [NotNullWhen(true)] out ISlot sourceSlot, bool allowCreate)
    {
        // Get source Instance
        IEnumerable<ISlot> sourceSlotList;

        var sourceParentOrChildId = connection.SourceParentOrChildId;
        if (sourceParentOrChildId == Guid.Empty)
        {
            sourceSlotList = Inputs;
        }
        else
        {
            if (!Children.TryGetChildInstance(sourceParentOrChildId, out var sourceInstance, allowCreate))
            {
                sourceSlot = null;
                return false;
            }

            sourceSlotList = sourceInstance.Outputs;
        }

        // Get source Slot
        sourceSlot = null;
        var gotSourceSlot = false;

        foreach (var slot in sourceSlotList)
        {
            if (slot.Id != connection.SourceSlotId)
                continue;

            sourceSlot = slot;
            gotSourceSlot = true;
            break;
        }

        return gotSourceSlot;
    }

    internal void EnsureConnectionEndpoints(Symbol.Connection connection)
    {
        if (TryGetSourceSlot(connection, out _, allowCreate: true) && TryGetTargetSlot(connection, out _, allowCreate: true))
            ReconnectChildren();
        else
            WarnMissingEndpoint(connection);
    }

    internal void AddConnection(Symbol.Connection connection, int inputIndex, out bool missingEndpoint)
    {
        // Replay is ordered, so AddConnection appends even when earlier wires were skipped.
        var slotIndex = IsReconnecting ? inputIndex : UpdateInputGaps(connection, inputIndex, inserting: true);
        TryGetSourceSlot(connection, out var sourceSlot, allowCreate: false);
        TryGetTargetSlot(connection, out var targetSlot, allowCreate: false);
        missingEndpoint = sourceSlot == null || targetSlot == null;

        // Unlike child inputs, composition outputs stay connected across rebuilds unless their source changes or disappears.
        if (connection.IsConnectedToSymbolOutput && targetSlot != null && targetSlot.TryGetFirstConnection(out var current) && current != sourceSlot)
            targetSlot.RemoveConnection();

        if (!missingEndpoint && sourceSlot.ValueType == targetSlot.ValueType)
        {
            if (!connection.IsConnectedToSymbolOutput || !targetSlot.HasInputConnections)
                targetSlot.AddConnection(sourceSlot, slotIndex);

            targetSlot.InvalidateGraph();
            return;
        }

        (_unboundInputs ??= []).Add((connection.TargetParentOrChildId, connection.TargetSlotId, inputIndex));
        if (!missingEndpoint)
            Log.Warning($"Keeping {connection} in {Symbol.Name}: {sourceSlot.ValueType.Name} can't connect to {targetSlot.ValueType.Name}.", this);
        else if (IsReconnecting)
            WarnMissingEndpoint(connection);
    }

    internal void RemoveConnection(Symbol.Connection connection, int inputIndex)
    {
        var slotIndex = UpdateInputGaps(connection, inputIndex, inserting: false);
        if (slotIndex < 0 || !TryGetTargetSlot(connection, out var targetSlot, allowCreate: false))
            return;

        targetSlot.RemoveConnection(slotIndex);
        targetSlot.InvalidateGraph();
    }

    private void WarnMissingEndpoint(Symbol.Connection connection)
        => Log.Warning($"Keeping {connection} in {Symbol.Name}: endpoint unavailable.", this);

    // Only bound wires occupy a slot. Translate against the old positions before shifting later gaps.
    private int UpdateInputGaps(Symbol.Connection connection, int inputIndex, bool inserting)
    {
        if (_unboundInputs == null)
            return inputIndex;

        var slotIndex = inputIndex;
        var removedGap = false;
        for (var i = _unboundInputs.Count - 1; i >= 0; i--)
        {
            var gap = _unboundInputs[i];
            if (!connection.IsTargetOf(gap.Target, gap.Slot))
                continue;

            if (gap.Index < inputIndex)
                slotIndex--;
            else if (!inserting && gap.Index == inputIndex)
            {
                _unboundInputs.RemoveAt(i);
                removedGap = true;
            }
            else
            {
                gap.Index += inserting ? 1 : -1;
                _unboundInputs[i] = gap;
            }
        }

        if (_unboundInputs.Count == 0)
            _unboundInputs = null;

        return removedGap ? -1 : slotIndex;
    }

    private protected void SetupInputAndOutputsFromType()
    {
        var symbol = Symbol;
        var assemblyInfo = symbol.SymbolPackage.AssemblyInformation;
        if (!assemblyInfo.OperatorTypeInfo.TryGetValue(symbol.Id, out var operatorTypeInfo))
        {
            Log.Error($"Can't find operatorTypeInfo for id {symbol} {symbol.Id} in {assemblyInfo}");
            Debug.Assert(false);
        }

        //var operatorTypeInfo = assemblyInfo.OperatorTypeInfo[symbol.Id];
        foreach (var input in operatorTypeInfo.Inputs)
        {
            var attribute = input.Attribute;
            var inputSlot = input.GetSlotObject(this);
            inputSlot.Parent = this;
            inputSlot.Id = attribute.Id;
            inputSlot.MappedType = attribute.MappedType;
            _inputs.Add(inputSlot);
        }

        // outputs identified by attribute
        foreach (var output in operatorTypeInfo.Outputs)
        {
            var slot = output.GetSlotObject(this);
            slot.Parent = this;
            slot.Id = output.Attribute.Id;
            _outputs.Add(slot);
        }
    }

    internal static bool SetBypassFor(Instance instance, bool shouldBypass, bool invalidate = true)
    {
        var mainInputSlot = instance.Inputs[0];
        var mainOutputSlot = instance.Outputs[0];

        var wasByPassed = false;

        // note - can this be made more flexible by not having a "main" input/output requirement and instead
        // matching any one-to-one input/output type pairs?
        
        switch (mainOutputSlot)
        {
            case Slot<Command> commandOutput when mainInputSlot is Slot<Command> commandInput:
                if (shouldBypass)
                {
                    wasByPassed = commandOutput.TrySetBypassToInput(commandInput);
                }
                else
                {
                    commandOutput.RestoreUpdateAction();
                }

                if (invalidate)
                    InvalidateConnected(commandInput);
                break;

            case Slot<Geometry> unifiedOutput when mainInputSlot is Slot<Geometry> unifiedInput:
                if (shouldBypass)
                {
                    wasByPassed = unifiedOutput.TrySetBypassToInput(unifiedInput);
                }
                else
                {
                    unifiedOutput.RestoreUpdateAction();
                }

                if (invalidate)
                    InvalidateConnected(unifiedInput);
                break;

            case Slot<BufferWithViews> bufferOutput when mainInputSlot is Slot<BufferWithViews> bufferInput:
                if (shouldBypass)
                {
                    wasByPassed = bufferOutput.TrySetBypassToInput(bufferInput);
                }
                else
                {
                    bufferOutput.RestoreUpdateAction();
                }

                if (invalidate)
                    InvalidateConnected(bufferInput);

                break;
            case Slot<MeshBuffers> bufferOutput when mainInputSlot is Slot<MeshBuffers> bufferInput:
                if (shouldBypass)
                {
                    wasByPassed = bufferOutput.TrySetBypassToInput(bufferInput);
                }
                else
                {
                    bufferOutput.RestoreUpdateAction();
                }

                if (invalidate)
                    InvalidateConnected(bufferInput);

                break;
            case Slot<Texture2D> texture2dOutput when mainInputSlot is Slot<Texture2D> texture2dInput:
                if (shouldBypass)
                {
                    wasByPassed = texture2dOutput.TrySetBypassToInput(texture2dInput);
                }
                else
                {
                    texture2dOutput.RestoreUpdateAction();
                }

                if (invalidate)
                    InvalidateConnected(texture2dInput);

                break;
            // Both graph-node types are listed in Symbol.Child._bypassableTypes, so the editor offers bypass for
            // them; without an arm here the switch fell through and the operator kept processing while the UI
            // showed it bypassed. As with the other multi-input types, a bypassed combinator passes its *first*
            // input only.
            case Slot<ShaderGraphNode> shaderNodeOutput when mainInputSlot is Slot<ShaderGraphNode> shaderNodeInput:
                if (shouldBypass)
                {
                    wasByPassed = shaderNodeOutput.TrySetBypassToInput(shaderNodeInput);
                }
                else
                {
                    shaderNodeOutput.RestoreUpdateAction();
                }

                if (invalidate)
                    InvalidateConnected(shaderNodeInput);

                break;
            case Slot<AudioGraphNode> audioNodeOutput when mainInputSlot is Slot<AudioGraphNode> audioNodeInput:
                if (shouldBypass)
                {
                    wasByPassed = audioNodeOutput.TrySetBypassToInput(audioNodeInput);
                }
                else
                {
                    audioNodeOutput.RestoreUpdateAction();
                }

                if (invalidate)
                    InvalidateConnected(audioNodeInput);

                break;
            case Slot<float> floatOutput when mainInputSlot is Slot<float> floatInput:
                if (shouldBypass)
                {
                    wasByPassed = floatOutput.TrySetBypassToInput(floatInput);
                }
                else
                {
                    floatOutput.RestoreUpdateAction();
                }

                if (invalidate)
                    InvalidateConnected(floatInput);

                break;

            case Slot<Vector2> vec2Output when mainInputSlot is Slot<Vector2> vec2Input:
                if (shouldBypass)
                {
                    wasByPassed = vec2Output.TrySetBypassToInput(vec2Input);
                }
                else
                {
                    vec2Output.RestoreUpdateAction();
                }

                if (invalidate)
                    InvalidateConnected(vec2Input);

                break;
            case Slot<Vector3> vec3Output when mainInputSlot is Slot<Vector3> vec3Input:
                if (shouldBypass)
                {
                    wasByPassed = vec3Output.TrySetBypassToInput(vec3Input);
                }
                else
                {
                    vec3Output.RestoreUpdateAction();
                }

                if (invalidate)
                    InvalidateConnected(vec3Input);

                break;
            case Slot<string> stringOutput when mainInputSlot is Slot<string> stringInput:
                if (shouldBypass)
                {
                    wasByPassed = stringOutput.TrySetBypassToInput(stringInput);
                }
                else
                {
                    stringOutput.RestoreUpdateAction();
                }

                if (invalidate)
                    InvalidateConnected(stringInput);
                break;
        }
        
        if(wasByPassed)
            instance._status |= InstanceStatus.Bypassed;
        else
            instance._status &= ~InstanceStatus.Bypassed;

        return wasByPassed;
        
        static void InvalidateConnected<T>(Slot<T> bufferInput)
        {
            if (bufferInput.TryGetAsMultiInputTyped(out var multiInput))
            {
                foreach (var connection in multiInput.CollectedInputs)
                {
                    InvalidateParentInputs(connection);
                }
            }
            else if (bufferInput.FirstConnection is { } connection)
            {
                // An unconnected input uses its own value and has no upstream slot to invalidate.
                InvalidateParentInputs(connection);
            }

            return;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            void InvalidateParentInputs(ISlot connection)
            {
                if (connection.ValueType == typeof(string)) // TODO: clarify and comment why whe need this check
                    return;

                connection.DirtyFlag.ForceInvalidate(); // past this frame's invalidation pass - see Slot<T>.TrySetBypassToInput
            }
        }
    }

    private void MarkNeedsConnections()
    {
        _status &= ~InstanceStatus.ConnectedInternally;

        if (TryGetParentInstance(out var parent, false))
        {
            parent.MarkNeedsConnections();
        }
    }

    private List<(Guid Target, Guid Slot, int Index)> _unboundInputs;
}