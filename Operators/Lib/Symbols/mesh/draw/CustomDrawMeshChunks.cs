using T3.Core.Utils;

namespace Lib.mesh.draw;

[Guid("9c56088a-cef4-49d1-8f7d-b11d72fe641d")]
internal sealed class CustomDrawMeshChunks : Instance<CustomDrawMeshChunks>
{
    private enum ShadingModes
    {
        Shaded = 0,
        Flat = 1,
        Unlit = 2,
    }

    [Output(Guid = "b9c33a97-1b54-46eb-8774-19f388be3da2", DirtyFlagTrigger = DirtyFlagTrigger.Always)]
    public readonly Slot<Command> Output = new();

    [Output(Guid = "4fcf25f8-c5d2-41d4-b019-039038151850")]
    public readonly Slot<string> OutShaderCode = new();

    [Input(Guid = "a6f4cb80-ed5e-4824-bbee-968c10a6a6bf")]
    public readonly InputSlot<BufferWithViews> GPoints = new();

    [Input(Guid = "6d4337b7-ad8f-46c1-9e4f-1a02db39e722")]
    public readonly InputSlot<MeshBuffers> Mesh = new();

    [Input(Guid = "0c9a14a8-ea56-406d-b546-42b1521bdcf1")]
    public readonly InputSlot<BufferWithViews> ChunkIndices = new();

    [Input(Guid = "6275129c-3a46-49eb-b2c3-5d0a21f2196b")]
    public readonly InputSlot<string> ShaderCode = new();

    [Input(Guid = "beb2c4f4-23f8-4fb1-ab1a-9cd30b7649f3")]
    public readonly InputSlot<float> A = new();

    [Input(Guid = "e5f2353c-26fc-4db0-99d0-ba9a2e65b96b")]
    public readonly InputSlot<float> B = new();

    [Input(Guid = "001ff8f6-f8a9-473a-b3ad-0b313f8ee1c0")]
    public readonly InputSlot<float> C = new();

    [Input(Guid = "4bdec550-776e-4403-860d-5a0870a28300")]
    public readonly InputSlot<float> D = new();

    [Input(Guid = "bf1812d9-ca0a-4e54-a08a-518e14114309")]
    public readonly InputSlot<Vector3> Offset = new();

    [Input(Guid = "8797ba70-f75a-47e6-818c-1af58632e736")]
    public readonly InputSlot<Vector2> GainAndBias = new();

    [Input(Guid = "4ae8d11b-56f9-4293-b11c-b38f045fa9e0")]
    public readonly InputSlot<Gradient> Gradient = new();

    [Input(Guid = "fe8c63fd-cc6f-42a8-9c9f-d7822cde1a6d")]
    public readonly InputSlot<Texture2D> Image = new();

    [Input(Guid = "d8a1c8d3-6e03-44ce-9fea-d93908e328ac")]
    public readonly InputSlot<ShaderGraphNode> FragmentField = new();

    [Input(Guid = "d448b63e-45b5-4672-aef6-174599582d61")]
    public readonly InputSlot<Vector4> Color = new();

    [Input(Guid = "8b7d4a79-dc3c-41c9-af74-ffdf829a5e19", MappedType = typeof(ShadingModes))]
    public readonly InputSlot<int> Shading = new();

    [Input(Guid = "ee4bdc0b-6396-48b1-a00f-8e3a5511e940")]
    public readonly InputSlot<float> Size = new();

    [Input(Guid = "e5564d78-3ef1-43fe-9196-4a24b4347f5d")]
    public readonly InputSlot<bool> UseF1ForSize = new();

    [Input(Guid = "72713135-4d07-4088-8c2d-b47842d05b5f")]
    public readonly InputSlot<bool> UseStretch = new();

    [Input(Guid = "37a9f85e-6261-4d55-84ee-453dba31b18e")]
    public readonly InputSlot<float> AlphaCutOff = new();

    [Input(Guid = "234cba02-c58f-48b9-a801-2ead89c0f808")]
    public readonly InputSlot<float> ShadowOffset = new();

    [Input(Guid = "f6467ac2-67b2-4b7f-b943-1f9047868897")]
    public readonly InputSlot<float> ShadowBias = new();

    [Input(Guid = "0ab88642-1075-4025-8eb3-ad9e9fb6b4e4")]
    public readonly InputSlot<Vector4> ShadowColor = new();

    [Input(Guid = "39713fab-d6da-4e3a-9699-c8f58a2bc20e")]
    public readonly InputSlot<CullMode> CullMode = new();

    [Input(Guid = "14053dc8-ae9a-4b1d-83ec-7e0594db2aaf", MappedType = typeof(FillMode))]
    public readonly InputSlot<int> FillMode = new();

    [Input(Guid = "d02cb45a-5ecf-4fe6-af29-172591f970d9", MappedType = typeof(SharedEnums.BlendModes))]
    public readonly InputSlot<int> BlendMode = new();

    [Input(Guid = "619889f1-a59d-4d64-9458-f1106c568f9e")]
    public readonly InputSlot<bool> EnableZWrite = new();

    [Input(Guid = "47fc89b1-8428-49d5-9e2c-9937051b4396")]
    public readonly InputSlot<bool> EnableZTest = new();

    [Input(Guid = "9ee3c736-8ce0-4d2f-ba06-b6789c660b29")]
    public readonly InputSlot<string> AdditionalDefines = new();

    [Input(Guid = "1d866b8f-e7af-4b47-b968-2b9042e3433f")]
    public readonly InputSlot<string> ShaderTemplatePath = new();
}
