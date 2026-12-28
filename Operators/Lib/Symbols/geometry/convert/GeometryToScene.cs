#nullable enable
using Lib.Utils;
using LibTessDotNet;
using T3.Core.Rendering;
using T3.Core.Rendering.Material;

namespace Lib.geometry.convert;

/// <summary>
/// Compiles a Geometry into a scene with one draw call per material: triangles are sorted by the MaterialIndex of their
/// face into index buffers that share one vertex buffer. Faces without a material come first and have no material in the
/// scene, so [DrawScene] uses the one of the context.
/// </summary>
[Guid("e07c3b91-58fa-4d26-b4e9-16a2d8f5073c")]
[ExportDependencies("LibTessDotNet.dll", "CDT.Core.dll")]
internal sealed class GeometryToScene : Instance<GeometryToScene>, IStatusProvider
{
    [Output(Guid = "7b1d60e4-c92a-4f38-a5d7-0e83fb46c91d")]
    public readonly Slot<SceneSetup> Scene = new();

    public GeometryToScene()
    {
        Scene.UpdateAction = Update;
        _root.Name = "Geometry";
        _scene.RootNodes.Add(_root);
        Scene.Value = _scene;
    }

    private void Update(EvaluationContext context)
    {
        // Materials are often animated, which must not compile the mesh again
        var needsRebuild = Geometry.DirtyFlag.IsDirty || FillCurves.DirtyFlag.IsDirty;
        var geometry = Geometry.GetValue(context);
        var fillsCurves = FillCurves.GetValue(context);

        _materials.Clear();
        var materialInputs = Materials.GetCollectedTypedInputs();
        for (var index = 0; index < materialInputs.Count; index++)
            _materials.Add(materialInputs[index].GetValue(context));

        Materials.DirtyFlag.Clear();

        if (needsRebuild || _groups.Count != _materials.Count + 1)
            Rebuild(geometry, fillsCurves);

        _scene.Dispatches.Clear();
        _root.ChildNodes.Clear();
        for (var index = 0; index < _groups.Count; index++)
        {
            var group = _groups[index];
            if (group.Triangles.Length == 0)
                continue;

            var material = index > 0 ? _materials[index - 1] : null;
            group.Dispatch.Material = material;
            group.Node.Name = string.IsNullOrEmpty(material?.Name) ? group.DefaultName : material.Name;
            _scene.Dispatches.Add(group.Dispatch);
            _root.ChildNodes.Add(group.Node);
        }

        Scene.Value = _scene;
    }

    private void Rebuild(Geometry? geometry, bool fillsCurves)
    {
        _statusMessage = string.Empty;
        while (_groups.Count > _materials.Count + 1)
        {
            _groups[^1].Indices?.Dispose();
            _groups.RemoveAt(_groups.Count - 1);
        }

        while (_groups.Count < _materials.Count + 1)
            _groups.Add(new MaterialGroup(_groups.Count == 0 ? "Context material" : $"Material {_groups.Count - 1}"));

        foreach (var group in _groups)
            group.TriangleCount = 0;

        if (geometry == null)
        {
            AllocateTriangles();
            return;
        }

        var hasMaterials = GeometryMaterialWriter.Find(geometry) != null;
        _materialWriter.Begin(geometry);
        var source = _materialWriter.Output;
        _compiler.Compile(source, relativeToPartPivots: false);
        var hasFill = fillsCurves && CurveSolidBuilder.HasClosedCurves(source);
        if (hasFill)
        {
            _fillBuilder.FillFlat(source, FillTolerance, weight: 0, WindingRule.NonZero, _filled, skipPartsWithPolygons: true);
            _fillCompiler.Compile(_filled, relativeToPartPivots: false);
        }

        var highestIndex = CountTriangles(_compiler, source);
        if (hasFill)
            highestIndex = Math.Max(highestIndex, CountTriangles(_fillCompiler, _filled));

        AllocateTriangles();
        CopyTriangles(_compiler, source, 0);
        if (hasFill)
            CopyTriangles(_fillCompiler, _filled, _compiler.Vertices.Length);

        UploadBuffers(hasFill);

        if (_compiler.Triangles.Length == 0 && (!hasFill || _fillCompiler.Triangles.Length == 0))
        {
            if (geometry.PrimitiveCount > 0)
                _statusMessage = "The geometry has no polygons and no closed curves to fill. Close the curves, or extrude them with [ExtrudeCurves].";
        }
        else if (_materials.Count == 0)
        {
            _statusMessage = "No Materials are connected, so every face is drawn with the context material.";
        }
        else if (highestIndex >= _materials.Count)
        {
            _statusMessage = $"Some faces use material {highestIndex}, but the last connected one is {_materials.Count - 1}. They are drawn with the context material.";
        }
        else if (!hasMaterials)
        {
            _statusMessage = "The geometry doesn't use the materials yet. Assign them to its faces with [SetGeometryMaterial].";
        }
    }

    /** Returns the highest index in use, which can be one without a material. */
    private int CountTriangles(GeometryMeshCompiler compiler, Geometry geometry)
    {
        var starts = compiler.PrimitiveTriangleStarts;
        var highestIndex = GeometryAttributeNames.NoMaterial;
        geometry.Attributes.TryGet<int>(GeometryAttributeNames.MaterialIndex, AttributeDomain.Primitive, out var indices);
        for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
        {
            var count = starts[primitive + 1] - starts[primitive];
            if (count == 0)
                continue;

            var materialIndex = indices.Values[primitive];
            highestIndex = Math.Max(highestIndex, materialIndex);
            GetGroup(materialIndex).TriangleCount += count;
        }

        return highestIndex;
    }

    /** Sizes the groups to their counts, which then start over as write positions. */
    private void AllocateTriangles()
    {
        foreach (var group in _groups)
        {
            if (group.Triangles.Length != group.TriangleCount)
                group.Triangles = new Int3[group.TriangleCount];

            group.TriangleCount = 0;
        }
    }

    private void CopyTriangles(GeometryMeshCompiler compiler, Geometry geometry, int vertexOffset)
    {
        var starts = compiler.PrimitiveTriangleStarts;
        var triangles = compiler.Triangles;
        geometry.Attributes.TryGet<int>(GeometryAttributeNames.MaterialIndex, AttributeDomain.Primitive, out var indices);
        for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
        {
            if (starts[primitive + 1] == starts[primitive])
                continue;

            var group = GetGroup(indices.Values[primitive]);
            for (var index = starts[primitive]; index < starts[primitive + 1]; index++)
            {
                var triangle = triangles[index];
                group.Triangles[group.TriangleCount++] = new Int3(triangle.X + vertexOffset, triangle.Y + vertexOffset, triangle.Z + vertexOffset);
            }
        }
    }

    /** The first group collects the faces without a material and those whose material isn't connected. */
    private MaterialGroup GetGroup(int materialIndex)
    {
        return _groups[materialIndex >= 0 && materialIndex < _materials.Count ? materialIndex + 1 : 0];
    }

    private void UploadBuffers(bool hasFill)
    {
        var vertices = _compiler.Vertices;
        if (hasFill)
        {
            var vertexCount = _compiler.Vertices.Length + _fillCompiler.Vertices.Length;
            if (_mergedVertices.Length != vertexCount)
                _mergedVertices = new PbrVertex[vertexCount];

            Array.Copy(_compiler.Vertices, _mergedVertices, _compiler.Vertices.Length);
            Array.Copy(_fillCompiler.Vertices, 0, _mergedVertices, _compiler.Vertices.Length, _fillCompiler.Vertices.Length);
            vertices = _mergedVertices;
        }

        if (vertices.Length == 0)
            return;

        ResourceManager.SetupBufferWithViews(vertices, ref _vertexBuffer);
        foreach (var group in _groups)
        {
            if (group.Triangles.Length == 0)
                continue;

            ResourceManager.SetupBufferWithViews(group.Triangles, ref group.Indices);
            group.Mesh.VertexBuffer = _vertexBuffer!;
            group.Mesh.IndicesBuffer = group.Indices!;
            group.Dispatch.MeshBuffers = group.Mesh;
            group.Dispatch.VertexCount = group.Triangles.Length * 3;
        }
    }

    /** The scene isn't disposed itself, because that would dispose the materials, which belong to other operators. */
    protected override void Dispose(bool isDisposing)
    {
        if (!isDisposing)
            return;

        _scene.Dispatches.Clear();
        _vertexBuffer?.Dispose();
        foreach (var group in _groups)
            group.Indices?.Dispose();
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return _statusMessage.Length > 0 ? IStatusProvider.StatusLevel.Warning : IStatusProvider.StatusLevel.Success;
    }

    public string GetStatusMessage() => _statusMessage;

    /** Everything drawn with the same material. */
    private sealed class MaterialGroup(string defaultName)
    {
        public readonly string DefaultName = defaultName;
        public readonly SceneSetup.SceneNode Node = new() { CombinedTransform = Matrix4x4.Identity };
        public readonly SceneSetup.SceneDrawDispatch Dispatch = new() { CombinedTransform = Matrix4x4.Identity, Scale = Vector3.One };
        public readonly MeshBuffers Mesh = new();
        public BufferWithViews? Indices;
        public Int3[] Triangles = [];
        public int TriangleCount;
    }

    /** Flattening tolerance of the built-in fill, as in [GeometryToMesh]. */
    private const float FillTolerance = 0.002f;

    private readonly SceneSetup _scene = new();
    private readonly SceneSetup.SceneNode _root = new() { CombinedTransform = Matrix4x4.Identity };
    private readonly List<PbrMaterial?> _materials = [];
    private readonly List<MaterialGroup> _groups = [];
    private readonly GeometryMaterialWriter _materialWriter = new();
    private readonly GeometryMeshCompiler _compiler = new();
    private readonly CurveSolidBuilder _fillBuilder = new() { CarryVertexAttributes = true };
    private readonly GeometryMeshCompiler _fillCompiler = new();
    private readonly Geometry _filled = new();
    private PbrVertex[] _mergedVertices = [];
    private BufferWithViews? _vertexBuffer;
    private string _statusMessage = string.Empty;

    [Input(Guid = "2e96fd08-7c41-4b5a-8d30-f1b7a5e6c284")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "9ab4c713-06e8-4f2d-b95c-3d71e8f0a642")]
    public readonly MultiInputSlot<PbrMaterial> Materials = new();

    [Input(Guid = "d51a82f6-3b9e-4c07-a864-9f20c6d7e1b5")]
    public readonly InputSlot<bool> FillCurves = new();
}
