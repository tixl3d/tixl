using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using T3.Graphics;
using T3.Graphics.Compat;
using T3.Core.Logging;

namespace T3.Core.Resource;

/// <summary>
/// A helper class that manages the creating of srv's for textures
/// </summary>
public static class SrvManager
{
    public static ShaderResourceView GetSrvForTexture(Texture2D texture)
    {
        if (_srvForTextures.TryGetValue(texture, out var srv)
            && !srv.IsDisposed)
        {
            return srv;
        }

        // An operator output can outlive its texture; a new view would keep being recreated for nothing.
        if (texture.IsDisposed)
            return null;

        srv = CreateNewSrv(texture);
        if (srv == null)
            return null;
            
        _srvForTextures.AddOrUpdate(texture, srv);
        return srv;
    }

    /// <summary>
    /// Reads a depth buffer as R32_Float. Separate from <see cref="GetSrvForTexture"/>, which returns null for
    /// depth buffers so previews skip them.
    /// </summary>
    public static ShaderResourceView GetSrvForDepthTexture(Texture2D texture)
    {
        if (_srvForDepthTextures.TryGetValue(texture, out var srv)
            && !srv.IsDisposed)
        {
            return srv;
        }

        if (texture.IsDisposed)
            return null;

        try
        {
            srv = new ShaderResourceView(ResourceManager.Device, texture, _depthSrvDescription);
        }
        catch (Exception e)
        {
            Log.Warning("Could not create ShaderResourceView for depth texture. " + e.Message);
            return null;
        }

        _srvForDepthTextures.AddOrUpdate(texture, srv);
        return srv;
    }

    private static ShaderResourceView CreateNewSrv(Texture2D texture)
    {
        try
        {
            //Log.Debug($"Create srv for {texture.Description.Width}×{texture.Description.Height}");
            return (texture.Description.BindFlags & BindFlags.DepthStencil) > 0 
                       ? null : // skip here for depth/stencil to prevent warning below
                       new ShaderResourceView(ResourceManager.Device, texture);
        }
        catch (Exception e)
        {
            Log.Warning("SrvManager::CreateNewSrv(...) - Could not create ShaderResourceView for texture. " + e.Message);
            return null;
        }
    }


    /// <summary>
    /// Call once per frame: a view keeps the memory of its texture allocated even after the texture was disposed.
    /// </summary>
    public static void RemoveForDisposedTextures()
    {
        RemoveForDisposedTextures(_srvForTextures);
        RemoveForDisposedTextures(_srvForDepthTextures);
    }

    private static void RemoveForDisposedTextures(ConditionalWeakTable<Texture2D, ShaderResourceView> srvForTextures)
    {
        _keysForRemoval.Clear();
        foreach (var pair in (IEnumerable<KeyValuePair<Texture2D, ShaderResourceView>>)srvForTextures)
        {
            if (pair.Key.IsDisposed)
            {
                _keysForRemoval.Add(pair);
            }
        }

        foreach (var (texture,srv) in _keysForRemoval)
        {
            //Log.Debug("Disposing SRV...");
            srvForTextures.Remove(texture);
            srv.Dispose();
        }

        _keysForRemoval.Clear();
    }

    /// <summary>
    /// Weak by texture: a texture an operator dropped without disposing must not be kept alive by its view,
    /// or neither can ever be collected.
    /// </summary>
    private static readonly ConditionalWeakTable<Texture2D, ShaderResourceView> _srvForTextures = new();

    private static readonly ConditionalWeakTable<Texture2D, ShaderResourceView> _srvForDepthTextures = new();

    private static readonly ShaderResourceViewDescription _depthSrvDescription
        = new()
              {
                  Format = Format.R32_Float,
                  Dimension = ShaderResourceViewDimension.Texture2D,
                  Texture2D = new ShaderResourceViewDescription.Texture2DResource
                                  {
                                      MipLevels = 1,
                                      MostDetailedMip = 0
                                  }
              };

    private static readonly List<KeyValuePair<Texture2D, ShaderResourceView>> _keysForRemoval = new();
}