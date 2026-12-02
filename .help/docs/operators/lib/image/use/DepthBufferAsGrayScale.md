# DepthBufferAsGrayScale

*in [Lib.image.use](README.md)*

Converts a depth buffer into a grayscale texture of linear scene depth.

NearFarRange must match the near and far clip planes of the camera that rendered the depth buffer.

AKA: depth, zbuffer, distance

See also: [RenderTarget], [ColorGradeDepth]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | Depth buffer, e.g. the DepthBuffer output of a [RenderTarget]. |
| **NearFarRange** (Vector2) | Near and far clip planes of the camera. |
| **OutputRange** (Vector2) | Depth values mapped to 0 and 1 of the output. If both are 0, the linear depth is output unchanged. |
| **ClampOutput** (Boolean) | Clamps the result to the range 0 to 1. |
| **Mode** (Int32) | 0 outputs the linear scene depth. 1 uses a legacy normalized depth formula that was used for depth of field. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

