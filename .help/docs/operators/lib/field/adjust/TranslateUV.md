# TranslateUV

*in [Lib.field.adjust](README.md)*

Moves the texture coordinates of the incoming SDF along the X, Y and Z axes without moving the shape.

This shifts textures applied with [SetMaterial] and the local mapping modes of [RaymarchField]. To scale the coordinates use TextureScale in [RaymarchField].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode) | — |
| **Translation** (Vector3) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

