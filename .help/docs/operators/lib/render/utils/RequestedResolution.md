# RequestedResolution

*in [Lib.render.utils](README.md)*

Returns the resolution requested by the current context, e.g. the resolution of the [RenderTarget] this subgraph is rendered into.

This allows using that resolution at an earlier point of the graph, e.g. to size textures or as a shader parameter.

See also: [SetRequestedResolution]

## Outputs
| Name | Type |
|---|---|
| **Size** | T3.Core.DataTypes.Vector.Int2 |
| **Width** | System.Int32 |
| **Height** | System.Int32 |
| **AspectRatio** | System.Single |

