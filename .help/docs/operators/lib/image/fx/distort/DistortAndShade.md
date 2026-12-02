# DistortAndShade

*in [Lib.image.fx.distort](README.md)*

Distorts ImageA by scaling it away from a center point, with the amount controlled by ImageB. This can look like textured glass.

The red and green channels of ImageB scale the horizontal and vertical distortion. ImageB can also blend a shading color over the result.

AKA: refract, glass, lens

See also: [Displace], [Steps], [DetectEdges], [FakeLight]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ImageA** (Texture2D Required) | — |
| **ImageB** (Texture2D Required) | Its red and green channels control the horizontal and vertical distortion. |
| **Displacement** (Single) | Strength of the distortion. Negative values scale towards the center. |
| **Center** (Vector2) | Point (in UV coordinates, 0..1) that ImageA is scaled away from. |
| **Shading** (Single) | Blends ShadeColor over the result, weighted by ImageB. |
| **ShadeColor** (Vector4) | Color blended over the result with Shading. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

