# CompareImages

*in [Lib.image.analyze](README.md)*

Shows two images side by side, split by a movable border, to compare an image effect before and after.

The border also displays [ImageLevels] graphs of both images along the split line.

See also: [ImageLevels], [WaveForm]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | Image shown on the first side of the border. |
| **Texture2d2** (Texture2D Required) | Image shown on the second side of the border. |
| **Rotate** (Single) | Rotation of the border in degrees. |
| **Center** (Vector2) | — |
| **IntensityRange** (Single) | Size of the level graph displayed along the border. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

