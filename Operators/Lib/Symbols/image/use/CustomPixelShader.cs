using T3.Core.Resource.ShaderCompiling;

namespace Lib.image.use;

[Guid("46daab0e-e957-413e-826c-0699569d0e07")]
internal sealed class CustomPixelShader : Instance<CustomPixelShader>
{

        [Input(Guid = "5f90f885-0ccc-4014-a921-dc710257835a")]
        public readonly InputSlot<T3.Core.DataTypes.Texture2D> ImageA = new InputSlot<T3.Core.DataTypes.Texture2D>();

        [Input(Guid = "e63cf24c-0e01-47d4-9532-18261310315e")]
        public readonly InputSlot<T3.Core.DataTypes.Texture2D> ImageB = new InputSlot<T3.Core.DataTypes.Texture2D>();

        [Input(Guid = "674cabbd-cf31-46ac-9a1a-4f6bd727c977")]
        public readonly InputSlot<System.Numerics.Vector2> Offset = new InputSlot<System.Numerics.Vector2>();

        [Input(Guid = "3d84725a-594b-46d8-aa21-eec99026115d")]
        public readonly InputSlot<float> A = new InputSlot<float>();

        [Input(Guid = "b4895a95-5ff4-4583-9ec3-befcf0f7b18b")]
        public readonly InputSlot<float> B = new InputSlot<float>();

        [Input(Guid = "60bdd684-8005-4576-b09b-1b5d6124da1d")]
        public readonly InputSlot<float> C = new InputSlot<float>();

        [Input(Guid = "db522fd4-5cfc-49f6-9983-02ec0dd6090a")]
        public readonly InputSlot<float> D = new InputSlot<float>();

        [Input(Guid = "b4914d9d-7a39-46e1-8b45-803e1449039a")]
        public readonly InputSlot<System.Numerics.Vector2> GainAndBias = new InputSlot<System.Numerics.Vector2>();

        [Input(Guid = "e1c50230-8821-4109-8119-fd8b66b43e7f")]
        public readonly InputSlot<T3.Core.DataTypes.Gradient> Gradient = new InputSlot<T3.Core.DataTypes.Gradient>();

        [Input(Guid = "8c3ffefe-8721-4dde-b252-22eb8be02d3f")]
        public readonly InputSlot<string> ShaderCode = new InputSlot<string>();

        [Input(Guid = "c9a801ec-13fb-4ad4-b0cd-d125b5db500a")]
        public readonly InputSlot<string> AdditionalCode = new InputSlot<string>();

        [Input(Guid = "1ed14f4d-3b1e-4f24-9d83-d96005217716")]
        public readonly InputSlot<string> TemplateFile = new InputSlot<string>();

        [Input(Guid = "bce88298-e92f-4156-bc54-5505d49ddb3e", MappedType = typeof(ShaderLanguage))]
        public readonly InputSlot<int> Language = new InputSlot<int>();

        [Input(Guid = "83e06d04-02bd-40cc-8666-d5dd62a9e63e")]
        public readonly InputSlot<T3.Core.DataTypes.Vector.Int2> Resolution = new InputSlot<T3.Core.DataTypes.Vector.Int2>();

        [Input(Guid = "e0d05b9c-d433-4b9d-8e70-db2f7993d628")]
        public readonly InputSlot<T3.Graphics.Format> TextureFormat = new InputSlot<T3.Graphics.Format>();

        [Input(Guid = "92fdfa08-e7da-4a71-9145-277b74c93729")]
        public readonly InputSlot<bool> GenerateMips = new InputSlot<bool>();

        [Input(Guid = "a965b7d3-c78f-4da7-ae70-c461cc9b173c")]
        public readonly InputSlot<bool> Clear = new InputSlot<bool>();

        [Input(Guid = "b898c5a9-1c4b-4958-a7c1-01c27da10f6a")]
        public readonly MultiInputSlot<T3.Graphics.Compat.ShaderResourceView> ShaderResources = new MultiInputSlot<T3.Graphics.Compat.ShaderResourceView>();

        [Input(Guid = "2dc4d202-2ee5-4d4d-b1b2-234a0b21ab94")]
        public readonly MultiInputSlot<T3.Graphics.Compat.Buffer> ConstantBuffers = new MultiInputSlot<T3.Graphics.Compat.Buffer>();

        [Input(Guid = "8ea35e89-137a-4cb3-b26d-ba6bd9e5ce12")]
        public readonly MultiInputSlot<T3.Graphics.Compat.SamplerState> CustomSampler = new MultiInputSlot<T3.Graphics.Compat.SamplerState>();

    [Output(Guid = "12fcfd9e-1c2f-46fc-b570-83b93ec7d101")]
    public readonly Slot<Texture2D> TextureOutput = new();

        [Output(Guid = "163afb2e-2c9d-46b6-8959-a7736912d3f5")]
        public readonly Slot<string> ShaderCode_ = new Slot<string>();
}