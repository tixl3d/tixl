using T3.Graphics.Compat;

namespace Lib.render._dx11.api;

[Guid("c2078514-cf1d-439c-a732-0d7b31b5084a")]
internal sealed class SrvFromTexture2d : Instance<SrvFromTexture2d>
{
    [Output(Guid = "{DC71F39F-3FBA-4FC6-B8EF-CE57C82BF78E}")]
    public readonly Slot<ShaderResourceView> ShaderResourceView = new();

    public SrvFromTexture2d()
    {
        ShaderResourceView.UpdateAction += Update;
    }

    private void Update(EvaluationContext context)
    {
        // The view is shared and goes away with its texture. One owned here would keep a disposed texture's memory
        // allocated until the next update, which never comes for an unused operator.
        var texture = Texture.GetValue(context);
        if (texture == null)
        {
            ShaderResourceView.Value = null;
            return;
        }

        var isDepth = (texture.Description.BindFlags & BindFlags.DepthStencil) > 0;
        ShaderResourceView.Value = isDepth
                                       ? SrvManager.GetSrvForDepthTexture(texture)
                                       : SrvManager.GetSrvForTexture(texture);
    }

    [Input(Guid = "{D5AFA102-2F88-431E-9CD4-AF91E41F88F6}")]
    public readonly InputSlot<Texture2D> Texture = new();
}