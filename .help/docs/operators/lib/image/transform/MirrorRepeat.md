# MirrorRepeat

*in [Lib.image.transform](README.md)*

Shifts, slices or mirrors an image to create endless textures or kaleidoscopic patterns, especially when combined with itself.

AKA: mirror, kaleidoscope, symmetry, repeat, fold

See also: [KochKaleidoskope], [TransformImage], [RadialRepeat], [VoronoiCells], [SubdivisionStretch]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **RotateMirror** (Single) | Rotates the result |
| **RotateImage** (Single) | Rotates the incoming image before it is mirrored |
| **Width** (Single) | Defines the distance between the mirrors. A smaller distance means many mirrored stripes. |
| **Offset** (Single) | Offsets the result along the mirror axis |
| **OffsetEdge** (Single) | — |
| **Offsetimage** (Vector2) | Offsets the image before it is mirrored |
| **ShadeAmount** (Single) | Darkens one side of each mirrored stripe.<br/><br/>Tips:<br/>- Combined with a small Width this creates a fanfold effect. |
| **ShadeColor** (Vector4) | Defines the color that is used for shading |
| **Resolution** (Int2) | Resolution of the result in pixels. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

