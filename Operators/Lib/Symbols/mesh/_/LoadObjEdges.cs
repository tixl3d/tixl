using T3.Core.Rendering;
using T3.Core.Resource;

namespace Lib.mesh.@_;

[Guid("dd3d7e16-f33e-4fb0-89c6-4d8cbc9d702f")]
internal sealed class LoadObjEdges : Instance<LoadObjEdges>, IDescriptiveFilename
{
    [Output(Guid = "C0D0420D-84E6-4C57-8E88-D2B04DB26B89")]
    public readonly Slot<StructuredList> Data = new();

    public LoadObjEdges()
    {
        Data.UpdateAction += Update;
        _meshResource = new Resource<ObjMesh>(Path, TryLoadMesh, allowDisposal: false);
        _meshResource.AddDependentSlots(Data);
    }

    private void Update(EvaluationContext context)
    {
        var mesh = _meshResource.GetValue(context);
        if (mesh == null)
            return;

        // The resource replaces its value on a file change, so a new instance also means new file contents.
        if (!ReferenceEquals(mesh, _lastMesh))
        {
            BuildEdgePoints(mesh);
            _lastMesh = mesh;
        }

        Data.Value = _pointList;
    }

    private void BuildEdgePoints(ObjMesh mesh)
    {
        var hashSet = new HashSet<uint>();

        foreach (var f in mesh.Faces)
        {
            InsertVertexPair((uint)f.V0, (uint)f.V1);
            InsertVertexPair((uint)f.V1, (uint)f.V2);
            InsertVertexPair((uint)f.V2, (uint)f.V0);
        }

        void InsertVertexPair(uint from, uint to)
        {
            if (from < to)
            {
                (@from, to) = (to, @from);
            }

            var combined = (to << 16) + from;
            hashSet.Add(combined);
        }

        var count = hashSet.Count;
        _pointList.SetLength(count * 3);

        var index = 0;
        foreach (var pair in hashSet)
        {
            var fromIndex = pair & 0xffff;
            var toIndex = pair >> 16;

            if (fromIndex < 0 || fromIndex > _pointList.TypedElements.Length - 1
                              || toIndex < 0 || toIndex > _pointList.TypedElements.Length - 1)
            {
                Log.Warning($"Skipping invalid line indices {fromIndex} / {toIndex}");
                continue;
            }

            var pFrom = mesh.Positions[(int)fromIndex];
            _pointList.TypedElements[index] = new Point()
                                                  {
                                                      Position = new Vector3(pFrom.X, pFrom.Y, pFrom.Z),
                                                      Orientation = Quaternion.Identity,
                                                      F1 = 1
                                                  };
            index++;

            var pTo = mesh.Positions[(int)toIndex];
            _pointList.TypedElements[index] = new Point()
                                                  {
                                                      Position = new Vector3(pTo.X, pTo.Y, pTo.Z),
                                                      Orientation = Quaternion.Identity,
                                                      F1 = 1
                                                  };
            index++;

            _pointList.TypedElements[index] = Point.Separator();
            index++;
        }
    }

    private bool TryLoadMesh(FileResource file, ObjMesh currentValue, out ObjMesh newValue, out string failureReason)
    {
        if (!ObjMesh.TryLoadFromFile(file.AbsolutePath, out var mesh))
        {
            newValue = null;
            failureReason = $"Can't read file {file.AbsolutePath}";
            return false;
        }

        newValue = mesh;
        failureReason = null;
        return true;
    }

    public InputSlot<string> SourcePathSlot => Path;

    private readonly StructuredList<Point> _pointList = new(10);
    private readonly Resource<ObjMesh> _meshResource;

    private ObjMesh _lastMesh;

    [Input(Guid = "b6932cbd-e6b6-447b-b416-701326227864")]
    public readonly InputSlot<string> Path = new();
}
