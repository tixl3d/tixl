using System.Text;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Editor.IntegrationTests;

[Collection("Editor")]
public sealed class DataPointConverterTests(EditorFixture editor)
{
    [Fact]
    public void ConnectedConvert_ReloadsOnRisingEdgesAndClearsFailedLoads()
    {
        editor.OpenPlayground();
        var client = editor.Client;
        var trigger = client.AddOp("Boolean");
        var op = client.AddOp("DataPointConverter", posX: 250);
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            // External files have no project watcher: only the trigger can reload this path.
            var csv = Path.Combine(folder.FullName, "points.csv");
            File.WriteAllText(csv, "Position X\n1");
            client.ConnectOps(trigger, "Result", op, "Convert");
            client.SetInput(op, "FilePath", csv);
            Assert.Equal(1, PointCount());

            File.WriteAllText(csv, "Position X\n\"unclosed");
            client.SetInput(trigger, "BoolValue", true);
            Assert.Null(PointCount());

            File.WriteAllText(csv, "Position X\n1\n2");
            Assert.Null(PointCount());
            client.SetInput(trigger, "BoolValue", false);
            Assert.Null(PointCount());
            client.SetInput(trigger, "BoolValue", true);
            Assert.Equal(2, PointCount());
        }
        finally
        {
            client.DeleteOp(op);
            client.DeleteOp(trigger);
            folder.Delete(recursive: true);
        }

        int? PointCount()
        {
            var output = client.Call("getOutput", new { childId = op, update = true }).Require("getOutput");
            return (output["value"] as JObject)?.Value<int>("elementCount");
        }
    }

    [Fact]
    public void QuotedCsv_RemapsAndRoundTripsThroughJson()
    {
        editor.OpenPlayground();
        var client = editor.Client;
        var op = client.AddOp("DataPointConverter");
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var csv = Path.Combine(folder.FullName, "points.csv");
            File.WriteAllText(csv, "Position X,label,Red,Rotation X,Rotation W,F2\n"
                                   + "7,\"front, \"\"left\"\"\nside\",128,1,2,3\n"
                                   + "NaN,b,0,1,NaN,NaN\n", Encoding.UTF8);
            client.SetInput(op, "FilePath", csv);
            client.SetInput(op, "ColorIsZeroTo255", true);

            var points = Export("first.json");
            Assert.Equal(2, points.Count);
            Assert.Equal(7, points[0]["Position"]!["X"]!.Value<float>());
            Assert.Equal(128f / 255, points[0]["Color"]!["X"]!.Value<float>(), 6);
            Assert.Equal(1, points[0]["Color"]!["W"]!.Value<float>());
            Assert.Equal(2, points[0]["Orientation"]!["W"]!.Value<float>());
            Assert.Equal(3, points[0]["F2"]!.Value<float>());
            Assert.Equal(0, points[1]["Position"]!["X"]!.Value<float>());
            Assert.Equal(1, points[1]["Orientation"]!["W"]!.Value<float>());
            Assert.Equal(1, points[1]["F2"]!.Value<float>());

            client.SetInput(op, "ColorIsZeroTo255", false);
            client.SetInput(op, "FilePath", Path.Combine(folder.FullName, "first.json"));
            Assert.True(JToken.DeepEquals(points, Export("second.json")));

            client.SetInput(op, "ColorR", "");
            Assert.Equal(1, Export("unmapped.json")[0]["Color"]!["X"]!.Value<float>());
        }
        finally
        {
            client.DeleteOp(op);
            folder.Delete(recursive: true);
        }

        JArray Export(string name)
        {
            var path = Path.Combine(folder.FullName, name);
            client.SetInput(op, "ExportFilePath", path);
            client.SetInput(op, "Export", false);
            client.Call("getOutput", new { childId = op, update = true }).Require("getOutput");
            client.SetInput(op, "Export", true);
            client.Call("getOutput", new { childId = op, update = true }).Require("getOutput");
            return JArray.Parse(File.ReadAllText(path));
        }
    }
}
