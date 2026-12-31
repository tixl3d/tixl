using Newtonsoft.Json.Linq;
using Xunit;

namespace Editor.IntegrationTests;

[Collection("Editor")]
public sealed class FileReloadTests(EditorFixture editor)
{
    [Fact]
    public void LoadImage_PicksUpRewrittenExternalFile()
    {
        const string images = "Operators/Lib/Assets/images";
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !Directory.Exists(Path.Combine(root.FullName, images)))
            root = root.Parent;
        Assert.NotNull(root);

        editor.OpenPlayground();
        var client = editor.Client;
        var view = client.Call("getContext", new { }).Require("getContext")["outputView"];
        var pinned = view?["isPinned"]?.Value<bool>() == true ? view["childId"]?.Value<string>() : null;
        var source = Path.Combine(Path.GetTempPath(), $"tixl-{Guid.NewGuid():N}.png");
        var childId = client.AddOp("LoadImage");
        try
        {
            client.SetInput(childId, "Path", source);
            // A saved output pin prevents selection from evaluating the image.
            if (pinned != null)
            {
                client.Pin(childId);
            }
            else
            {
                client.Select(childId);
            }
            var missing = client.Call("getOutput", new { childId, outputName = "Texture", update = true }).Require("getOutput");
            Assert.Equal(JTokenType.Null, missing["value"]?.Type);
            File.Copy(Path.Combine(root.FullName, images, "basic/white.png"), source);
            WaitForWidth(8);
            File.Copy(Path.Combine(root.FullName, images, "font-6x6px.png"), source, true);
            WaitForWidth(96);
        }
        finally
        {
            client.DeleteOp(childId);
            File.Delete(source);
            if (pinned != null)
                client.Pin(Guid.Parse(pinned));
        }

        void WaitForWidth(int width)
        {
            Assert.True(SpinWait.SpinUntil(() =>
            {
                client.PumpFrames(3);
                var output = client.Call("getOutput", new { childId, outputName = "Texture" }).Require("getOutput");
                return output.SelectToken("value.width")?.Value<int>() == width;
            }, 4000), $"Expected a {width}px wide texture");
        }
    }
}
