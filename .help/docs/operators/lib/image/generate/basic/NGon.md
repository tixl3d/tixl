# NGon

*in [Lib.image.generate.basic](README.md)*

Renders a regular polygon shape with optionally rounded or curved edges.

AKA: polygon, triangle, hexagon, star, shape

See also: [NGonGradient], [Blob], [RoundedRect], [Rings], [RadialGradient], [LinearGradient]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Fill** (Vector4) | — |
| **Background** (Vector4) | — |
| **Sides** (Single) | — |
| **Radius** (Single) | — |
| **Curvature** (Single) | Bends the edges outward (convex) or inward (concave). Extreme values can invert the shape. |
| **Blades** (Single) | Offsets every second edge to create sharp corners |
| **Feather** (Single) | Width of the soft outer edge. 0 gives a hard edge. |
| **Round** (Single) | Rounds the whole shape. |
| **FeatherBias** (Single) | Weights the feathering toward the inner or outer side of the edge. |
| **Position** (Vector2) | X/Y position, in relative units. |
| **Rotate** (Single) | Rotates the object around its center |
| **Resolution** (Int2) | Output resolution in pixels. Set to 0 for dynamic resolution. |
| **BlendMode** (Int32) | Blend mode used to combine the shape with the connected Image. Ignored without an Image. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

