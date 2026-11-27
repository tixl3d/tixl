#nullable enable
using T3.Graphics.Compat;
using SharpGLTF.Animations;
using SharpGLTF.Schema2;
using T3.Core.Rendering;
using T3.Core.Rendering.Material;
using T3.Core.Utils;
using T3.Core.Utils.Math3d;
using Scene = SharpGLTF.Schema2.Scene;

namespace Lib.render.scene;

/// <summary>
/// Uses the GltfSharp library to load a gltf file and convert it into a <see cref="SceneSetup"/>.
/// </summary>
[Guid("00618c91-f39a-44ea-b9d8-175c996460dc")]
public class LoadGltfScene : Instance<LoadGltfScene>
                           , IDescriptiveFilename, IStatusProvider
{
    [Output(Guid = "C2D28EBE-E235-4234-8234-EB56E87ED9AF")]
    public readonly Slot<SceneSetup> ResultSetup = new();

    [Output(Guid = "9891EA8D-7DE7-4DD1-A61E-337ADC569EF3")]
    public readonly Slot<MeshBuffers> Mesh = new();

    [Output(Guid = "F33EC4C1-F07B-46B3-BEC7-34E91B8312EF")]
    public readonly Slot<PbrMaterial> Material = new();

    [Output(Guid = "E7A2C34B-8F91-4D26-A6F3-59B1C0D8E442")]
    public readonly Slot<BufferWithViews> SkinWeights = new();

    [Output(Guid = "3C9E5A17-64D2-4F8B-9A3E-D07F16B82C55")]
    public readonly Slot<BufferWithViews> SkeletonPoints = new();

    public LoadGltfScene()
    {
        _resource = new Resource<SceneSetup>(Path, OnFileChanged, allowDisposal: false);
        _resource.AddDependentSlots(ResultSetup, Mesh, Material, SkinWeights, SkeletonPoints);

        ResultSetup.UpdateAction += Update;
        Mesh.UpdateAction += Update;
        Material.UpdateAction += Update;
        SkinWeights.UpdateAction += Update;
        SkeletonPoints.UpdateAction += Update;
    }

    private bool OnFileChanged(FileResource file, 
                               SceneSetup? currentValue, 
                               [NotNullWhen(true)]out SceneSetup? newValue, 
                               [NotNullWhen(false)]out string? failureReason)
    {
        // The resource only tracks the file. Loading happens in Update, so a reload applies the
        // current mesh child selection and material offsets.
        _fileChanged = true;
        failureReason = null;
        newValue = ResultSetup.Value!;
        return true;
    }
    
    private void Update(EvaluationContext context)
    {
        _lastErrorMessage = string.Empty;

        var materialNeedsUpdate = OffsetRoughness.DirtyFlag.IsDirty || OffsetMetallic.DirtyFlag.IsDirty;

        _offsetRoughness = OffsetRoughness.GetValue(context);
        _offsetMetallic = OffsetMetallic.GetValue(context);

        var meshChildIndex = MeshChildIndex.GetValue(context);
        
        var sceneSetup = Setup.GetValue(context);
        if (sceneSetup == null || Setup.Input.IsDefault)
        {
            sceneSetup = new SceneSetup();
            Setup.SetTypedInputValue(sceneSetup);
        }

        // Must run before anything reads Path, or the resource misses the address change and watches the wrong file
        _resource.GetValue(context);
        var filePath = Path.Value;

        _updateTriggered = TriggerUpdate.GetValue(context);
        _updateTriggered |= MathUtils.WasChanged(CombineBuffer.GetValue(context), ref _combineBuffer);
        _updateTriggered |= MathUtils.WasChanged(meshChildIndex < 0, ref _combineChildMeshes);
        _updateTriggered |= _fileChanged;
        _fileChanged = false;
        
        TriggerUpdate.SetTypedInputValue(false);
        
        // if (filePath == null || !File.Exists(filePath))
        // {
        //     _lastErrorMessage = $"Gltf File not found: {filePath}";
        //     return;
        // }

        LoadFile(filePath, meshChildIndex, materialNeedsUpdate);

        if (_combineBuffer && _fileHasSkins)
            _lastErrorMessage = "Combine Buffer doesn't support skinned meshes, so skeletons and animations are skipped. "
                                + "Turn it off and use MeshChildIndex -1 to merge the children instead.";
    }

    private void LoadFile(string? filePath, int meshChildIndex, bool materialNeedsUpdate)
    {
        if (filePath == null)
            return;
        
        if (LoadFileIfRequired(filePath, out var newSetup))
        {
            ResultSetup.Value?.Dispose();
            
            // TODO: Need to clarify of null reference types are allowed for slot values
            Setup.SetTypedInputValue(newSetup!); //TODO: this is weird. 
            ResultSetup.Value = newSetup!;
        }

        if (meshChildIndex < 0 && _combinedMesh != null)
        {
            Mesh.Value = _combinedMesh;
            Material.Value = _combinedMaterial!;
            SkinWeights.Value = _combinedSkinWeights!;
            var combinedSkeletonIndex = Math.Max(_combinedSkeletonIndex, 0);
            SkeletonPoints.Value = (combinedSkeletonIndex < _skeletonPointBuffers.Count ? _skeletonPointBuffers[combinedSkeletonIndex] : null)!;
        }
        else if (ResultSetup?.Value?.Dispatches != null && ResultSetup.Value.Dispatches.Count > 0)
        {
            var dispatchCount = ResultSetup.Value.Dispatches.Count;
            var index = meshChildIndex.Mod(dispatchCount);
            var dispatch = ResultSetup.Value.Dispatches[index];
            Mesh.Value = dispatch.MeshBuffers;
            Material.Value = dispatch.Material;
            SkinWeights.Value = dispatch.SkinWeights;

            // Fall back to the first skeleton so an unskinned dispatch selection still shows the rig
            var skeletonIndex = dispatch.SkeletonIndex >= 0 ? dispatch.SkeletonIndex : 0;
            SkeletonPoints.Value = (skeletonIndex < _skeletonPointBuffers.Count ? _skeletonPointBuffers[skeletonIndex] : null)!;
        }

        if (materialNeedsUpdate)
        {
            // Materials are shared between dispatches, so update each one once. The authored factor is preserved in
            // SceneMaterial so that this path and the create path produce the same parameter values.
            foreach (var sceneMaterial in _sceneMaterialsByName.Values)
            {
                var pbrMaterial = sceneMaterial.PbrMaterial;
                if (pbrMaterial == null)
                    continue;

                sceneMaterial.PbrParameters.Roughness = sceneMaterial.AuthoredRoughnessOffset + _offsetRoughness;
                sceneMaterial.PbrParameters.Metal = sceneMaterial.AuthoredMetalOffset + _offsetMetallic;

                pbrMaterial.Parameters = sceneMaterial.PbrParameters;
                pbrMaterial.UpdateParameterBuffer();
            }
        }
    }

    protected override void Dispose(bool isDisposing)
    {
        if (!isDisposing)
            return;

        ResultSetup.Value?.Dispose();

        foreach (var weightsBuffer in _skinWeightsForPrimitives.Values)
        {
            weightsBuffer.Dispose();
        }

        _skinWeightsForPrimitives.Clear();

        foreach (var pointBuffer in _skeletonPointBuffers)
        {
            pointBuffer.Dispose();
        }

        _skeletonPointBuffers.Clear();
        DisposeCombinedMesh();
        _chunkAttributesBuffer?.Dispose();

        Log.Debug("Destroying LoadGltfScene");
    }

    private bool LoadFileIfRequired(string path, out SceneSetup? sceneSetup)
    {
        sceneSetup = null;

        if (!_updateTriggered && path == _lastFilePath)
            return false;

        _lastFilePath = path;

        _sceneMaterialsByName.Clear();
        _meshBuffersForPrimitives.Clear();

        foreach (var weightsBuffer in _skinWeightsForPrimitives.Values)
        {
            weightsBuffer.Dispose();
        }

        _skinWeightsForPrimitives.Clear();
        _skeletonIndicesForSkins.Clear();
        _jointIndicesForNodes.Clear();
        _primitiveUsages.Clear();
        DisposeCombinedMesh();
        _chunkAttributesBuffer?.Dispose();
        _chunkAttributesBuffer = null;

        foreach (var pointBuffer in _skeletonPointBuffers)
        {
            pointBuffer.Dispose();
        }

        _skeletonPointBuffers.Clear();
        sceneSetup = new SceneSetup();

        if (!TryGetFilePath(path, out var fullPath))
        {
            ShowError($"Gltf File not found: {path}");
            return true;
        }

        try
        {
            var model = ModelRoot.Load(fullPath);
            var rootNode = _combineBuffer
                               ? ConvertToNodeStructureIntoChunks(model.DefaultScene)
                               : ConvertToNodeStructure(model.DefaultScene, sceneSetup);

            sceneSetup.RootNodes.Clear();
            sceneSetup.RootNodes.Add(rootNode);
            sceneSetup.GenerateSceneDrawDispatches();
            ExtractAnimationClips(model, sceneSetup);

            if (_combineChildMeshes && !_combineBuffer)
                BuildCombinedMesh();

            _fileHasSkins = model.LogicalSkins.Count > 0;
        }
        catch (Exception e)
        {
            ShowError($"Failed to load gltf file: {fullPath} \n{e.Message}");
            return false;
        }

        return true;
    }

    private SceneSetup.SceneNode ConvertToNodeStructure(Scene modelDefaultScene, SceneSetup sceneSetup)
    {
        var rootNode = new SceneSetup.SceneNode()
                           {
                               Name = modelDefaultScene.Name
                           };

        ParseChildren(modelDefaultScene.VisualChildren, rootNode, sceneSetup);
        return rootNode;
    }

    /** Flatten all meshes into a single mesh buffer seperated into chunks */
    private SceneSetup.SceneNode ConvertToNodeStructureIntoChunks(Scene modelDefaultScene)
    {
        var rootNode = new SceneSetup.SceneNode()
                           {
                               Name = modelDefaultScene.Name
                           };
        
        // Count all vertices and faces
        var totalCounts = new MeshDataCounts();
        
        HashSet<MeshPrimitive> collectedMeshPrimitives = new ();
        _chunkDefIndicesForPrimitives.Clear();
        
        ComputeTotalMeshCounts(modelDefaultScene.VisualChildren, ref totalCounts, ref collectedMeshPrimitives);

        var meshDataSet = new MeshDataSet()
                              {
                                  VertexBufferData = new PbrVertex[totalCounts.VertexCount],
                                  IndexBufferData = new Int3[totalCounts.FaceCount],
                                  ChunksDefs = new List<MeshChunkDef>(),
                                  ChunkAttributes = new List<MeshChunkAttributes>(),
                              };
        
        var meshBufferReference = new MeshBuffers(); // empty references that will be filled later
        
        // Fill the buffers 
        var counters = new MeshDataCounts();
        ParseChildrenIntoChunks(modelDefaultScene.VisualChildren, rootNode, ref counters, ref meshDataSet, ref meshBufferReference);

        // Create actual mesh buffers
        var faceCount = meshDataSet.IndexBufferData!.Length;
        var indexBufferData = meshDataSet.IndexBufferData;
        
        var verticesCount = meshDataSet.VertexBufferData!.Length;
        var vertexBufferData = meshDataSet.VertexBufferData;
        
        var chunkCount = meshDataSet.ChunksDefs!.Count;
        var chunkBufferData = meshDataSet.ChunksDefs.ToArray();
        
        ResourceManager.SetupStructuredBuffer(indexBufferData, 3 * 4 * faceCount, 3 * 4, ref meshBufferReference.IndicesBuffer.Buffer);
        ResourceManager.CreateStructuredBufferSrv(meshBufferReference.IndicesBuffer.Buffer, ref meshBufferReference.IndicesBuffer.Srv);
        ResourceManager.CreateStructuredBufferUav(meshBufferReference.IndicesBuffer.Buffer, UnorderedAccessViewBufferFlags.None,
                                                  ref meshBufferReference.IndicesBuffer.Uav);

        ResourceManager.SetupStructuredBuffer(vertexBufferData, PbrVertex.Stride * verticesCount, PbrVertex.Stride,
                                              ref meshBufferReference.VertexBuffer.Buffer);
        ResourceManager.CreateStructuredBufferSrv(meshBufferReference.VertexBuffer.Buffer, ref meshBufferReference.VertexBuffer.Srv);
        ResourceManager.CreateStructuredBufferUav(meshBufferReference.VertexBuffer.Buffer, UnorderedAccessViewBufferFlags.None,
                                                  ref meshBufferReference.VertexBuffer.Uav);
        
        
        ResourceManager.SetupStructuredBuffer(chunkBufferData, MeshChunkDef.Stride * chunkCount, MeshChunkDef.Stride, ref meshBufferReference.ChunkDefsBuffer.Buffer);
        ResourceManager.CreateStructuredBufferSrv(meshBufferReference.ChunkDefsBuffer.Buffer, ref meshBufferReference.ChunkDefsBuffer.Srv);
        ResourceManager.CreateStructuredBufferUav(meshBufferReference.ChunkDefsBuffer.Buffer, UnorderedAccessViewBufferFlags.None,
                                                  ref meshBufferReference.ChunkDefsBuffer.Uav);

        ResourceManager.SetupBufferWithViews(meshDataSet.ChunkAttributes!.ToArray(), ref _chunkAttributesBuffer);
        meshBufferReference.ChunkAttributesBuffer = _chunkAttributesBuffer;
        
        
        // TODO: Create instance points -> See [GetPointsFromSceneDef]
        // TODO: Separate this into a separate operator
        return rootNode;
    }
    
    
    private sealed class MeshDataSet
    {
        public PbrVertex[]? VertexBufferData;
        public Int3[]? IndexBufferData;
        public List<MeshChunkDef>? ChunksDefs;
        public List<MeshChunkAttributes>? ChunkAttributes;
    }

    
    private struct MeshDataCounts
    {
        public int ChunkCount;
        public int VertexCount;
        public int FaceCount;
    }
    
    private void ComputeTotalMeshCounts(IEnumerable<Node?> visualChildren, ref MeshDataCounts totalCounts, ref HashSet<MeshPrimitive> collectedMeshPrimitives)
    {
        foreach (var child in visualChildren)
        {
            if (child == null)
                continue;
            
            
            if (child.Mesh != null)
            {
                foreach (var meshPrimitive in child.Mesh.Primitives)
                {
                    if(!collectedMeshPrimitives.Add(meshPrimitive))
                        continue;
                    
                    // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
                    if(meshPrimitive == null)
                        continue;

                    if (!meshPrimitive.VertexAccessors.TryGetValue("POSITION", out var positionAccessor))
                        continue;

                    var triangleCount= meshPrimitive.GetTriangleIndices().Count();
                    var verticesCount = positionAccessor.Count;
                    
                    if(triangleCount == 0 || verticesCount == 0)
                        continue;
                    
                    totalCounts.ChunkCount++;
                    totalCounts.VertexCount += verticesCount;
                    totalCounts.FaceCount += triangleCount;
                }
            }

            ComputeTotalMeshCounts(child.VisualChildren, ref totalCounts, ref collectedMeshPrimitives);
        }
    }
    
    private static string MatrixToString(Matrix4x4 m)
    {
        return $"{m.M11:0.00}  {m.M12:0.00}  {m.M13:0.00}  {m.M13:0.00}  |  " +
               $"{m.M21:0.00}  {m.M22:0.00}  {m.M23:0.00}  {m.M23:0.00}  |  " +
               $"{m.M31:0.00}  {m.M32:0.00}  {m.M33:0.00}  {m.M33:0.00}  |  " +
               $"{m.M41:0.00}  {m.M42:0.00}  {m.M43:0.00}  {m.M43:0.00}  |  ";
    }
    
    /**
     * TODO: This is work in progress!
     * This will only add the mesh data to the meshDataSet, but not generate buffers.
     */
    private void ParseChildrenIntoChunks(IEnumerable<Node?> visualChildren, SceneSetup.SceneNode parentNode, ref MeshDataCounts counters,
                                         ref MeshDataSet meshData, ref MeshBuffers meshBufferReference)
    {
        foreach (var child in visualChildren)
        {
            if (child == null || meshData.VertexBufferData == null || meshData.IndexBufferData == null || meshData.ChunksDefs == null
                || meshData.ChunkAttributes == null)
                continue;
            
            var t = child.LocalTransform.GetDecomposed();
            
            var transform = new SceneSetup.Transform
                                {
                                    Translation = t.Translation,
                                    Scale = t.Scale,
                                    Rotation = t.Rotation,
                                };
            
            var structureNode = new SceneSetup.SceneNode
                                    {
                                        Name = child.Name,
                                        MeshName = child.Mesh?.Name,
                                        // MeshBuffers = meshBuffers,
                                        Transform = transform,
                                        CombinedTransform = child.WorldMatrix,
                                    };

            parentNode.ChildNodes.Add(structureNode);

            var useStructureNodeForMesh = true;

            if (child.Mesh != null)
            {
                foreach (var meshPrimitive in child.Mesh.Primitives)
                {
                    if(meshPrimitive == null)
                        continue;
                    
                    var materialDef = GetOrCreateMaterialDefinition(meshPrimitive.Material);

                    if(!_chunkDefIndicesForPrimitives.TryGetValue(meshPrimitive, out var chunkDefIndex))
                    {
                        
                        if (!GetMeshDataFromPrimitive(meshPrimitive, out var vertexBufferData, out var indexBufferData, out var message))
                            continue;

                        Array.Copy(vertexBufferData, 0, meshData.VertexBufferData, counters.VertexCount, vertexBufferData.Length);

                        for(var faceIndex=0; faceIndex<indexBufferData.Length; faceIndex++)
                        {
                            
                            meshData.IndexBufferData[faceIndex + counters.FaceCount].X = indexBufferData[faceIndex].X + counters.VertexCount;
                            meshData.IndexBufferData[faceIndex + counters.FaceCount].Y = indexBufferData[faceIndex].Y + counters.VertexCount;
                            meshData.IndexBufferData[faceIndex + counters.FaceCount].Z = indexBufferData[faceIndex].Z + counters.VertexCount;
                        }
                        
                        var currentChunkIndex = meshData.ChunksDefs.Count;
                        meshData.ChunksDefs.Add(new MeshChunkDef()
                                                {
                                                    StartFaceIndex = counters.FaceCount,
                                                    FaceCount = indexBufferData.Length,
                                                    StartVertexIndex = counters.VertexCount,
                                                    VertexCount = vertexBufferData.Length,
                                                });
                        meshData.ChunkAttributes.Add(MeshChunkAttributes.Default with
                                                         {
                                                             MaterialIndex = meshPrimitive.Material?.LogicalIndex ?? -1,
                                                             Color = materialDef?.PbrParameters.BaseColor ?? Vector4.One,
                                                             BoundingRadius = BoundingRadius(vertexBufferData),
                                                             SeedIndex = currentChunkIndex,
                                                             F2 = currentChunkIndex,
                                                         });
                        _chunkDefIndicesForPrimitives[meshPrimitive] = currentChunkIndex;
                        counters.VertexCount += vertexBufferData.Length;
                        counters.FaceCount += indexBufferData.Length;
                        
                        
                        chunkDefIndex = currentChunkIndex;
                    }

                    if (useStructureNodeForMesh)
                    {
                        structureNode.MeshBuffers = meshBufferReference;
                        structureNode.MeshChunkIndex = chunkDefIndex;
                        structureNode.Material = materialDef;
                        useStructureNodeForMesh = false;
                        continue;
                    }
                    
                    var meshNode = new SceneSetup.SceneNode()
                                       {
                                           Name = child.Name,
                                           MeshName = child.Mesh?.Name,
                                           MeshBuffers = meshBufferReference,
                                           MeshChunkIndex = chunkDefIndex,
                                           Transform = transform,
                                           CombinedTransform = child.WorldMatrix,
                                           Material = materialDef,
                                       };
                    parentNode.ChildNodes.Add(meshNode);
                }
            }

            ParseChildrenIntoChunks(child.VisualChildren, structureNode, ref counters, ref meshData, ref meshBufferReference);
        }
    }
    
    
    private void ParseChildren(IEnumerable<Node?> visualChildren, SceneSetup.SceneNode parentNode, SceneSetup sceneSetup)
    {
        foreach (var child in visualChildren)
        {
            if (child == null)
                continue;

            var t = child.LocalTransform.GetDecomposed();
            var transform = new SceneSetup.Transform
                                {
                                    Translation = t.Translation,
                                    Scale = t.Scale,
                                    Rotation = t.Rotation,
                                };

            // Pure logic node
            var structureNode = new SceneSetup.SceneNode()
                                    {
                                        Name = child.Name,
                                        MeshName = child.Mesh?.Name,
                                        // MeshBuffers = meshBuffers,
                                        Transform = transform,
                                        CombinedTransform = child.WorldMatrix,
                                    };

            parentNode.ChildNodes.Add(structureNode);

            var useStructureNodeForMesh = true;

            if (child.Mesh != null)
            {
                var skeletonIndex = child.Skin != null ? GetOrCreateSkeleton(child.Skin, sceneSetup) : -1;

                var meshIndex = 0;
                foreach (var meshPrimitive in child.Mesh.Primitives)
                {
                    if(meshPrimitive == null)
                        continue;

                    BufferWithViews? skinWeights = null;
                    if (skeletonIndex >= 0 && !_skinWeightsForPrimitives.TryGetValue(meshPrimitive, out skinWeights))
                    {
                        if (TryCreateSkinWeightsBuffer(meshPrimitive, out skinWeights, out var weightsError))
                        {
                            _skinWeightsForPrimitives[meshPrimitive] = skinWeights;
                        }
                        else
                        {
                            Log.Warning($"Skipping skin weights for {child.Name}: {weightsError}", this);
                            skinWeights = null;
                        }
                    }

                    if (!_meshBuffersForPrimitives.TryGetValue(meshPrimitive, out var meshBuffers))
                    {
                        meshIndex++;
                        if (!TryGenerateMeshBuffersFromGltfChild(meshPrimitive, out meshBuffers, out var errorMessage))
                        {
                            ShowError(errorMessage);
                            meshBuffers = null;
                        }

                        if (meshBuffers == null)
                            continue;

                        _meshBuffersForPrimitives[meshPrimitive] = meshBuffers;
                    }

                    // Weights belong to the primitive's vertices, so every node using this mesh can share them.
                    if (skinWeights != null)
                        meshBuffers.SkinWeightsBuffer = skinWeights;
                    
                    Log.Debug($" mesh:{child.Name} {child.Mesh?.Name}  {meshIndex}");
                    
                    var materialDef = GetOrCreateMaterialDefinition(meshPrimitive.Material);
                    _primitiveUsages.Add(new PrimitiveUsage(meshPrimitive, child.WorldMatrix, materialDef,
                                                            skinWeights != null ? skeletonIndex : -1));

                    //Log.Debug("Material: " + materialDef);

                    if (useStructureNodeForMesh)
                    {
                        structureNode.MeshBuffers = meshBuffers;
                        structureNode.Material = materialDef;
                        structureNode.SkinWeights = skinWeights;
                        structureNode.SkeletonIndex = skinWeights != null ? skeletonIndex : -1;
                        useStructureNodeForMesh = false;
                        continue;
                    }

                    var meshNode = new SceneSetup.SceneNode()
                                       {
                                           Name = child.Name,
                                           MeshName = child.Mesh?.Name,
                                           MeshBuffers = meshBuffers,
                                           Transform = transform,
                                           CombinedTransform = child.WorldMatrix,
                                           Material = materialDef,
                                           SkinWeights = skinWeights,
                                           SkeletonIndex = skinWeights != null ? skeletonIndex : -1,
                                       };
                    parentNode.ChildNodes.Add(meshNode);
                }
            }

            ParseChildren(child.VisualChildren, structureNode, sceneSetup);
        }
    }
    
    private readonly Resource<SceneSetup> _resource;


    #region Asset extraction
    /// <summary>
    /// Extract gltf material definitions so we can later create a PbrMaterial from this data.
    /// </summary>
    private SceneSetup.SceneMaterial? GetOrCreateMaterialDefinition(Material? gltfMaterial)
    {
        if (gltfMaterial == null)
            return null;

        var name = gltfMaterial.Name;
        if (string.IsNullOrEmpty(name))
            return null;

        if (_sceneMaterialsByName.TryGetValue(name, out var materialDef))
        {
            return materialDef;
        }

        var baseColor = new System.Numerics.Vector4(1, 1, 1, 1);
        var baseColorSrv = PbrMaterial.DefaultAlbedoColorSrv;

        var emissiveColor = Vector4.Zero;
        var emissiveSrv = PbrMaterial.DefaultEmissiveColorSrv;

        var normalSrv = PbrMaterial.DefaultNormalSrv;

        ShaderResourceView? occlusionSrv = null;
        ShaderResourceView? metallicRoughnessSrv = null;
        Texture2D? metallicRoughnessTexture = null;
        Texture2D? occlusionTexture = null;

        var roughness = 0.5f;
        var metallic = 0f;

        foreach (var channel in gltfMaterial.Channels)
        {
            Log.Debug("channel: " + channel.Key);
            switch (channel.Key)
            {
                case "BaseColor":
                {
                    baseColor = channel.Color;

                    if (TryCreateTextureFromChannel(gltfMaterial, channel, out var _, out var srv, PbrMaterial.DefaultAlbedoColorSrv))
                    {
                        baseColorSrv = srv;
                    }

                    break;
                }

                case "Emissive":
                {
                    emissiveColor = channel.Color;

                    if (TryCreateTextureFromChannel(gltfMaterial, channel, out var _, out var srv, PbrMaterial.DefaultEmissiveColorSrv))
                    {
                        emissiveSrv = srv;
                    }

                    break;
                }

                case "MetallicRoughness":
                {
                    if (TryCreateTextureFromChannel(gltfMaterial, channel, out var texture, out var srv, null))
                    {
                        metallicRoughnessTexture = texture;
                        metallicRoughnessSrv = srv;
                    }

                    foreach (var p in channel.Parameters)
                    {
                        switch (p.Name)
                        {
                            case "MetallicFactor":
                                metallic = (float)p.Value;
                                break;
                            case "RoughnessFactor":
                                roughness = (float)p.Value;
                                break;
                        }
                    }

                    break;
                }

                case "Occlusion":
                {
                    if (TryCreateTextureFromChannel(gltfMaterial, channel, out var texture, out var srv, null))
                    {
                        occlusionTexture = texture;
                        occlusionSrv = srv;
                    }

                    break;
                }

                case "Normal":
                {
                    if (TryCreateTextureFromChannel(gltfMaterial, channel, out var _, out var srv, PbrMaterial.DefaultNormalSrv))
                    {
                        normalSrv = srv;
                    }

                    break;
                }
            }
        }

        TryCreateRoughnessMetallicOcclusionTexture(
                                                   metallicRoughnessTexture, metallicRoughnessSrv,
                                                   occlusionTexture, occlusionSrv,
                                                   out var roughnessMetallicOcclusionSrv);

        metallicRoughnessTexture?.Dispose();
        metallicRoughnessSrv?.Dispose();
        occlusionTexture?.Dispose();
        occlusionSrv?.Dispose();

        // The shader adds these parameters on top of the roughness/metallic texture channels (see mesh-Draw.hlsl).
        // glTF stores the roughness/metallic factors as multipliers, so remap them into that additive space and keep
        // the authored part around so that OffsetRoughness/OffsetMetallic can be applied on top without discarding it.
        var authoredRoughnessOffset = roughness - 1f; // glTF standard uses roughness factor?!
        var authoredMetalOffset = metallic - 1f;      // glTF standard uses metallic factor?!

        var newMaterialDef = new SceneSetup.SceneMaterial
                                 {
                                     Name = name,
                                     // ColorTexture = baseColorTexture,
                                     // NormalTexture = normalTexture,
                                     AuthoredRoughnessOffset = authoredRoughnessOffset,
                                     AuthoredMetalOffset = authoredMetalOffset,
                                     PbrParameters = new PbrMaterial.PbrParameters
                                                         {
                                                             BaseColor = baseColor,
                                                             EmissiveColor = emissiveColor,
                                                             Roughness = authoredRoughnessOffset + _offsetRoughness,
                                                             Specular = 1,
                                                             Metal = authoredMetalOffset + _offsetMetallic,
                                                         }
                                 };

        var newPbrMaterial = new PbrMaterial
                                 {
                                     Name = name,
                                     AlbedoMapSrv = baseColorSrv,
                                     EmissiveMapSrv = emissiveSrv,
                                     RoughnessMetallicOcclusionSrv = roughnessMetallicOcclusionSrv,
                                     NormalSrv = normalSrv,
                                     Parameters = newMaterialDef.PbrParameters,
                                 };
        newPbrMaterial.UpdateParameterBuffer();

        newMaterialDef.PbrMaterial = newPbrMaterial;

        _sceneMaterialsByName[name] = newMaterialDef;
        return newMaterialDef;
    }

    /// <summary>
    /// Setup shaders and textures required for combining roughness, metallic and occlusion textures.
    /// </summary>
    private static void PrepareCombineShaderResources(bool forceUpdate = false)
    {
        // This resource is shared by all instances, so it must not be owned by one of them: an owned resource is
        // disposed with its owner (closing a project, recompiling a symbol), which would leave this static field
        // pointing at a dead resource and make every subsequent model load fail with "Cannot access a disposed object".
        if (_combineChannelsComputeShaderResource is not { IsDisposed: false })
        {
            const string sourcePath = "Lib:shaders/cs/CombineGltfChannels-cs.hlsl";
            const string entryPoint = "main";

            _combineChannelsComputeShaderResource = ResourceManager.CreateShaderResource<ComputeShader>(sourcePath, null, () => entryPoint, OnShaderChanged);

            OnShaderChanged(_combineChannelsComputeShaderResource.Value);
            return;
        }
        
        if (!forceUpdate && _combineChannelsComputeShaderResource.Value != null)
            return;
        
        OnShaderChanged(_combineChannelsComputeShaderResource.Value);
        return;

        static void OnShaderChanged(ComputeShader? e)
        {
            if (e == null)
            {
                Log.Error($"Failed to initialize video conversion shader in {nameof(LoadGltfScene)}");
                return;
            }
            
            e.Name = "CombineGltfChannels";

            var samplerDesc = new SamplerStateDescription
                                  {
                                      Filter = Filter.MinMagMipLinear,
                                      AddressU = TextureAddressMode.Clamp,
                                      AddressV = TextureAddressMode.Clamp,
                                      AddressW = TextureAddressMode.Clamp,
                                      MipLodBias = 0,
                                      MaximumAnisotropy = 1,
                                      ComparisonFunction = Comparison.Never,
                                      MinimumLod = -999999,
                                      MaximumLod = 9999999
                                  };

            _combineChannelsSampler?.Dispose();
            _combineChannelsSampler = new SamplerState(ResourceManager.Device, samplerDesc);
        }
    }

    /// <summary>
    /// Fall back to default texture if nothing set. Otherwise use shader to create new texture.
    /// </summary>
    private void TryCreateRoughnessMetallicOcclusionTexture(Texture2D? metallicRoughnessTexture,
                                                            ShaderResourceView? metallicRoughnessSrv,
                                                            Texture2D? occlusionTexture,
                                                            ShaderResourceView? occlusionSrv,
                                                            out ShaderResourceView? resultSrv)
    {
        if (metallicRoughnessSrv == null && occlusionSrv == null)
        {
            resultSrv = PbrMaterial.DefaultRoughnessMetallicOcclusionSrv;
            return;
        }

        PrepareCombineShaderResources(_updateTriggered);

        var device = ResourceManager.Device;
        var deviceContext = device.ImmediateContext;
        var csStage = deviceContext.ComputeShader;

        // Compute max resolution
        var width = 1;
        var height = 1;

        if (metallicRoughnessTexture != null)
        {
            width = Math.Max(width, metallicRoughnessTexture.Description.Width);
            height = Math.Max(height, metallicRoughnessTexture.Description.Height);
        }

        if (occlusionTexture != null)
        {
            width = Math.Max(width, occlusionTexture.Description.Width);
            height = Math.Max(height, occlusionTexture.Description.Height);
        }

        metallicRoughnessSrv ??= PbrMaterial.BlackPixelSrv;
        occlusionSrv ??= PbrMaterial.WhitePixelSrv;

        // TODO: create and test merge compute shader

        // Set Shader
        var combineShader = _combineChannelsComputeShaderResource?.Value;
        if (combineShader == null)
        {
            Log.Warning($"Failed to combine roughness/metallic/occlusion textures in {nameof(LoadGltfScene)}", this);
            resultSrv = PbrMaterial.DefaultRoughnessMetallicOcclusionSrv;
            return;
        }

        // Keep previous setup
        deviceContext.PushState(StateGroups.ComputeShader);
        csStage.Set(combineShader);

        var srvs = new[] { metallicRoughnessSrv, occlusionSrv };
        csStage.SetShaderResources(0, srvs);

        csStage.SetSampler(0, _combineChannelsSampler);

        // Create target texture
        var resultTextureDescription = new Texture2DDescription
                                           {
                                               BindFlags = BindFlags.UnorderedAccess | BindFlags.RenderTarget | BindFlags.ShaderResource,
                                               Format = T3.Graphics.Format.R8G8B8A8_UNorm,
                                               Width = width,
                                               Height = height,
                                               MipLevels = 1,
                                               SampleDescription = new SampleDescription(1, 0),
                                               Usage = ResourceUsage.Default,
                                               OptionFlags = ResourceOptionFlags.None | ResourceOptionFlags.GenerateMipMaps,
                                               CpuAccessFlags = CpuAccessFlags.None,
                                               ArraySize = 1
                                           };

        var resultTexture = Texture2D.CreateTexture2D(resultTextureDescription);
        resultSrv = new ShaderResourceView(ResourceManager.Device, resultTexture);
        var resultUav = new UnorderedAccessView(ResourceManager.Device, resultTexture);
        csStage.SetUnorderedAccessView(0, resultUav, 0);

        // Dispatch
        const int threadNumX = 16, threadNumY = 16;
        var dispatchCountX = (width / threadNumX) + 1;
        var dispatchCountY = (height / threadNumY) + 1;
        deviceContext.Dispatch(dispatchCountX, dispatchCountY, 1);

        ResourceManager.Device.ImmediateContext.GenerateMips(resultSrv);

        // Restore prev setup
        deviceContext.PopState();
    }

    private static Resource<T3.Core.DataTypes.ComputeShader>? _combineChannelsComputeShaderResource;

    /// <summary>
    /// Tries to create a texture from a gltf material channel.
    /// </summary>
    private static bool TryCreateTextureFromChannel(Material gltfMaterial, MaterialChannel channel,  out Texture2D? texture, out ShaderResourceView? srv,
                                                    ShaderResourceView? fallbackSrv)
    {
        texture = null;
        srv = fallbackSrv;
        if (channel.Texture == null)
        {
            return false;
        }

        var imageContent = channel.Texture.PrimaryImage.Content.Content;

        try
        {
            using var memStream = new MemoryStream(imageContent.ToArray());
            memStream.Position = 0;

            if (!Texture2D.TryCreateFromStream(memStream, out texture, out var failureReason))
            {
                Log.Error($"Failed to create texture from channel {gltfMaterial.Name}.{channel.Key} : {failureReason}");
                return false;
            }

            texture.Name = channel.Key;
            Log.Debug($" Created {gltfMaterial.Name}.{channel.Key} with {texture.Description.Width}×{texture.Description.Height}");

            srv = new ShaderResourceView(ResourceManager.Device, texture);
            ResourceManager.Device.ImmediateContext.GenerateMips(srv);

            return true;
        }
        catch (Exception e)
        {
            Log.Error($"Failed to create texture from channel {gltfMaterial.Name}.{channel.Key} : {e.Message}");
            return false;
        }
    }
    
    
    private static bool TryGenerateMeshBuffersFromGltfChild(MeshPrimitive meshPrimitive, out MeshBuffers newMesh, out string message)
    {
        // TODO: return cached mesh to reuse buffer
        newMesh = new MeshBuffers();
        message = string.Empty;
        
        if (!GetMeshDataFromPrimitive(meshPrimitive, out var vertexBufferData, out var indexBufferData, out message))
            return false;
        
        try
        {
            var faceCount = indexBufferData.Length;
            var verticesCount = vertexBufferData.Length;
            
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
        }
        catch (Exception e)
        {
            message = $"Failed loading gltf: {e.Message}";
            return false;
        }
        return true;
    }

    private static bool GetMeshDataFromPrimitive(MeshPrimitive meshPrimitive, out PbrVertex[] vertexBufferData, out Int3[] indexBufferData, out string message)
    {
        vertexBufferData = Array.Empty<PbrVertex>();
        indexBufferData = Array.Empty<Int3>();

        Vector3[]? normals = null;
        Vector4[]? tangents = null;

        // Convert vertices
        {
            // TODO: Iterate over all primitives
            var vertexAccessors = meshPrimitive.VertexAccessors;

            // Collect positions
            if (!vertexAccessors.TryGetValue("POSITION", out var positionAccessor))
            {
                message = "Can't find POSITION attribute in gltf mesh";
                return false;
            }

            var verticesCount = positionAccessor.Count;

            if (vertexBufferData.Length != verticesCount)
                vertexBufferData = new PbrVertex[verticesCount];

            var positions = positionAccessor.AsVector3Array();

            // Collect normals
            if (vertexAccessors.TryGetValue("NORMAL", out var normalAccess))
            {
                normals = normalAccess.AsVector3Array().ToArray();
            }

            // Collect texture coords
            Vector2[]? texCoords = null;
            Vector2[]? texCoords2 = null;
            if (vertexAccessors.TryGetValue("TEXCOORD_0", out var texAccess))
            {
                texCoords = texAccess.AsVector2Array().ToArray();
            }
            if (vertexAccessors.TryGetValue("TEXCOORD_1", out var texAccess2))  // Check for second texture coordinate set
            {
                texCoords2 = texAccess2.AsVector2Array().ToArray();
            }

            // Authored tangents (float4 - w encodes the bitangent handedness)
            if (vertexAccessors.TryGetValue("TANGENT", out var tangentAccess))
            {
                tangents = tangentAccess.AsVector4Array().ToArray();
                if (tangents.Length != verticesCount)
                    tangents = null;
            }
            Vector3[]? vtColors = null;

            // Vertex Color (COLOR_0 can be VEC3 or VEC4)
            if (vertexAccessors.TryGetValue("COLOR_0", out var colorAccess)
                && colorAccess.Count == verticesCount)
            {
                switch (colorAccess.Dimensions)
                {
                    case DimensionType.VEC3:
                        vtColors = colorAccess.AsVector3Array().ToArray();
                        break;

                    case DimensionType.VEC4:
                        {
                            var colors4 = colorAccess.AsVector4Array();
                            vtColors = new Vector3[colors4.Count];
                            for (var i = 0; i < vtColors.Length; i++)
                            {
                                var c = colors4[i];
                                vtColors[i] = new Vector3(c.X, c.Y, c.Z);
                            }

                            break;
                        }
                }
            }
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
                                                                                     1 - texCoords[vertexIndex].Y),
                                                        Texcoord2 = texCoords2 == null
                                                                       ? Vector2.Zero
                                                                       : new Vector2(texCoords2[vertexIndex].X,
                                                                                     1 - texCoords2[vertexIndex].Y),
                                                        ColorRgb = vtColors == null ? Vector3.One : vtColors[vertexIndex],
                                                        Selection = 1,
                                                    };

                if (tangents != null)
                {
                    var tangent4 = tangents[vertexIndex];
                    var tangent = new Vector3(tangent4.X, tangent4.Y, tangent4.Z);
                    vertexBufferData[vertexIndex].Tangent = tangent;
                    vertexBufferData[vertexIndex].Bitangent = Vector3.Cross(vertexBufferData[vertexIndex].Normal, tangent) * tangent4.W;
                }
            }
            
            if (verticesCount == 0)
            {
                message = "No vertices found";
                return false;
            }
        }

        // Convert indices
        {
            var indices = meshPrimitive.GetTriangleIndices().ToList();
            var faceCount = indices.Count;
            if (indexBufferData.Length != faceCount)
                indexBufferData = new Int3[faceCount];

            // Without authored normals/tangents, accumulate per-triangle results on all three corners and average afterwards
            var normalSums = normals == null ? new Vector3[vertexBufferData.Length] : null;
            var tangentSums = tangents == null ? new Vector3[vertexBufferData.Length] : null;
            var bitangentSums = tangents == null ? new Vector3[vertexBufferData.Length] : null;

            var faceIndex = 0;
            foreach (var (a, b, c) in indices)
            {
                indexBufferData[faceIndex] = new Int3(a, b, c);
                faceIndex++;

                if (normalSums == null && tangentSums == null)
                    continue;

                // Calc TBN space
                var p1 = vertexBufferData[a].Position;
                var p2 = vertexBufferData[b].Position;
                var p3 = vertexBufferData[c].Position;

                // check for degenerated triangle
                if (p1 == p2 || p1 == p3 || p2 == p3) continue;

                if (normalSums != null)
                {
                    // Cross product length is proportional to the triangle area -> area-weighted smooth normals
                    var faceNormal = Vector3.Cross(p2 - p1, p3 - p1);
                    normalSums[a] += faceNormal;
                    normalSums[b] += faceNormal;
                    normalSums[c] += faceNormal;
                }

                if (tangentSums == null || bitangentSums == null)
                    continue;

                var uv1 = vertexBufferData[a].Texcoord;
                var uv2 = vertexBufferData[b].Texcoord;
                var uv3 = vertexBufferData[c].Texcoord;

                // check for degenerated triangle
                if (uv1 == uv2 || uv1 == uv3 || uv2 == uv3) continue;

                // Taken from https://github.com/vpenades/SharpGLTF/blob/master/examples/SharpGLTF.Runtime.MonoGame/NormalTangentFactories.cs
                var s = p2 - p1;
                var t = p3 - p1;

                var sUv = uv2 - uv1;
                var tUv = uv3 - uv1;

                var sx = sUv.X;
                var tx = tUv.X;
                var sy = sUv.Y;
                var ty = tUv.Y;

                var r = 1.0F / ((sx * ty) - (tx * sy));

                if (!r._IsFinite()) continue;

                var sDir = new Vector3((ty * s.X) - (sy * t.X), (ty * s.Y) - (sy * t.Y), (ty * s.Z) - (sy * t.Z)) * r;
                var tDir = new Vector3((sx * t.X) - (tx * s.X), (sx * t.Y) - (tx * s.Y), (sx * t.Z) - (tx * s.Z)) * r;

                if (!sDir._IsFinite()) continue;
                if (!tDir._IsFinite()) continue;

                tangentSums[a] += sDir;
                tangentSums[b] += sDir;
                tangentSums[c] += sDir;
                bitangentSums[a] += tDir;
                bitangentSums[b] += tDir;
                bitangentSums[c] += tDir;
            }

            if (normalSums != null)
            {
                for (var vertexIndex = 0; vertexIndex < vertexBufferData.Length; vertexIndex++)
                {
                    var normalSum = normalSums[vertexIndex];
                    if (normalSum.LengthSquared() < 1e-10f)
                        continue; // keep default normal

                    vertexBufferData[vertexIndex].Normal = Vector3.Normalize(normalSum);
                }
            }

            if (tangentSums != null && bitangentSums != null)
            {
                for (var vertexIndex = 0; vertexIndex < vertexBufferData.Length; vertexIndex++)
                {
                    var tangentSum = tangentSums[vertexIndex];
                    if (tangentSum.LengthSquared() < 1e-10f)
                        continue; // keep default tangent frame

                    // Gram-Schmidt orthogonalize against the normal
                    var normal = vertexBufferData[vertexIndex].Normal;
                    var tangent = tangentSum - normal * Vector3.Dot(normal, tangentSum);
                    if (tangent.LengthSquared() < 1e-10f)
                        continue;

                    tangent = Vector3.Normalize(tangent);
                    vertexBufferData[vertexIndex].Tangent = tangent;

                    var bitangent = Vector3.Cross(normal, tangent);
                    if (Vector3.Dot(bitangent, bitangentSums[vertexIndex]) < 0)
                        bitangent = -bitangent;

                    vertexBufferData[vertexIndex].Bitangent = bitangent;
                }
            }

            if (faceCount == 0)
            {
                message = "No faces found";
                return false;
            }
        }
        
        message = string.Empty;
        return true;
    }
    #endregion

    #region Skinning extraction
    /// <summary>
    /// Per-vertex joint influences matching the layout consumed by the skinning compute shader.
    /// </summary>
    [StructLayout(LayoutKind.Explicit, Size = Stride)]
    public struct SkinWeightDef
    {
        [FieldOffset(0)]
        public Int4 JointIndices;

        [FieldOffset(16)]
        public Vector4 Weights;

        internal const int Stride = 32;
    }

    private int GetOrCreateSkeleton(Skin skin, SceneSetup sceneSetup)
    {
        if (_skeletonIndicesForSkins.TryGetValue(skin, out var existingIndex))
            return existingIndex;

        var skeletonIndex = sceneSetup.Skeletons.Count;
        var jointCount = skin.JointsCount;
        var skeleton = new SceneSetup.SceneSkeleton
                           {
                               JointNames = new string[jointCount],
                               ParentIndices = new int[jointCount],
                               RestLocalTransforms = new SceneSetup.Transform[jointCount],
                               InverseBindMatrices = new Matrix4x4[jointCount],
                           };

        var jointIndicesForNodes = new Dictionary<Node, int>(jointCount);
        for (var jointIndex = 0; jointIndex < jointCount; jointIndex++)
        {
            var jointNodeForIndex = skin.GetJoint(jointIndex).Joint;
            jointIndicesForNodes[jointNodeForIndex] = jointIndex;
            _jointIndicesForNodes[jointNodeForIndex] = (skeletonIndex, jointIndex);
        }

        var restPosePoints = new Point[jointCount];
        for (var jointIndex = 0; jointIndex < jointCount; jointIndex++)
        {
            var (jointNode, inverseBindMatrix) = skin.GetJoint(jointIndex);
            var t = jointNode.LocalTransform.GetDecomposed();

            skeleton.JointNames[jointIndex] = jointNode.Name;
            skeleton.InverseBindMatrices[jointIndex] = inverseBindMatrix;
            skeleton.RestLocalTransforms[jointIndex] = new SceneSetup.Transform
                                                           {
                                                               Translation = t.Translation,
                                                               Rotation = t.Rotation,
                                                               Scale = t.Scale,
                                                           };
            skeleton.ParentIndices[jointIndex] = jointNode.VisualParent != null
                                                 && jointIndicesForNodes.TryGetValue(jointNode.VisualParent, out var parentIndex)
                                                     ? parentIndex
                                                     : -1;

            if (!Matrix4x4.Decompose(jointNode.WorldMatrix, out var worldScale, out var worldRotation, out var worldTranslation))
            {
                worldRotation = Quaternion.Identity;
                worldTranslation = jointNode.WorldMatrix.Translation;
            }

            // Rest pose in object space for visualization; parent index rides in F2 so F1 keeps its width semantic
            restPosePoints[jointIndex] = new Point
                                             {
                                                 Position = worldTranslation,
                                                 Orientation = worldRotation,
                                                 Scale = Vector3.One,
                                                 Color = Vector4.One,
                                                 F1 = 1,
                                                 F2 = skeleton.ParentIndices[jointIndex],
                                             };
        }

        var pointBuffer = new BufferWithViews();
        ResourceManager.SetupStructuredBuffer(restPosePoints, Point.Stride * jointCount, Point.Stride, ref pointBuffer.Buffer);
        ResourceManager.CreateStructuredBufferSrv(pointBuffer.Buffer, ref pointBuffer.Srv);
        ResourceManager.CreateStructuredBufferUav(pointBuffer.Buffer, UnorderedAccessViewBufferFlags.None, ref pointBuffer.Uav);

        sceneSetup.Skeletons.Add(skeleton);
        _skeletonPointBuffers.Add(pointBuffer); // kept parallel to sceneSetup.Skeletons
        _skeletonIndicesForSkins[skin] = skeletonIndex;
        return skeletonIndex;
    }

    /// <summary>
    /// Converts glTF animations into per-joint curve samplers. Channels targeting nodes
    /// that aren't skeleton joints (rigid node animation) are not supported yet and skipped.
    /// </summary>
    private void ExtractAnimationClips(ModelRoot model, SceneSetup sceneSetup)
    {
        var clipIndex = 0;
        foreach (var animation in model.LogicalAnimations)
        {
            var clip = new SceneSetup.SceneAnimClip
                           {
                               Name = string.IsNullOrEmpty(animation.Name) ? $"Clip {clipIndex}" : animation.Name,
                               Duration = animation.Duration,
                           };

            _jointChannelsForClip.Clear();
            foreach (var channel in animation.Channels)
            {
                var targetNode = channel.TargetNode;
                if (targetNode == null || !_jointIndicesForNodes.TryGetValue(targetNode, out var jointRef))
                    continue;

                if (!_jointChannelsForClip.TryGetValue(jointRef, out var jointChannel))
                {
                    jointChannel = new SceneSetup.JointAnimChannel
                                       {
                                           SkeletonIndex = jointRef.SkeletonIndex,
                                           JointIndex = jointRef.JointIndex,
                                       };
                    _jointChannelsForClip[jointRef] = jointChannel;
                    clip.Channels.Add(jointChannel);
                }

                switch (channel.TargetNodePath)
                {
                    case PropertyPath.translation:
                        jointChannel.TranslationSampler = channel.GetTranslationSampler()?.CreateCurveSampler(true);
                        break;

                    case PropertyPath.rotation:
                        jointChannel.RotationSampler = channel.GetRotationSampler()?.CreateCurveSampler(true);
                        break;

                    case PropertyPath.scale:
                        jointChannel.ScaleSampler = channel.GetScaleSampler()?.CreateCurveSampler(true);
                        break;
                }
            }

            if (clip.Channels.Count > 0)
            {
                sceneSetup.AnimationClips.Add(clip);
            }

            clipIndex++;
        }
    }

    private static bool TryCreateSkinWeightsBuffer(MeshPrimitive meshPrimitive, [NotNullWhen(true)] out BufferWithViews? weightsBuffer, out string message)
    {
        weightsBuffer = null;
        if (!TryReadSkinWeights(meshPrimitive, out var weightData, out message))
            return false;

        weightsBuffer = CreateSkinWeightsBuffer(weightData);
        return true;
    }

    private static BufferWithViews CreateSkinWeightsBuffer(SkinWeightDef[] weightData)
    {
        var weightsBuffer = new BufferWithViews();
        ResourceManager.SetupStructuredBuffer(weightData, SkinWeightDef.Stride * weightData.Length, SkinWeightDef.Stride, ref weightsBuffer.Buffer);
        ResourceManager.CreateStructuredBufferSrv(weightsBuffer.Buffer, ref weightsBuffer.Srv);
        ResourceManager.CreateStructuredBufferUav(weightsBuffer.Buffer, UnorderedAccessViewBufferFlags.None, ref weightsBuffer.Uav);
        return weightsBuffer;
    }

    private static bool TryReadSkinWeights(MeshPrimitive meshPrimitive, out SkinWeightDef[] weightData, out string message)
    {
        weightData = [];

        var vertexAccessors = meshPrimitive.VertexAccessors;
        if (!vertexAccessors.TryGetValue("JOINTS_0", out var jointsAccessor)
            || !vertexAccessors.TryGetValue("WEIGHTS_0", out var weightsAccessor))
        {
            message = "Primitive of skinned mesh has no JOINTS_0/WEIGHTS_0 attributes";
            return false;
        }

        try
        {
            var joints = jointsAccessor.AsVector4Array();
            var weights = weightsAccessor.AsVector4Array();
            var count = Math.Min(joints.Count, weights.Count);
            if (count == 0)
            {
                message = "Skin attributes are empty";
                return false;
            }

            weightData = new SkinWeightDef[count];
            for (var vertexIndex = 0; vertexIndex < count; vertexIndex++)
            {
                var jointIndices = joints[vertexIndex];
                var weight = weights[vertexIndex];

                var weightSum = weight.X + weight.Y + weight.Z + weight.W;
                if (weightSum > 0.0001f)
                {
                    weight /= weightSum;
                }

                weightData[vertexIndex] = new SkinWeightDef
                                              {
                                                  JointIndices = new Int4((int)jointIndices.X,
                                                                          (int)jointIndices.Y,
                                                                          (int)jointIndices.Z,
                                                                          (int)jointIndices.W),
                                                  Weights = weight,
                                              };
            }

            message = string.Empty;
            return true;
        }
        catch (Exception e)
        {
            message = $"Failed to read skin attributes: {e.Message}";
            return false;
        }
    }
    #endregion


    #region combined child meshes
    /// <summary>
    /// Merges all mesh primitives into one mesh for MeshChildIndex -1. glTF splits a mesh into one primitive per
    /// material, so a single character is often several children. If the scene is skinned, only the primitives bound
    /// to the first skeleton are merged; they stay in bind-pose space as the glTF spec requires. Unskinned scenes get
    /// their node transforms baked in. The first primitive's material is used for the whole mesh.
    /// </summary>
    private void BuildCombinedMesh()
    {
        var skeletonIndex = -1;
        foreach (var usage in _primitiveUsages)
        {
            if (usage.SkeletonIndex < 0)
                continue;

            skeletonIndex = usage.SkeletonIndex;
            break;
        }

        var vertices = new List<PbrVertex>();
        var faces = new List<Int3>();
        var weights = skeletonIndex >= 0 ? new List<SkinWeightDef>() : null;
        SceneSetup.SceneMaterial? material = null;
        var skippedCount = 0;

        foreach (var usage in _primitiveUsages)
        {
            if (usage.SkeletonIndex != skeletonIndex)
            {
                skippedCount++;
                continue;
            }

            if (!GetMeshDataFromPrimitive(usage.Primitive, out var primitiveVertices, out var primitiveFaces, out var message))
            {
                Log.Warning($"Skipping primitive in combined mesh: {message}", this);
                continue;
            }

            SkinWeightDef[] primitiveWeights = [];
            if (weights != null && !TryReadSkinWeights(usage.Primitive, out primitiveWeights, out message))
            {
                Log.Warning($"Skipping primitive in combined mesh: {message}", this);
                continue;
            }

            var vertexOffset = vertices.Count;

            if (weights == null && !usage.WorldMatrix.IsIdentity)
            {
                var normalMatrix = Matrix4x4.Invert(usage.WorldMatrix, out var inverse)
                                       ? Matrix4x4.Transpose(inverse)
                                       : usage.WorldMatrix;
                for (var index = 0; index < primitiveVertices.Length; index++)
                {
                    ref var v = ref primitiveVertices[index];
                    v.Position = Vector3.Transform(v.Position, usage.WorldMatrix);
                    v.Normal = Vector3.Normalize(Vector3.TransformNormal(v.Normal, normalMatrix));
                    v.Tangent = Vector3.Normalize(Vector3.TransformNormal(v.Tangent, usage.WorldMatrix));
                    v.Bitangent = Vector3.Normalize(Vector3.TransformNormal(v.Bitangent, usage.WorldMatrix));
                }
            }

            vertices.AddRange(primitiveVertices);
            foreach (var face in primitiveFaces)
            {
                faces.Add(new Int3(face.X + vertexOffset, face.Y + vertexOffset, face.Z + vertexOffset));
            }

            if (weights != null)
            {
                // Weights are indexed by vertex id, so pad if a primitive has fewer weights than vertices
                for (var index = 0; index < primitiveVertices.Length; index++)
                {
                    weights.Add(index < primitiveWeights.Length
                                    ? primitiveWeights[index]
                                    : new SkinWeightDef { Weights = new Vector4(1, 0, 0, 0) });
                }
            }

            material ??= usage.Material;
        }

        if (skippedCount > 0)
            Log.Warning($"Combined mesh skips {skippedCount} primitive(s) not bound to skeleton {skeletonIndex}", this);

        if (vertices.Count == 0 || faces.Count == 0)
            return;

        var meshBuffers = new MeshBuffers();
        var faceArray = faces.ToArray();
        var vertexArray = vertices.ToArray();
        const int faceStride = 3 * 4;
        ResourceManager.SetupStructuredBuffer(faceArray, faceStride * faceArray.Length, faceStride, ref meshBuffers.IndicesBuffer.Buffer);
        ResourceManager.CreateStructuredBufferSrv(meshBuffers.IndicesBuffer.Buffer, ref meshBuffers.IndicesBuffer.Srv);
        ResourceManager.CreateStructuredBufferUav(meshBuffers.IndicesBuffer.Buffer, UnorderedAccessViewBufferFlags.None,
                                                  ref meshBuffers.IndicesBuffer.Uav);

        ResourceManager.SetupStructuredBuffer(vertexArray, PbrVertex.Stride * vertexArray.Length, PbrVertex.Stride,
                                              ref meshBuffers.VertexBuffer.Buffer);
        ResourceManager.CreateStructuredBufferSrv(meshBuffers.VertexBuffer.Buffer, ref meshBuffers.VertexBuffer.Srv);
        ResourceManager.CreateStructuredBufferUav(meshBuffers.VertexBuffer.Buffer, UnorderedAccessViewBufferFlags.None,
                                                  ref meshBuffers.VertexBuffer.Uav);

        _combinedMesh = meshBuffers;
        _combinedMaterial = material?.PbrMaterial;
        _combinedSkinWeights = weights != null ? CreateSkinWeightsBuffer(weights.ToArray()) : null;
        meshBuffers.SkinWeightsBuffer = _combinedSkinWeights;
        _combinedSkeletonIndex = skeletonIndex;
    }

    private void DisposeCombinedMesh()
    {
        _combinedMesh?.Dispose();
        _combinedSkinWeights?.Dispose();
        _combinedMesh = null;
        _combinedSkinWeights = null;
        _combinedMaterial = null;
        _combinedSkeletonIndex = -1;
    }

    /** Distance of the farthest vertex from the mesh origin, which is the pivot of glTF chunks. */
    private static float BoundingRadius(PbrVertex[] vertices)
    {
        var maxLengthSquared = 0f;
        foreach (var vertex in vertices)
        {
            maxLengthSquared = MathF.Max(maxLengthSquared, vertex.Position.LengthSquared());
        }

        return MathF.Sqrt(maxLengthSquared);
    }

    private readonly record struct PrimitiveUsage(MeshPrimitive Primitive, Matrix4x4 WorldMatrix, SceneSetup.SceneMaterial? Material, int SkeletonIndex);

    private readonly List<PrimitiveUsage> _primitiveUsages = new();
    private MeshBuffers? _combinedMesh;

    /** Owned here rather than by the chunk mesh, whose Dispose leaves side buffers alone. */
    private BufferWithViews? _chunkAttributesBuffer;
    private BufferWithViews? _combinedSkinWeights;
    private PbrMaterial? _combinedMaterial;
    private int _combinedSkeletonIndex = -1;
    private bool _combineChildMeshes;
    private bool _fileChanged;
    private bool _fileHasSkins;
    #endregion

    private readonly Dictionary<string, SceneSetup.SceneMaterial> _sceneMaterialsByName = new();
    private readonly Dictionary<MeshPrimitive, MeshBuffers> _meshBuffersForPrimitives = new();
    private readonly Dictionary<MeshPrimitive, int> _chunkDefIndicesForPrimitives = new();
    private readonly Dictionary<MeshPrimitive, BufferWithViews> _skinWeightsForPrimitives = new();
    private readonly Dictionary<Skin, int> _skeletonIndicesForSkins = new();
    private readonly List<BufferWithViews> _skeletonPointBuffers = new();
    private readonly Dictionary<Node, (int SkeletonIndex, int JointIndex)> _jointIndicesForNodes = new();
    private readonly Dictionary<(int SkeletonIndex, int JointIndex), SceneSetup.JointAnimChannel> _jointChannelsForClip = new();
    
    private bool _combineBuffer;
    private float _offsetRoughness;
    private float _offsetMetallic;
    private static SamplerState? _combineChannelsSampler;
    private bool _updateTriggered;

    #region implement graph node interfaces
    InputSlot<string> IDescriptiveFilename.SourcePathSlot => Path;

    private string _lastFilePath = string.Empty;

    IStatusProvider.StatusLevel IStatusProvider.GetStatusLevel()
    {
        return string.IsNullOrEmpty(_lastErrorMessage) ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;
    }

    string IStatusProvider.GetStatusMessage()
    {
        return _lastErrorMessage;
    }

    private void ShowError(string message)
    {
        _lastErrorMessage = message;
        Log.Warning(_lastErrorMessage, this);
    }

    private string _lastErrorMessage = string.Empty;
    #endregion


    
    
    [Input(Guid = "292e80cf-ba31-4a50-9bf4-83712430f811")]
    public readonly InputSlot<string> Path = new();

    [Input(Guid = "D02F41A6-1A6B-4A6E-8D6C-A28873C79F2C")]
    public readonly InputSlot<SceneSetup> Setup = new();
    
    [Input(Guid = "57F129AE-0B2E-465D-8C0E-F6259FDD37CE")]
    public readonly InputSlot<bool> CombineBuffer = new();
    
    
    [Input(Guid = "EF7075E9-4BC2-442E-8E0C-E03667FF2E0A")]
    public readonly InputSlot<bool> TriggerUpdate = new();

    [Input(Guid = "D7AE3173-C490-47CF-8D4B-4C25102F6904")]
    public readonly InputSlot<float> OffsetRoughness = new();

    [Input(Guid = "49237499-9B1E-4371-AFAC-4E3394868370")]
    public readonly InputSlot<float> OffsetMetallic = new();

    [Input(Guid = "FB325383-754A-4702-AFF2-C19E16363460")]
    public readonly InputSlot<int> MeshChildIndex = new();
}