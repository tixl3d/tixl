#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using T3.Core.DataTypes;
using T3.Core.Operator;
using T3.Core.Operator.Interfaces;
using T3.Core.Operator.Slots;
using Xunit;

namespace Core.Tests.Operator;

/// <summary>
/// Gizmos of selected operators have to show up although nothing recomputes. See <see cref="CachedGizmos"/>.
/// </summary>
public sealed class CachedGizmoTests : IDisposable
{
    public void Dispose() => CachedGizmos.EndView();

    [Fact]
    public void CachedChain_ShowsGizmoWithoutRecomputing()
    {
        var selected = new ValueOp { TransformCallback = OnUpdate };
        var consumer = new ValueOp();
        consumer.Input.AddConnection(selected.Output);

        ShowView(consumer.Output);
        ShowView(consumer.Output);
        ShowView(consumer.Output);

        Assert.Equal(1, selected.UpdateCount);
        Assert.Equal(1, consumer.UpdateCount);
        Assert.Equal([selected, selected, selected], _shown);
    }

    [Fact]
    public void ChangedParameter_RecomputesOnceAndShowsGizmoOnce()
    {
        var selected = new ValueOp { TransformCallback = OnUpdate };
        var consumer = new ValueOp();
        consumer.Input.AddConnection(selected.Output);
        ShowView(consumer.Output);
        _shown.Clear();

        selected.Input.DirtyFlag.ForceInvalidate();
        ShowView(consumer.Output);

        Assert.Equal(2, selected.UpdateCount);
        Assert.Equal(2, consumer.UpdateCount);
        Assert.Equal([selected], _shown);
    }

    [Fact]
    public void SeveralReaders_ShowGizmoOnce()
    {
        var selected = new ValueOp { TransformCallback = OnUpdate };
        var left = new ValueOp();
        var right = new ValueOp();
        left.Input.AddConnection(selected.Output);
        right.Input.AddConnection(selected.Output);
        var merge = new MultiOp();
        merge.Inputs0.AddConnection(left.Output);
        merge.Inputs0.AddConnection(right.Output, 1);
        ShowView(merge.Output);
        _shown.Clear();

        ShowView(merge.Output);

        Assert.Equal([selected], _shown);
        Assert.Equal(1, merge.UpdateCount);
    }

    [Fact]
    public void UnusedBranch_ShowsNoGizmo()
    {
        var selected = new ValueOp { TransformCallback = OnUpdate };
        var used = new ValueOp();
        var pick = new MultiOp();
        pick.Inputs0.AddConnection(used.Output);
        pick.Inputs0.AddConnection(selected.Output, 1);
        pick.Inputs0.LimitMultiInputInvalidationToIndices = [0];

        ShowView(pick.Output);
        ShowView(pick.Output);

        Assert.Empty(_shown);
    }

    [Fact]
    public void DeselectedOp_ShowsNoGizmo()
    {
        var selected = new ValueOp { TransformCallback = OnUpdate };
        ShowView(selected.Output);
        _shown.Clear();

        selected.TransformCallback = null;
        ShowView(selected.Output);

        Assert.Empty(_shown);
    }

    [Fact]
    public void GizmosSwitchedOff_AreNotReported()
    {
        var selected = new ValueOp { TransformCallback = OnUpdate };
        ShowView(selected.Output);
        _shown.Clear();

        ShowView(selected.Output, GizmoVisibility.Off);

        Assert.Empty(_shown);
    }

    /// <summary>
    /// A render target draws with its own camera, so the gizmo is only right if the commands run again. Values the
    /// commands read stay cached.
    /// </summary>
    [Fact]
    public void RenderTarget_RendersAgainButKeepsValuesCached()
    {
        var selected = new ValueOp { TransformCallback = OnUpdate };
        var draw = new DrawOp();
        draw.Input.AddConnection(selected.Output);
        var target = new TargetOp();
        target.Input.AddConnection(draw.Output);
        var effect = new ValueOp();
        effect.Input.AddConnection(target.Output);

        ShowView(effect.Output);
        ShowView(effect.Output);

        Assert.Equal(2, target.UpdateCount);
        Assert.Equal(1, selected.UpdateCount);
        Assert.Equal([selected, selected], _shown);

        selected.TransformCallback = null;
        ShowView(effect.Output);
        ShowView(effect.Output);
        Assert.Equal(2, target.UpdateCount);
    }

    private void ShowView(ISlot slot, GizmoVisibility visibility = GizmoVisibility.On)
    {
        _shownInView.Clear();
        CachedGizmos.BeginView((instance, context) =>
                               {
                                   if (!_shownInView.Contains(instance))
                                       OnUpdate(instance, context);
                               });
        DirtyFlag.GlobalInvalidationTick++;
        slot.InvalidateGraph();

        // The constructor needs a graphics device
        var context = (EvaluationContext)RuntimeHelpers.GetUninitializedObject(typeof(EvaluationContext));
        context.ShowGizmos = visibility;
        slot.Update(context);
        CachedGizmos.EndView();
    }

    private void OnUpdate(Instance instance, EvaluationContext context)
    {
        _shownInView.Add(instance);
        _shown.Add(instance);
    }

    private readonly List<Instance> _shown = [];
    private readonly HashSet<Instance> _shownInView = [];

    private sealed class ValueOp : TestInstance, ITransformable
    {
        public readonly InputSlot<int> Input = new(0);
        public readonly Slot<int> Output = new();
        public int UpdateCount;

        public ValueOp()
        {
            Register(this, Input, Output);
            Input.UpdateAction = _ => { };
            Output.UpdateAction = context =>
                                  {
                                      TransformCallback?.Invoke(this, context);
                                      UpdateCount++;
                                      Output.Value = Input.GetValue(context) + 1;
                                  };
        }

        public IInputSlot TranslationInput => null!;
        public IInputSlot RotationInput => null!;
        public IInputSlot ScaleInput => null!;
        public Action<Instance, EvaluationContext>? TransformCallback { get; set; }
    }

    private sealed class MultiOp : TestInstance
    {
        public readonly MultiInputSlot<int> Inputs0 = new();
        public readonly Slot<int> Output = new();
        public int UpdateCount;

        public MultiOp()
        {
            Register(this, Inputs0, Output);
            Output.UpdateAction = context =>
                                  {
                                      UpdateCount++;
                                      var connections = Inputs0.GetCollectedTypedInputs();
                                      var limit = Inputs0.LimitMultiInputInvalidationToIndices;
                                      for (var i = 0; i < (limit?.Length ?? connections.Count); i++)
                                          Output.Value += connections[limit?[i] ?? i].GetValue(context);

                                      Inputs0.DirtyFlag.Clear();
                                  };
        }
    }

    private sealed class DrawOp : TestInstance
    {
        public readonly InputSlot<int> Input = new(0);
        public readonly Slot<Command> Output = new();

        public DrawOp()
        {
            Register(this, Input, Output);
            Input.UpdateAction = _ => { };
            Output.UpdateAction = context => Input.GetValue(context);
        }
    }

    private sealed class TargetOp : TestInstance
    {
        public readonly InputSlot<Command> Input = new(null!);
        public readonly Slot<int> Output = new();
        public int UpdateCount;

        public TargetOp()
        {
            Register(this, Input, Output);
            Input.UpdateAction = _ => { };
            Output.UpdateAction = context =>
                                  {
                                      UpdateCount++;
                                      Input.GetValue(context);
                                  };
        }
    }

    /** Avoids Instance<T>, which needs a symbol loaded from a package. */
    private abstract class TestInstance : Instance
    {
        public override Type Type => GetType();
        public override Symbol Symbol => throw new NotSupportedException();
    }

    private static void Register(Instance instance, IInputSlot input, ISlot output)
    {
        input.Parent = instance;
        output.Parent = instance;
        instance.Inputs.Add(input);
        instance.Outputs.Add(output);
    }
}
