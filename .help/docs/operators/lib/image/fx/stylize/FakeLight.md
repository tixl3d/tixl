# FakeLight

*in [Lib.image.fx.stylize](README.md)*

Applies fake lighting to an image by treating its brightness as a height map.

The slope of the height map is used to look up a light map, which creates an embossed, shaded look.

AKA: emboss, bevel, relief, shading, normal

See also: [Steps], [DetectEdges], [DistortAndShade], [Displace]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **HeightMap** (Texture2D Required) | — |
| **LightMap** (Texture2D Relevant) | — |
| **Amount** (Single) | — |
| **Specularity** (Single) | — |
| **Shade** (Single) | — |
| **Twist** (Single) | — |
| **Direction** (Vector2) | — |
| **HighlightColor** (Vector4) | — |
| **MidColor** (Vector4) | — |
| **BlurRadius** (Single) | — |
| **SampleRadius** (Single) | — |
| **Resolution** (Int2) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

