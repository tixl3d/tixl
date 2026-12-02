# Image2dSDF

*in [Lib.field.generate.sdf](README.md)*

Uses the grayscale of a texture as distance data, projected onto the XY plane and extruded infinitely along Z.

Bright areas are on the surface; darker values are further away, scaled by SdfScale. Outside of the image area the distance grows with the distance to the image border. This works well with distance textures from [JumpFloodFill]. Use [PushPullSDF] or Offset to grow the shape and [CombineSDF] with Intersect to limit its depth.

Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance].

See also: [HeightMapSdf]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SdfImage** (Texture2D Required) | Distance texture. Only the red channel is used. |
| **SdfScale** (Single) | Distance in world units for a texture value of 0 (black). |
| **ImageSize** (Vector2) | Size of the image area on the XY plane in world units. |
| **Offset** (Single) | Added to the distance. Negative values grow the shape. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

