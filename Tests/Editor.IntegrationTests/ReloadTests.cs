using Newtonsoft.Json.Linq;
using Xunit;

namespace Editor.IntegrationTests;

/// <summary>
/// Verifies the edit -> reload -> compile-errors-or-proceed loop against the
/// hot-reloadable _agentTests project.
/// </summary>
[Collection("Editor")]
public sealed class ReloadTests(EditorFixture editor)
{
    [Fact]
    public void Reload_BrokenSourceReportsErrors_FixedSourceSucceeds()
    {
        var sourcePath = EditorFixture.FindPlaygroundSourceFile();
        var original = File.ReadAllText(sourcePath);
        try
        {
            File.WriteAllText(sourcePath, original + "\nthis is not valid C#\n");
            var broken = editor.Client.Reload(EditorFixture.PlaygroundProject);
            Assert.False(broken.Ok);
            Assert.Equal("COMPILE_FAILED", broken.ErrorCode);
            Assert.Contains("error CS", broken.ErrorDetail);
        }
        finally
        {
            File.WriteAllText(sourcePath, original);
        }

        var fixedResult = editor.Client.Reload(EditorFixture.PlaygroundProject);
        Assert.True(fixedResult.Ok, $"recompile after restore failed: {fixedResult.ErrorDetail}");
        Assert.True(fixedResult.Result!["durationSeconds"]!.Value<double>() > 0);
    }

    [Fact]
    public void CachedImage_RefreshesFallbackAndRecoversOnSave()
    {
        editor.OpenPlayground();
        var client = editor.Client;
        var projects = client.Call("getPaths", new { }).Require("getPaths")["projects"]!.Value<string>()!;
        var project = Path.Combine(projects, EditorFixture.PlaygroundProject);
        var package = System.Xml.Linq.XDocument.Load(Path.Combine(project, "_agentTests.csproj")).Descendants("RootNamespace").Single().Value;
        var fallback = Path.Combine(project, "Assets", $"fallback-{Guid.NewGuid():N}.png");
        var selected = Path.Combine(project, "Assets", $"selected-{Guid.NewGuid():N}.png");
        var white = Path.Combine(AppContext.BaseDirectory, "white.png");
        var view = client.Call("getContext", new { }).Require("getContext")["outputView"];
        var pinned = view?["isPinned"]?.Value<bool>() == true ? view["childId"]?.Value<string>() : null;
        var childId = client.AddOp("LoadImage");
        try
        {
            File.WriteAllText(selected, "invalid PNG");
            File.Copy(white, fallback);
            client.SetInput(childId, "CacheResources", true);
            client.SetInput(childId, "Path", $"{package}:{Path.GetFileName(fallback)}");
            if (pinned != null)
                client.Pin(childId);
            else
                client.Select(childId);

            // Only force the initial load while the project watcher indexes the new files.
            WaitForImage(8, null, update: true);
            client.SetInput(childId, "Path", $"{package}:{Path.GetFileName(selected)}");
            WaitForImage(8, selected);
            File.Copy(Path.Combine(AppContext.BaseDirectory, "font-6x6px.png"), fallback, true);
            WaitForImage(96, selected);
            File.Copy(white, selected, true);
            WaitForImage(8, null);
        }
        finally
        {
            File.Delete(fallback);
            File.Delete(selected);
            client.DeleteOp(childId);
            if (pinned != null)
                client.Pin(Guid.Parse(pinned));
        }

        void WaitForImage(int width, string? failed, bool update = false)
        {
            Assert.True(SpinWait.SpinUntil(() =>
            {
                client.PumpFrames(3);
                var output = client.Call("getOutput", new { childId, outputName = "Texture", update }).Require("getOutput");
                var child = client.GetGraphState()["children"]!.Single(c => c["childId"]!.Value<string>() == childId.ToString());
                var error = child["statusMessage"]?.Value<string>();
                return output.SelectToken("value.width")?.Value<int>() == width
                       && (failed == null ? error == null : error?.Contains(Path.GetFileName(failed)) == true);
            }, 5000), $"Expected {width}px and error for {failed ?? "no file"}");
        }
    }

    [Fact]
    public void Reload_UnknownProject_ReturnsNotFound()
    {
        var response = editor.Client.Reload("DefinitelyNoSuchProject");
        Assert.False(response.Ok);
        Assert.Equal("NOT_FOUND", response.ErrorCode);
    }
}
