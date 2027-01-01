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
            var symbol = new Symbol(typeof(T), typeof(T).GUID, this);
            SymbolDict[symbol.Id] = symbol;
            return symbol;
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
        public static bool FailConstruction;

        public Effect()
        {
            if (FailConstruction)
                throw new InvalidOperationException("Unavailable effect");
        }

        [Input(Guid = "efe6c0dc-19cf-4374-ac8e-028498938ce1")]
        public readonly InputSlot<float> Source = new();

        [Output(Guid = "4b4f8157-fc38-4e31-8e14-d8ac4194b979")]
        public readonly Slot<float> Result = new();

        [Output(Guid = "280ebbb4-929c-424e-861c-f515a20b1913")]
        public readonly Slot<int> Count = new();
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

    [Fact]
    public void FailedChildPreservesSavedWiresAndEditsInBothInstances()
    {
        using var package = new Package();
        using var node = package.CreateSymbol<Node>();
        using var effect = package.CreateEffect(node);
        using var graph = package.CreateSymbol<Graph>();
        using var host = package.CreateSymbol<Host>();
        var a = graph.AddChild(node, Guid.NewGuid()).Id;
        var b = graph.AddChild(effect, Guid.NewGuid()).Id;
        var c = graph.AddChild(node, Guid.NewGuid()).Id;
        var mixer = graph.AddChild(node, Guid.NewGuid()).Id;
        var output = node.OutputDefinitions.Single().Id;
        Symbol.Connection Wire(Guid source) => new(source, output, mixer, node.InputDefinitions.Single().Id);
        var result = new Symbol.Connection(b, output, Guid.Empty, output);
        graph.Connections.AddRange([Wire(a), Wire(b), result, Wire(c)]);
        var left = host.AddChild(graph, Guid.NewGuid()).Id;
        var right = host.AddChild(graph, Guid.NewGuid()).Id;
        Assert.True(host.TryGetParentlessInstance(out var parent));
        var sibling = (Graph)parent.Children[left];
        var partial = (Node)sibling.Children[mixer];
        var healthy = (Node)parent.Children[right].Children[mixer];
        sibling.Children[b].DisposePackage(null);
        Assert.True(sibling.NeedsInternalReconnections);

        Effect.FailConstruction = true;
        try
        {
            parent.ReconnectChildren();
            Assert.False(sibling.Result.HasInputConnections);
            Assert.Equal(0f, sibling.Result.GetValue(null!));
            AssertSources([a, b, c], [a, c]);
            Assert.Equal([result, Wire(a), Wire(b), Wire(c)], SavedConnections(graph));

            graph.AddConnection(Wire(a), 2);
            AssertSources([a, b, a, c], [a, a, c]);
            graph.RemoveConnection(Wire(c), 3);
            AssertSources([a, b, a], [a, a]);
            graph.RemoveConnection(Wire(b), 1);
            AssertSources([a, a], [a, a]);
            graph.AddConnection(Wire(b), 0);
            AssertSources([b, a, a], [a, a]);
        }
        finally
        {
            Effect.FailConstruction = false;
        }

        Assert.True(sibling.Children.TryGetChildInstance(b, out var recovered));
        Assert.Same(recovered, sibling.Result.FirstConnection?.Parent);
        ((Node)recovered.Children.Values.Single()).Result.Value = 42;
        Assert.Equal(42f, sibling.Result.GetValue(null!));
        AssertSources([b, a, a], [b, a, a]);
        recovered.DisposePackage(null);
        Assert.True(sibling.NeedsInternalReconnections);
        parent.ReconnectChildren();
        graph.RemoveConnection(result);
        Assert.False(sibling.Result.HasInputConnections);
        graph.RemoveConnection(Wire(a), 1);
        AssertSources([b, a], [b, a]);

        void AssertSources(Guid[] expected, Guid[] bound)
        {
            Assert.Equal(expected, graph.Connections.Where(w => w.TargetParentOrChildId == mixer).Select(w => w.SourceParentOrChildId));
            Assert.Equal(expected, healthy.Layers.GetCollectedTypedInputs(true).Select(s => s.Parent.SymbolChildId));
            Assert.Equal(bound, partial.Layers.GetCollectedTypedInputs(true).Select(s => s.Parent.SymbolChildId));
        }
    }

    private static JObject Save(Symbol graph)
    {
        using var text = new StringWriter();
        using (var writer = new JsonTextWriter(text))
            SymbolJson.WriteSymbol(graph, writer);
        return JObject.Parse(text.ToString());
    }

    private static Symbol.Connection[] SavedConnections(Symbol graph)
    {
        using var saved = SymbolJson.ReadSymbolRoot(graph.Id, Save(graph), typeof(object), graph.SymbolPackage).Symbol!;
        return saved.Connections.ToArray();
    }

    [Fact]
    public void RepeatedWiresRecoverAfterSavingWithAFailedSource()
    {
        using var package = new Package();
        using var node = package.CreateSymbol<Node>();
        using var effect = package.CreateEffect(node);
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();
        var mixer = Guid.NewGuid();
        Guid[] original = [a, b, c, b];
        JObject saved;
        using (var graph = package.CreateSymbol<Graph>())
        {
            graph.AddChild(node, a);
            graph.AddChild(effect, b);
            graph.AddChild(node, c);
            graph.AddChild(node, mixer);
            foreach (var source in original)
                graph.Connections.Add(new Symbol.Connection(source, node.OutputDefinitions.Single().Id, mixer, node.InputDefinitions.Single().Id));

            Effect.FailConstruction = true;
            try
            {
                Assert.True(graph.TryGetParentlessInstance(out var live));
                Assert.Equal([a, c], Sources(live));
                saved = Save(graph);
            }
            finally
            {
                Effect.FailConstruction = false;
            }
        }

        var read = SymbolJson.ReadSymbolRoot(typeof(Graph).GUID, saved, typeof(Graph), package);
        using var reloaded = read.Symbol!;
        Assert.True(SymbolJson.TryReadAndApplySymbolChildren(read));
        Assert.True(reloaded.TryGetParentlessInstance(out var recovered));
        Assert.Equal(original, Sources(recovered));

        IEnumerable<Guid> Sources(Instance graph) => ((Node)graph.Children[mixer]).Layers.GetCollectedTypedInputs(true).Select(s => s.Parent.SymbolChildId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RestoringAnUnboundWirePreservesItsNeighbors(bool missingInput)
    {
        using var package = new Package();
        using var node = package.CreateSymbol<Node>();
        using var effect = package.CreateEffect(node);
        using var graph = package.CreateSymbol<Graph>();
        var mixer = graph.AddChild(node, Guid.NewGuid()).Id;
        var input = missingInput ? Guid.NewGuid() : node.InputDefinitions.Single().Id;
        var output = node.OutputDefinitions.Single().Id;
        Symbol.Connection Wire(Symbol source, Guid slot) => new(graph.AddChild(source, Guid.NewGuid()).Id, slot, mixer, input);
        var a = Wire(node, output);
        var b = Wire(effect, missingInput ? output : effect.OutputDefinitions.Single(o => o.ValueType == typeof(int)).Id);
        var c = Wire(node, output);
        graph.Connections.AddRange([a, b, c]);
        Assert.True(graph.TryGetParentlessInstance(out var live));
        var layers = ((Node)live.Children[mixer]).Layers;

        graph.RemoveConnection(b, 1);
        Assert.Equal([a, c], graph.Connections);
        graph.AddConnection(b, 1);
        Assert.Equal([a, b, c], SavedConnections(graph));

        // The same connection object can occupy two different rows.
        graph.AddConnection(b, 3);
        graph.AddConnection(a, 3);
        Assert.Equal([a, b, c, a, b], graph.Connections);
        graph.RemoveConnection(a, 3);
        Assert.Equal([a, b, c, b], graph.Connections);
        graph.RemoveChild(b.SourceParentOrChildId);
        Assert.Equal([a, c], graph.Connections);
        Assert.Equal(missingInput ? [] : new[] { a.SourceParentOrChildId, c.SourceParentOrChildId },
                     layers.GetCollectedTypedInputs(true).Select(s => s.Parent.SymbolChildId));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LoadedSingleInputConflictSurvivesUntilReplacement(bool missingFirst)
    {
        using var package = new Package();
        using var effect = package.CreateSymbol<Effect>();
        using var graph = package.CreateSymbol<Graph>();
        var source = graph.AddChild(effect, Guid.NewGuid()).Id;
        var target = graph.AddChild(effect, Guid.NewGuid()).Id;
        var input = effect.InputDefinitions.Single().Id;
        var output = effect.OutputDefinitions.Single(o => o.ValueType == typeof(float)).Id;
        var missing = new Symbol.Connection(Guid.NewGuid(), output, target, input);
        var incompatible = new Symbol.Connection(source, effect.OutputDefinitions.Single(o => o.ValueType == typeof(int)).Id, target, input);
        Symbol.Connection[] original = missingFirst ? [missing, incompatible] : [incompatible, missing];
        graph.Connections.AddRange(original);
        var child = new JObject { ["Id"] = missing.SourceParentOrChildId.ToString(), ["SymbolId"] = Guid.NewGuid().ToString() };
        var read = new SymbolJson.SymbolReadResult(graph, [new SymbolJson.JsonChildResult(child)], null);
        Assert.True(SymbolJson.TryReadAndApplySymbolChildren(read));
        Assert.True(graph.TryGetParentlessInstance(out var live));
        Assert.False(((Effect)live.Children[target]).Source.HasInputConnections);
        Assert.Equal(original, SavedConnections(graph));

        var replacement = new Symbol.Connection(source, output, target, input);
        graph.AddConnection(replacement);
        Assert.Equal([replacement], SavedConnections(graph));
        graph.RemoveConnection(replacement);
        graph.AddConnection(incompatible.Clone());
        Assert.Equal(original, SavedConnections(graph));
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
        graph.Connections.AddRange([Wire(a, mixer), Wire(b, mixer), Wire(a, Guid.Empty), Wire(b, other),
                                    Wire(a, mixer), Wire(b, mixer), Wire(a, other), Wire(other, mixer)]);

        var left = host.AddChild(graph, Guid.NewGuid()).Id;
        var right = host.AddChild(graph, Guid.NewGuid()).Id;
        Assert.True(host.TryGetParentlessInstance(out var parent));
        var siblings = new[] { parent.Children[left], parent.Children[right] };

        // A missing composition output isn't the child input with the same ID.
        graph.AddConnection(Wire(a, b));
        Assert.Contains(Wire(a, Guid.Empty), graph.Connections);
        graph.RemoveConnection(Wire(a, Guid.Empty));

        // A and B share an output ID. Removing B's outputs must keep the wire from A to B.
        var type = package.AssemblyInformation.OperatorTypeInfo[effect.Id];
        type.Outputs.Clear();
        effect.UpdateInstanceType(true);
        Assert.True(Assert.Single(effect.Connections).IsConnectedToSymbolInput);
        Assert.Equal([Wire(a, mixer), Wire(a, mixer), Wire(a, other), Wire(other, mixer), Wire(a, b)], graph.Connections);

        // B now has no outputs and its parent is pending reload.
        graph.UpdateTypeWithoutUpdatingDefinitionsOrInstances(typeof(Graph), package);
        type.Inputs.Clear();
        effect.UpdateInstanceType(true);
        Assert.Empty(effect.Connections);
        Assert.Equal([Wire(a, mixer), Wire(a, mixer), Wire(a, other), Wire(other, mixer)], graph.Connections);
        AssertSources(mixer, a, a, other);
        AssertSources(other, a);

        Assert.Equal([Wire(a, mixer), Wire(a, mixer), Wire(other, mixer)], SavedConnections(graph).Where(c => c.TargetParentOrChildId == mixer));

        graph.AddConnection(new Symbol.Connection(a, output, Guid.Empty, output));
        var result = ((Graph)siblings[0]).Result;
        Assert.True(result.HasInputConnections);
        graph.RemoveChild(a);
        Assert.False(result.HasInputConnections);
        Assert.Equal(0f, result.GetValue(null!));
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
}
