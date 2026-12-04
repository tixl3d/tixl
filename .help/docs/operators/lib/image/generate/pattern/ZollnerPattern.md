# ZollnerPattern

*in [Lib.image.generate.pattern](README.md)*

Generates the pattern of the Zöllner illusion: parallel bars crossed by short hooks that make the bars appear tilted.

Originally programmed for [WorksForEverybody]. The RGB channels of a connected Image can modulate bar width, hook length and hook rotation.

AKA: illusion, optical, zollner

See also: [FraserGrid], [Raster], [CheckerBoard], [SinForm]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Fill** (Vector4) | Color of the bars and hooks. |
| **Background** (Vector4) | — |
| **Stretch** (Vector2) | Stretches the pattern horizontally and vertically. |
| **Offset** (Vector2) | Moves the pattern. |
| **Scale** (Single) | — |
| **Rotate** (Single) | — |
| **Feather** (Single) | Softness of the edges. |
| **BarWidth** (Single) | Thickness of the center bars. |
| **HookRotation** (Single) | Shifts every second space between the bars |
| **HookLength** (Single) | — |
| **HookWidth** (Single) | — |
| **RowSwift** (Single) | Shifts the picture elements with increasing intensity towards the edge |
| **RAffects_BarWidth** (Single) | — |
| **GAffects_HookLength** (Single) | — |
| **BAffects_HookRotation** (Single) | — |
| **Resolution** (Int2) | — |
| **AmplifyIllusion** (Single) | Rotates bars in pairs in opposite directions |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

