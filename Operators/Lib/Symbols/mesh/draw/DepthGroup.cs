namespace Lib.mesh.draw;

[Guid("a0ff92b3-247a-4a30-a330-f5599dbcf3f6")]
internal sealed class DepthGroup : Instance<DepthGroup>
{
    [Output(Guid = "cc71e445-0ea3-4e77-8b68-944f96b22d25", DirtyFlagTrigger = DirtyFlagTrigger.Always)]
    public readonly Slot<Command> Output = new();

    [Input(Guid = "71d31327-3664-4388-af17-8d06f0039e3b")]
    public readonly MultiInputSlot<Command> Draws = new();

    internal enum Modes { None = 4, Culling = 0, Lod = 1, Both = 2 }
    internal const string ModeVariable = "TiXL.DepthGroup.Mode";

    [Input(Guid = "48d48e4c-76e6-4b30-9439-39754418f086", MappedType = typeof(Modes))]
    public readonly InputSlot<int> Mode = new();

    private readonly List<(Slot<Command> Draw, float Depth)> _visibilityDraws = new();

    public DepthGroup() => Output.UpdateAction = Update;

    private void Update(EvaluationContext context)
    {
        var draws = Draws.CollectedInputs;
        var objectToCamera = context.ObjectToWorld * context.WorldToCamera;
        var mode = Mode.GetValue(context);
        var hadPrevious = context.IntVariables.TryGetValue(ModeVariable, out var previous);
        context.IntVariables[ModeVariable] = mode;
        _visibilityDraws.Clear();
        try
        {
            foreach (var draw in draws)
            {
                if (draw.Parent is not DrawMeshLod mesh)
                {
                    draw.GetValue(context);
                    continue;
                }

                // Depth-writing draws populate the target first. Camera-space centers only
                // prioritize indirect draws; the depth buffer decides visibility per pixel.
                var center = Vector3.Transform(mesh.LodCenter.GetValue(context), objectToCamera);
                _visibilityDraws.Add((draw, -center.Z));
            }

            _visibilityDraws.Sort(static (a, b) => a.Depth.CompareTo(b.Depth));
            foreach (var item in _visibilityDraws)
                item.Draw.GetValue(context);
        }
        finally
        {
            _visibilityDraws.Clear();
            Draws.DirtyFlag.Clear();
            if (hadPrevious)
                context.IntVariables[ModeVariable] = previous;
            else
                context.IntVariables.Remove(ModeVariable);
        }
    }
}
