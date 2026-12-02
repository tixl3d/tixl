# HeightMapSdf

*in [Lib.field.generate.sdf](README.md)*

Generates a terrain-like SDF from a height map texture.

The texture is projected onto the XZ plane and its brightness lifts the surface along Y. The texture repeats infinitely. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance].

See also: [Image2dSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SdfImage** (Texture2D Required) | Grayscale height map. Only the red channel is used. |
| **DisplacementHeight** (Single) | Height in world units for a texture value of 1. |
| **UvScale** (Single) | Size of the texture in world units. Larger values stretch the texture. |
| **UvStretch** (Vector2) | Per-axis multiplier for the UV coordinates. Larger values repeat the texture more often. |
| **UvOffset** (Vector2) | Offset of the texture in UV space. |
| **MaxHeight** (Single) | Upper limit for the height. Higher values are cut off flat. |
| **MaxSlope** (Single) | Expected maximum steepness of the terrain. Increase it to reduce raymarching artifacts on steep slopes. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

