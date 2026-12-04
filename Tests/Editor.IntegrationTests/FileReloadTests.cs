using System.IO;
using Newtonsoft.Json.Linq;
using TiXL.DebugClient;
using Xunit;

namespace Editor.IntegrationTests;

/// <summary>
/// An unchanged file path must still reload when the file behind it is rewritten — including files outside the
/// project, which no package watcher covers. Uses the texture's shape as the observable, so no image compare.
/// </summary>
[Collection("Editor")]
public sealed class FileReloadTests(EditorFixture editor)
{
    [Fact]
    public void LoadImage_PicksUpRewrittenExternalFile()
    {
        var client = editor.Client;
        editor.OpenPlayground();

        var repoRoot = FindRepoRoot();
        var source = Path.Combine(Path.GetTempPath(), "tixl-watch-probe.png");
        File.Copy(Path.Combine(repoRoot, "Operators/Lib/Assets/images/basic/white.png"), source, true);

        var loadImage = client.AddOp("LoadImage", posX: -400);
        try
        {
            client.SetInput(loadImage, "Path", JValue.CreateString(source));
            client.PumpFrames(20);

            var before = ReadTexture(client, loadImage);
            Assert.Equal(8, before["width"]!.Value<int>());

            File.Copy(Path.Combine(repoRoot, "Operators/Lib/Assets/images/font-6x6px.png"), source, true);

            // The file watcher debounces ~0.4 s of wall time, so pump with real delays.
            for (var i = 0; i < 25; i++)
            {
                Thread.Sleep(100);
                client.PumpFrames(1);
            }

            var after = ReadTexture(client, loadImage);
            Assert.Equal(96, after["width"]!.Value<int>());
        }
        finally
        {
            client.DeleteOp(loadImage);
            File.Delete(source);
        }
    }

    private static JObject ReadTexture(DebugProtocolClient client, Guid childId)
    {
        var result = client.Call("getOutput", new { childId, outputName = "Texture", update = true }).Require("getOutput");
        return (JObject)result["value"]!;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Operators/Lib/Assets")))
                return dir.FullName;

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Can't locate the repository root");
    }
}
