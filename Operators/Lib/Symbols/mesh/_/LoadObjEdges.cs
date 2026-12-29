using Lib.Utils;
using T3.Core.Rendering;

namespace Lib.mesh.@_;

[Guid("dd3d7e16-f33e-4fb0-89c6-4d8cbc9d702f")]
internal sealed class LoadObjEdges : Instance<LoadObjEdges>, IDescriptiveFilename, IStatusProvider
{
    [Output(Guid = "C0D0420D-84E6-4C57-8E88-D2B04DB26B89")]
    public readonly Slot<StructuredList> Data = new();

    public LoadObjEdges()
    {
        _edges = new Resource<StructuredList<Point>>(Path, TryLoadEdges, allowDisposal: false) { CheckUnwatchedFilesOnUpdate = true };
        _edges.AddDependentSlots(Data);
        Data.UpdateAction += Update;
    }

    private void Update(EvaluationContext context)
    {
        if (!_edges.TryGetValue(context, out var edges) && !string.IsNullOrWhiteSpace(Path.Value))
        {
            _status.ReportFailure(this, Path.Value);
            return;
        }

        Data.Value = edges;
        _status.Clear(this);
    }

    private static bool TryLoadEdges(FileResource file, StructuredList<Point> currentValue,
                                     out StructuredList<Point> newValue, out string failureReason)
    {
        if (ObjMesh.LoadFromFile(file.AbsolutePath) is { } mesh)
        {
            var hashSet = new HashSet<(int From, int To)>();

            foreach (var f in mesh.Faces)
            {
                InsertVertexPair(f.V0, f.V1);
                InsertVertexPair(f.V1, f.V2);
                InsertVertexPair(f.V2, f.V0);
            }

            void InsertVertexPair(int from, int to)
            {
                hashSet.Add(from < to ? (to, from) : (from, to));
            }

            newValue = new StructuredList<Point>(hashSet.Count * 3);
            var index = 0;
            foreach (var pair in hashSet)
            {
                newValue.TypedElements[index++] = new Point { Position = mesh.Positions[pair.From] };
                newValue.TypedElements[index++] = new Point { Position = mesh.Positions[pair.To] };
                newValue.TypedElements[index++] = Point.Separator();
            }

            failureReason = null;
            return true;
        }

        newValue = null;
        failureReason = "Failed to extract edges from OBJ";
        return false;
    }

    public InputSlot<string> SourcePathSlot => Path;

    [Input(Guid = "b6932cbd-e6b6-447b-b416-701326227864")]
    public readonly InputSlot<string> Path = new();

    IStatusProvider.StatusLevel IStatusProvider.GetStatusLevel() => _status.Level;
    string IStatusProvider.GetStatusMessage() => _status.Message;

    private FileLoadStatus _status;
    private readonly Resource<StructuredList<Point>> _edges;
}
