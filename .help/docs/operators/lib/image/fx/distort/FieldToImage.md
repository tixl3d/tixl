# FieldToImage

*in [Lib.image.fx.distort](README.md)*

Renders a 2D slice of an SDF field into an image.

The field is sampled on the XY plane at the given SliceDepth. The distance is either mapped to a color gradient or the color of the field is used directly.

AKA: sdf, slice, distancefield

See also: [VisualizeFieldDistance], [RaymarchField]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Field** (ShaderGraphNode) | The SDF field to render. Must be connected. |
| **Center** (Vector2) | Shifts the sampled area. |
| **SliceDepth** (Single) | Z position of the sampled plane. |
| **Scale** (Single) | Size of the sampled area. At 1 the image height covers field coordinates -1 to 1. |
| **Rotate** (Single) | Rotation in degrees. |
| **Mode** (Int32) | MapDistanceToColor: Maps the field distance through Range, GainAndBias and the Gradient.<br/>UseColor: Outputs the color of the field. Range and Gradient are ignored. |
| **Range** (Vector2) | Distances mapped to the left (X) and right (Y) end of the gradient. |
| **GainAndBias** (Vector2) | — |
| **PingPong** (Boolean) | Mirrors the gradient on every repetition. |
| **Repeat** (Boolean) | Repeats the gradient outside of Range. |
| **Gradient** (Gradient) | — |
| **Resolution** (Int2) | — |
| **OutputFormat** (Format) | — |
| **GenerateMips** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

