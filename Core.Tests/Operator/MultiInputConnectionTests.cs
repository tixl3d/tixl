using System.Reflection;
using System.Runtime.InteropServices;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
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
            // Let the package loader discover slots directly on the test types.
            typeof(AssemblyInformation).GetMethod("SetUpOperatorType", BindingFlags.NonPublic | BindingFlags.Static)!
                                       .Invoke(null, [typeof(T), AssemblyInformation.OperatorTypeInfo]);
            return new Symbol(typeof(T), typeof(T).GUID, this);
        }

        public Symbol CreateEffect(Symbol node)
        {
            var effect = CreateSymbol<Effect>();
            var inner = effect.AddChild(node, Guid.NewGuid()).Id;
            var input = node.InputDefinitions.Single().Id;
            var output = node.OutputDefinitions.Single().Id;
            effect.AddConnection(new Symbol.Connection(Guid.Empty, input, inner, input));
            effect.AddConnection(new Symbol.Connection(inner, output, Guid.Empty, output));
            return effect;
        }
    }

    [Guid("1a9c7d66-cd15-460e-9745-d05cc4fbbe35")]
    private sealed class Host : Instance<Host> { }

    [Guid("eb6fadcc-30bd-4bef-81f9-b742a7e8e94c")]
    private sealed class Graph : Instance<Graph>
    {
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

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void RemovingTheBridgeOnceDisconnectsTheTarget(bool toOutput, bool rebuild)
    {
        using var package = new Package();
        using var node = package.CreateSymbol<Node>();
        using var effect = package.CreateEffect(node);
        using var graph = package.CreateSymbol<Graph>();
        var input = node.InputDefinitions.Single().Id;
        var output = node.OutputDefinitions.Single().Id;
        var source = graph.AddChild(node, Guid.NewGuid()).Id;
        var fx = graph.AddChild(effect, Guid.NewGuid()).Id;
        var target = toOutput ? Guid.Empty : graph.AddChild(effect, Guid.NewGuid()).Id;
        var incoming = new Symbol.Connection(source, output, fx, input);
        var outgoing = new Symbol.Connection(fx, output, target, toOutput ? output : input);
        graph.AddConnection(incoming);
        graph.AddConnection(outgoing);
        Assert.True(graph.TryGetParentlessInstance(out var live));
        Slot<float> slot = toOutput ? ((Graph)live).Result : ((Effect)live.Children[target]).Source;
        var sourceSlot = ((Node)live.Children[source]).Result;

        graph.RemoveConnection(outgoing);
        graph.RemoveConnection(incoming);
        graph.RemoveChild(fx);
        Assert.True(live.NeedsInternalReconnections);
        var bridge = new Symbol.Connection(source, output, target, outgoing.TargetSlotId);
        graph.AddConnection(bridge);
        if (rebuild)
            graph.ReconnectAll();

        Assert.Same(sourceSlot, slot.FirstConnection);
        graph.RemoveConnection(bridge);
        Assert.False(slot.HasInputConnections);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RecreatingAMissingChildDoesNotDuplicateTheWireInItsSibling(bool missingSource)
    {
        using var package = new Package();
        using var node = package.CreateSymbol<Node>();
        using var effect = package.CreateEffect(node);
        using var graph = package.CreateSymbol<Graph>();
        using var host = package.CreateSymbol<Host>();
        var source = graph.AddChild(node, Guid.NewGuid()).Id;
        var mixer = graph.AddChild(node, Guid.NewGuid()).Id;
        var fx = graph.AddChild(effect, Guid.NewGuid()).Id;
        var left = host.AddChild(graph, Guid.NewGuid()).Id;
        var right = host.AddChild(graph, Guid.NewGuid()).Id;
        Assert.True(host.TryGetParentlessInstance(out var parent));
        var siblings = new[] { parent.Children[left], parent.Children[right] };
        siblings[0].Children[missingSource ? source : mixer].DisposePackage(null);
        graph.RemoveChild(fx);
        Assert.True(siblings[1].NeedsInternalReconnections);

        graph.AddConnection(new Symbol.Connection(source, node.OutputDefinitions.Single().Id, mixer, node.InputDefinitions.Single().Id));

        foreach (var sibling in siblings)
        {
            // A creating lookup here would repair the connection and hide a missed update.
            Assert.True(sibling.Children.TryGetChildInstance(mixer, out var target, allowCreate: false));
            Assert.Equal(source, Assert.Single(((Node)target).Layers.GetCollectedTypedInputs(true)).Parent.SymbolChildId);
        }
    }

    [Fact]
    public void RemovingSlotsAndChildrenPreservesOtherWiresAcrossInstances()
    {
        using var package = new Package();
        using var node = package.CreateSymbol<Node>();
        using var effect = package.CreateEffect(node);
        using var graph = package.CreateSymbol<Graph>();
        using var host = package.CreateSymbol<Host>();
        var a = graph.AddChild(node, Guid.NewGuid()).Id;
        var b = graph.AddChild(effect, Guid.NewGuid()).Id;
        var mixer = graph.AddChild(node, Guid.NewGuid()).Id;
        var other = graph.AddChild(effect, Guid.NewGuid()).Id;
        graph.RemoveChild(other);
        graph.AddChild(node, other); // Reuse the deleted effect's ID for a different type.

        var input = node.InputDefinitions.Single().Id;
        var output = node.OutputDefinitions.Single().Id;
        Symbol.Connection Wire(Guid from, Guid to) => new(from, output, to, input);
        graph.Connections.AddRange([Wire(a, mixer), Wire(b, mixer), Wire(a, b), Wire(b, other),
                                    Wire(a, mixer), Wire(b, mixer), Wire(a, other), Wire(other, mixer)]);

        var left = host.AddChild(graph, Guid.NewGuid()).Id;
        var right = host.AddChild(graph, Guid.NewGuid()).Id;
        Assert.True(host.TryGetParentlessInstance(out var parent));
        var siblings = new[] { parent.Children[left], parent.Children[right] };

        // A and B share an output ID. Removing B's output must keep the wire from A to B.
        var type = package.AssemblyInformation.OperatorTypeInfo[effect.Id];
        type.Outputs.Clear();
        effect.UpdateInstanceType(true);
        Assert.True(Assert.Single(effect.Connections).IsConnectedToSymbolInput);
        Assert.Equal(new[] { Wire(a, mixer), Wire(a, b), Wire(a, mixer), Wire(a, other), Wire(other, mixer) }, graph.Connections);

        // B now has no outputs and its parent is pending reload.
        graph.UpdateTypeWithoutUpdatingDefinitionsOrInstances(typeof(Graph), package);
        type.Inputs.Clear();
        effect.UpdateInstanceType(true);
        Assert.Empty(effect.Connections);
        Assert.Equal(new[] { Wire(a, mixer), Wire(a, mixer), Wire(a, other), Wire(other, mixer) }, graph.Connections);
        AssertSources(mixer, a, a, other);
        AssertSources(other, a);

        using var text = new StringWriter();
        using (var writer = new JsonTextWriter(text))
            SymbolJson.WriteSymbol(graph, writer);
        var saved = JObject.Parse(text.ToString())["Connections"]!;
        var layers = saved.Where(c => (Guid)c["TargetParentOrChildId"]! == mixer);
        Assert.Equal(new[] { a, a, other }, layers.Select(c => (Guid)c["SourceParentOrChildId"]!));

        graph.RemoveChild(a);
        Assert.Equal(Wire(other, mixer), Assert.Single(graph.Connections));
        AssertSources(mixer, other);
        AssertSources(other);

        void AssertSources(Guid target, params Guid[] expected)
        {
            foreach (var sibling in siblings)
            {
                Assert.True(sibling.Children.TryGetChildInstance(target, out var child, allowCreate: false));
                var inputs = ((Node)child).Layers.GetCollectedTypedInputs(true);
                Assert.Equal(expected, inputs.Select(s => s.Parent.SymbolChildId));
            }
        }
    }

    [Fact]
    public void BridgingDeletedCompositionPreservesMultiInputOrderAndMultiplicity()
    {
        using var package = new Package();
        using var node = package.CreateSymbol<Node>();
        using var effect = package.CreateEffect(node);
        using var graph = package.CreateSymbol<Graph>();
        using var host = package.CreateSymbol<Host>();
        var input = node.InputDefinitions.Single().Id;
        var output = node.OutputDefinitions.Single().Id;
        Symbol.Connection Wire(Guid from, Guid to) => new(from, output, to, input);

        var first = graph.AddChild(node, Guid.NewGuid()).Id;
        var middle = graph.AddChild(node, Guid.NewGuid()).Id;
        var last = graph.AddChild(node, Guid.NewGuid()).Id;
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

        // The editor reconnects the middle layer while the graph is still dirty.
        graph.RemoveConnection(outgoing, 1);
        graph.RemoveConnection(incoming);
        graph.RemoveChild(fx);
        Assert.True(live.NeedsInternalReconnections);
        graph.AddConnection(Wire(middle, mixer), 1);
        AssertSources(first, middle, last);

        graph.AddConnection(Wire(middle, mixer), 2);
        AssertSources(first, middle, middle, last);
        graph.ReconnectAll();
        AssertSources(first, middle, middle, last);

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
}
