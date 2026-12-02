namespace Examples.Lib.mesh;

[Guid("0dc35ef6-55d1-4528-a308-723e817229ea")]
internal sealed class DrawMeshLodFieldExample : Instance<DrawMeshLodFieldExample>
{
    [Output(Guid = "d40ee7c1-0819-4ce6-8473-08789d27e4fb")]
    public readonly Slot<Texture2D> Image = new();
}
