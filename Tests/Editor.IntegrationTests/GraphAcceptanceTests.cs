using Newtonsoft.Json.Linq;
using Xunit;

namespace Editor.IntegrationTests;

/// <summary>
/// The debug-protocol plan's Phase 3 acceptance criterion: create ops, connect them,
/// change a parameter, screenshot, undo - app never touched by hand. Runs in the
/// _agentTests playground and leaves it at its baseline.
/// </summary>
[Collection("Editor")]
public sealed class GraphAcceptanceTests(EditorFixture editor)
{
    [Fact]
    public void BuildRenderRecolorUndo_RoundTrips()
    {
        var client = editor.Client;
        var baseline = editor.OpenPlayground();
        var baselineLogSeq = client.GetLatestLogSeq();

        // Build CubeMesh -> DrawMesh
        var cube = client.AddOp("CubeMesh");
        var draw = client.AddOp("DrawMesh", posX: 250);
        client.ConnectOps(cube, "Data", draw, "Mesh");

        var state = client.GetGraphState();
        Assert.Equal(baseline.Children + 2, state["children"]!.Count());
        Assert.Contains(state["connections"]!,
                        c => c["sourceParentOrChildId"]!.Value<string>() == cube.ToString()
                             && c["targetParentOrChildId"]!.Value<string>() == draw.ToString());

        // Render and capture
        client.Pin(draw);
        client.PumpFrames(30);
        var shotDir = Path.Combine(Path.GetTempPath(), "tixl-debug");
        Directory.CreateDirectory(shotDir);
        var shot1 = Path.Combine(shotDir, "test-cube-default.png");
        var shot2 = Path.Combine(shotDir, "test-cube-red.png");
        client.Screenshot(shot1);
        client.PumpFrames(10);
        Assert.True(new FileInfo(shot1).Length > 2000, "first screenshot should have content");

        // Recolor must alter the image
        client.SetVector4Input(draw, "Color", 1f, 0.2f, 0.1f, 1f);
        client.PumpFrames(15);
        client.Screenshot(shot2);
        client.PumpFrames(10);
        Assert.False(File.ReadAllBytes(shot1).AsSpan().SequenceEqual(File.ReadAllBytes(shot2)),
                     "parameter change should alter the rendered image");

        // Undo everything back to the baseline
        for (var i = 0; i < 10; i++)
        {
            state = client.GetGraphState();
            if (state["children"]!.Count() == baseline.Children
                && state["connections"]!.Count() == baseline.Connections)
                break;

            client.Undo();
            client.PumpFrames(3);
        }

        state = client.GetGraphState();
        Assert.Equal(baseline.Children, state["children"]!.Count());
        Assert.Equal(baseline.Connections, state["connections"]!.Count());

        // No errors logged along the way
        var errors = client.GetLogTail(sinceSeq: baselineLogSeq, minLevel: "error");
        Assert.True(errors.Count == 0, "errors during run: " + string.Join(" | ", errors.Select(e => e["message"])));
    }

    [Fact]
    public void AddOp_UnknownSymbol_ReturnsNotFound()
    {
        editor.OpenPlayground();
        var response = editor.Client.Call("addOp", new { symbolName = "DefinitelyNoSuchOperator" });
        Assert.False(response.Ok);
        Assert.Equal("NOT_FOUND", response.ErrorCode);
    }

    [Fact]
    public void DisconnectSelection_RestoresRepeatedWiresInOrder()
    {
        var client = editor.Client;
        var baseline = editor.OpenPlayground();
        try
        {
            var a = client.AddOp("CheckerBoard");
            var b = client.AddOp("RadialGradient", posY: 200);
            var c = client.AddOp("NGon", posY: 400);
            var mixer = client.AddOp("BlendImages", posX: 250);
            Guid[] original = [a, b, c, b];
            for (var i = 0; i < original.Length; i++)
                client.Call("connect", new { sourceChildId = original[i], targetChildId = mixer, targetInput = "Input", multiInputIndex = i })
                      .Require("connect");

            editor.OpenPlayground();
            client.Select(b);
            client.PumpFrames(2);
            AssertOrder(original);
            client.Call("disconnectSelection").Require("disconnectSelection");
            AssertOrder(a, c);
            client.Undo();
            AssertOrder(original);
            client.Call("redo").Require("redo");
            AssertOrder(a, c);
            client.Undo();
            AssertOrder(original);

            void AssertOrder(params Guid[] expected)
            {
                var state = client.GetGraphState();
                Assert.Equal(baseline.Children + 4, state["children"]!.Count());
                var sources = state["connections"]!.Where(w => w["targetParentOrChildId"]!.Value<string>() == mixer.ToString())
                                                   .Select(w => Guid.Parse(w["sourceParentOrChildId"]!.Value<string>()!));
                Assert.Equal(expected, sources);
            }
        }
        finally
        {
            var state = client.GetGraphState();
            for (var i = 0; i < 9 && state["children"]!.Count() > baseline.Children; i++)
            {
                client.Undo();
                state = client.GetGraphState();
            }
            Assert.Equal(baseline.Children, state["children"]!.Count());
            Assert.Equal(baseline.Connections, state["connections"]!.Count());
        }
    }

    [Fact]
    public void SetInput_ByName_IsCaseInsensitive()
    {
        var client = editor.Client;
        var baseline = editor.OpenPlayground();
        var cube = client.AddOp("CubeMesh");
        try
        {
            client.SetInput(cube, "scale", JToken.FromObject(2.0f));
        }
        finally
        {
            // Undo the set-input (if it succeeded) and the add.
            var state = client.GetGraphState();
            for (var i = 0; i < 4 && state["children"]!.Count() > baseline.Children; i++)
            {
                client.Undo();
                state = client.GetGraphState();
            }
        }
    }
}
