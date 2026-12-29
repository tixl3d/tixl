using Lib.Utils;
using SharpGLTF.Schema2;
using T3.Core.Rendering;
using T3.Core.Utils.Math3d;

namespace Lib.mesh.@_;

[Guid("92b18d2b-1022-488f-ab8e-a4dcca346a23")]
internal sealed class LoadGltf : Instance<LoadGltf>, IDescriptiveFilename, IStatusProvider
{
    [Output(Guid = "47588d3a-28fe-4417-9ffc-2e79e59d2540")]
    public readonly Slot<MeshBuffers> Data = new();

    public LoadGltf()
    {
        // The output owns the buffers so a failed reload can keep the previous mesh visible.
        _meshResource = new Resource<MeshBuffers>(Path, TryLoadMesh, allowDisposal: false) { CheckUnwatchedFilesOnUpdate = true };
        _meshResource.AddDependentSlots(Data);
        Data.UpdateAction += Update;
    }

    private void Update(EvaluationContext context)
    {
        var childIndex = ChildIndex.GetValue(context);

        if (childIndex != _childIndex)
        {
            _childIndex = childIndex;
            _meshResource.MarkFileAsChanged();
        }

        if (!_meshResource.TryGetValue(context, out var mesh) && !string.IsNullOrWhiteSpace(Path.Value))
        {
            _status.ReportFailure(this, Path.Value);
            return;
        }

        var previous = Data.Value;
        if (!ReferenceEquals(previous, mesh))
        {
            Data.Value = mesh;
            previous?.Dispose();
        }
        _status.Clear(this);
    }

    protected override void Dispose(bool isDisposing)
    {
        if (isDisposing)
            Data.Value?.Dispose();
    }

    private bool TryLoadMesh(FileResource file, MeshBuffers currentValue, out MeshBuffers newMesh, out string failureReason)
    {
        var model = ModelRoot.Load(file.AbsolutePath);
        var child = model.DefaultScene?.VisualChildren.ElementAtOrDefault(_childIndex);
        if (child == null)
            throw new InvalidDataException($"No child at index {_childIndex} in the default scene.");
        if (child.Mesh == null || child.Mesh.Primitives.Count == 0)
            throw new InvalidDataException($"Child {_childIndex} has no mesh primitives.");

        newMesh = new MeshBuffers();

        PbrVertex[] vertexBufferData;
        Int3[] indexBufferData;

        try
        {
            // Convert vertices
            int verticesCount;
            {
                var vertexAccessors = child.Mesh.Primitives[0].VertexAccessors;

                // Collect positions
                if (!vertexAccessors.TryGetValue("POSITION", out var positionAccessor) || positionAccessor.Count == 0)
                    throw new InvalidDataException("No vertex positions found.");

                verticesCount = positionAccessor.Count;
                vertexBufferData = new PbrVertex[verticesCount];

                var positions = positionAccessor.AsVector3Array();

                var normals = vertexAccessors.TryGetValue("NORMAL", out var normalAccess) ? normalAccess.AsVector3Array() : null;
                var texCoords = vertexAccessors.TryGetValue("TEXCOORD_0", out var texAccess) ? texAccess.AsVector2Array() : null;

                // Write vertex buffer
                for (var vertexIndex = 0; vertexIndex < positions.Count; vertexIndex++)
                {
                    var position = positions[vertexIndex];
                    vertexBufferData[vertexIndex] = new PbrVertex
                                                                {
                                                                    Position = new Vector3(position.X, position.Y, position.Z),
                                                                    Normal = normals == null ? VectorT3.Up : normals[vertexIndex],
                                                                    Tangent = VectorT3.Right,
                                                                    Bitangent = VectorT3.ForwardLH,
                                                                    Texcoord = texCoords == null
                                                                                   ? Vector2.Zero
                                                                                   : new Vector2(texCoords[vertexIndex].X,
                                                                                                 1-texCoords[vertexIndex].Y),
                                                                    Selection = 1,
                                                                    ColorRgb = Vector3.One,
                                                                };
                }
            }

            // Convert indices
            int faceCount;
            {
                var indices = child.Mesh.Primitives[0].GetTriangleIndices().ToList();
                faceCount = indices.Count;
                if (faceCount == 0)
                    throw new InvalidDataException("No faces found.");

                indexBufferData = new Int3[faceCount];

                var faceIndex = 0;
                foreach (var (a, b, c) in indices)
                {
                    indexBufferData[faceIndex] = new Int3(a, b, c);

                    // Calc TBN space
                    var aPos = vertexBufferData[a].Position;
                    var aUV = vertexBufferData[a].Texcoord;
                    var aNormal = vertexBufferData[a].Normal;

                    var bPos = vertexBufferData[b].Position;
                    var bUV = vertexBufferData[b].Texcoord;
                    var bNormal = vertexBufferData[b].Normal;

                    var cPos = vertexBufferData[c].Position;
                    var cUV = vertexBufferData[c].Texcoord;
                    var cNormal = vertexBufferData[c].Normal;

                    MeshUtils.CalcTBNSpace(aPos, aUV, bPos, bUV, cPos, cUV, aNormal, out vertexBufferData[a].Tangent,
                                           out vertexBufferData[a].Bitangent);
                    MeshUtils.CalcTBNSpace(bPos, bUV, cPos, cUV, aPos, aUV, bNormal, out vertexBufferData[b].Tangent,
                                           out vertexBufferData[b].Bitangent);
                    MeshUtils.CalcTBNSpace(cPos, cUV, bPos, bUV, aPos, aUV, cNormal, out vertexBufferData[c].Tangent,
                                           out vertexBufferData[c].Bitangent);

                    faceIndex++;
                }
            }

            const int stride = 3 * 4;
            ResourceManager.SetupStructuredBuffer(indexBufferData, stride * faceCount, stride, ref newMesh.IndicesBuffer.Buffer);
            ResourceManager.CreateStructuredBufferSrv(newMesh.IndicesBuffer.Buffer, ref newMesh.IndicesBuffer.Srv);
            ResourceManager.CreateStructuredBufferUav(newMesh.IndicesBuffer.Buffer, UnorderedAccessViewBufferFlags.None,
                                                      ref newMesh.IndicesBuffer.Uav);

            ResourceManager.SetupStructuredBuffer(vertexBufferData, PbrVertex.Stride * verticesCount, PbrVertex.Stride,
                                                  ref newMesh.VertexBuffer.Buffer);
            ResourceManager.CreateStructuredBufferSrv(newMesh.VertexBuffer.Buffer, ref newMesh.VertexBuffer.Srv);
            ResourceManager.CreateStructuredBufferUav(newMesh.VertexBuffer.Buffer, UnorderedAccessViewBufferFlags.None,
                                                      ref newMesh.VertexBuffer.Uav);

            if (newMesh.IndicesBuffer.Srv == null || newMesh.IndicesBuffer.Uav == null || newMesh.VertexBuffer.Srv == null || newMesh.VertexBuffer.Uav == null)
                throw new InvalidOperationException("Failed to create mesh buffer views.");
        }
        catch
        {
            newMesh.Dispose();
            throw;
        }

        failureReason = null;
        return true;
    }

    public InputSlot<string> SourcePathSlot => Path;

    [Input(Guid = "6e0fa62a-a8e1-4d0b-a5b1-80876ff636c0")]
    public readonly InputSlot<string> Path = new();

    [Input(Guid = "38232F5A-71A6-4213-BF04-AB80A0E448DB")]
    public readonly InputSlot<int> ChildIndex = new();

    public IStatusProvider.StatusLevel GetStatusLevel() => _status.Level;
    public string GetStatusMessage() => _status.Message;

    private FileLoadStatus _status;
    private readonly Resource<MeshBuffers> _meshResource;
    private int _childIndex;
}
