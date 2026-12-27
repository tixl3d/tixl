using System.Reflection;
using System.Runtime.InteropServices;
using T3.Core.Compilation;
using T3.Core.Model;
using T3.Core.Operator;
using T3.Core.Operator.Attributes;
using T3.Core.Operator.Slots;
using Xunit;

namespace Core.Tests.Operator;

public sealed class MultiInputConnectionTests
{
    private sealed class Package() : SymbolPackage(AssemblyInformation.CreateUninitialized(), string.Empty, false), IDisposable
    {
        protected override ReleaseInfo ReleaseInfo { get; } = new("Tests", Guid.Empty, Guid.NewGuid(), "Tests", new Version(), new Version(), false, []);

        public Symbol CreateSymbol<T>()
        {
            // Use the package loader's slot discovery without building an operator assembly on disk.
            typeof(AssemblyInformation).GetMethod("SetUpOperatorType", BindingFlags.NonPublic | BindingFlags.Static)!
                                       .Invoke(null, [typeof(T), AssemblyInformation.OperatorTypeInfo]);
            return new Symbol(typeof(T), typeof(T).GUID, this);
        }
    }

    [Guid("1a9c7d66-cd15-460e-9745-d05cc4fbbe35")]
    private sealed class Host : Instance<Host> { }

    [Guid("eb6fadcc-30bd-4bef-81f9-b742a7e8e94c")]
    private sealed class Graph : Instance<Graph>
    {
        [Input(Guid = "efe6c0dc-19cf-4374-ac8e-028498938ce1")]
        public readonly InputSlot<float> Source = new();

        [Output(Guid = "4b4f8157-fc38-4e31-8e14-d8ac4194b979")]
        public readonly Slot<float> Result = new();
    }

    [Guid("93e6c6d6-f454-47c2-a600-1119616b5ec7")]
    private sealed class Node : Instance<Node>
    {
        [Input(Guid = "efe6c0dc-19cf-4374-ac8e-028498938ce1")]
        public readonly MultiInputSlot<float> Layers = new();

        [Output(Guid = "4b4f8157-fc38-4e31-8e14-d8ac4194b979")]
        public readonly Slot<float> Result = new();
    }

    [Guid("faf07d50-fea1-487d-bd97-69ac601f5f11")]
    private sealed class Effect : Instance<Effect>
    {
        [Input(Guid = "efe6c0dc-19cf-4374-ac8e-028498938ce1")]
        public readonly InputSlot<float> Source = new();

        [Output(Guid = "4b4f8157-fc38-4e31-8e14-d8ac4194b979")]
        public readonly Slot<float> Result = new();
    }

    [Fact]
    public void BridgingDeletedCompositionPreservesMultiInputOrderAndMultiplicity()
    {
        using var package = new Package();
        using var node = package.CreateSymbol<Node>();
        using var effect = package.CreateSymbol<Effect>();
        using var graph = package.CreateSymbol<Graph>();
        using var host = package.CreateSymbol<Host>();
        var input = node.InputDefinitions.Single().Id;
        var output = node.OutputDefinitions.Single().Id;
        Symbol.Connection Wire(Guid from, Guid to) => new(from, output, to, input);

        var inner = effect.AddChild(node, Guid.NewGuid()).Id;
        effect.AddConnection(new Symbol.Connection(Guid.Empty, input, inner, input));
        effect.AddConnection(new Symbol.Connection(inner, output, Guid.Empty, output));
        var first = graph.AddChild(node, Guid.NewGuid()).Id;
        var middle = graph.AddChild(node, Guid.NewGuid()).Id;
        var last = graph.AddChild(node, Guid.NewGuid()).Id;
        var extra = graph.AddChild(node, Guid.NewGuid()).Id;
        var mixer = graph.AddChild(node, Guid.NewGuid()).Id;
        var fx = graph.AddChild(effect, Guid.NewGuid()).Id;
        var incoming = Wire(middle, fx);
        var outgoing = Wire(fx, mixer);
        graph.AddConnection(incoming);
        graph.AddConnection(Wire(first, mixer));
        graph.AddConnection(outgoing, 1);
        graph.AddConnection(Wire(last, mixer), 2);
        var left = host.AddChild(graph, Guid.NewGuid()).Id;
        var right = host.AddChild(graph, Guid.NewGuid()).Id;
        Assert.True(graph.TryGetParentlessInstance(out var live));
        Assert.True(host.TryGetParentlessInstance(out var parent));
        var mixers = new[] { live.Children[mixer], parent.Children[left].Children[mixer], parent.Children[right].Children[mixer] };
        AssertSources(first, fx, last);

        // Mirror the editor's delete-and-reconnect sequence for the middle layer.
        graph.RemoveConnection(outgoing, 1);
        graph.RemoveConnection(incoming);
        graph.RemoveChild(fx);
        graph.AddConnection(Wire(middle, mixer), 1);
        AssertSources(first, middle, last);

        graph.AddConnection(Wire(middle, mixer), 2);
        AssertSources(first, middle, middle, last);

        graph.AddConnection(Wire(extra, mixer), 2);
        AssertSources(first, middle, extra, middle, last);

        void AssertSources(params Guid[] expected)
        {
            Assert.Equal(expected, graph.Connections.Where(c => c.TargetParentOrChildId == mixer).Select(c => c.SourceParentOrChildId));
            foreach (Node instance in mixers)
            {
                var layers = instance.Layers.GetCollectedTypedInputs(true);
                Assert.Equal(expected, layers.Select(s => s.Parent.SymbolChildId));
            }
        }
    }

    [Theory]
    [InlineData(true, false, 0f)]
    [InlineData(false, true, 7f)]
    [InlineData(true, true, 0f)]
    public void BridgingDeletedCompositionToOutputPreservesDisableOrBypass(bool disabled, bool bypassed, float expected)
    {
        using var package = new Package();
        using var node = package.CreateSymbol<Node>();
        using var effect = package.CreateSymbol<Effect>();
        using var graph = package.CreateSymbol<Graph>();
        using var host = package.CreateSymbol<Host>();
        var input = node.InputDefinitions.Single().Id;
        var output = node.OutputDefinitions.Single().Id;
        var inner = effect.AddChild(node, Guid.NewGuid()).Id;
        effect.AddConnection(new Symbol.Connection(Guid.Empty, input, inner, input));
        effect.AddConnection(new Symbol.Connection(inner, output, Guid.Empty, output));

        var source = graph.AddChild(node, Guid.NewGuid()).Id;
        var fx = graph.AddChild(effect, Guid.NewGuid()).Id;
        var incoming = new Symbol.Connection(source, output, fx, input);
        var outgoing = new Symbol.Connection(fx, output, Guid.Empty, output);
        graph.AddConnection(incoming);
        graph.AddConnection(outgoing);
        var child = host.AddChild(graph, Guid.NewGuid());
        Assert.True(host.TryGetParentlessInstance(out var parent));
        var live = (Graph)parent.Children[child.Id];
        var sourceSlot = ((Node)live.Children[source]).Result;
        sourceSlot.Value = 42;
        live.Source.SetTypedInputValue(7);
        child.IsBypassed = bypassed;
        child.IsDisabled = disabled;
        Assert.Equal(expected, live.Result.GetValue(null!));

        graph.RemoveConnection(outgoing);
        Assert.False(live.Result.HasInputConnections);
        Assert.Equal(expected, live.Result.GetValue(null!));
        graph.RemoveConnection(incoming);
        graph.RemoveChild(fx);
        Assert.True(live.NeedsInternalReconnections);
        var bridge = new Symbol.Connection(source, output, Guid.Empty, output);
        graph.AddConnection(bridge);
        Assert.Equal(expected, live.Result.GetValue(null!));

        sourceSlot.Value = 89;
        child.IsDisabled = false;
        if (bypassed)
            Assert.Equal(7, live.Result.GetValue(null!));
        child.IsBypassed = false;
        Assert.Equal(89, live.Result.GetValue(null!));
        graph.RemoveConnection(bridge);
        Assert.False(live.Result.HasInputConnections);
    }

    [Fact]
    public void RebuildingCompositionPreservesOutputModesAndLeavesOnlyOneWireToRemove()
    {
        using var package = new Package();
        using var node = package.CreateSymbol<Node>();
        using var effect = package.CreateSymbol<Effect>();
        using var host = package.CreateSymbol<Host>();
        var source = effect.AddChild(node, Guid.NewGuid());
        var wire = new Symbol.Connection(source.Id, node.OutputDefinitions.Single().Id, Guid.Empty, effect.OutputDefinitions.Single().Id);
        effect.AddConnection(wire);
        var child = host.AddChild(effect, Guid.NewGuid());
        Assert.True(host.TryGetParentlessInstance(out var parent));
        var live = (Effect)parent.Children[child.Id];
        var result = live.Result;
        ((Node)live.Children[source.Id]).Result.Value = 42;
        live.Source.SetTypedInputValue(7);

        child.IsDisabled = true;
        effect.AddChild(node, Guid.NewGuid());
        effect.ReconnectAll();
        Assert.Equal(0, result.GetValue(null!));
        child.IsDisabled = false;
        Assert.Equal(42, result.GetValue(null!));

        child.IsBypassed = true;
        effect.AddChild(node, Guid.NewGuid());
        effect.ReconnectAll();
        Assert.Equal(7, result.GetValue(null!));
        child.IsBypassed = false;
        Assert.Equal(42, result.GetValue(null!));

        effect.RemoveConnection(wire);
        Assert.False(result.HasInputConnections);
    }
}
