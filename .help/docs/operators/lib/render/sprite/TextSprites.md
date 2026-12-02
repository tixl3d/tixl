# TextSprites

*in [Lib.render.sprite](README.md)*

Creates points and sprites from text that can be animated and then rendered with [DrawPointSprites] or [DrawPointSpritesShaded].

This operator loads a BMFont font definition with the matching MSDF (multichannel signed distance field) texture and generates a set of buffers that can be modified and combined with other operators.

The point buffer includes position, orientation, color, F1, F2 and scale for each character. The sprite buffer contains additional attributes for rendering like texture coordinates, pivot, size and layout information.

AKA: typography, font, glyphs, letters, msdf

Tips:
- The point buffer can be replaced with another buffer (e.g. from [RadialPoints]).
- For basic text rendering, consider using [Text].

See also: [Text], [DrawPointSprites]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Text** (String) | — |
| **Filepath** (String) | Path to a BMFont .fnt file. The MSDF .png texture with the same name is loaded from the same folder. |
| **Color** (Vector4) | — |
| **Size** (Single) | — |
| **Spacing** (Single) | Additional spacing between characters in font pixel units. |
| **LineHeight** (Single) | Factor applied to the line height of the font. |
| **Position** (Vector3) | — |
| **VerticalAlign** (Int32) | — |
| **HorizontalAlign** (Int32) | — |
| **OffsetBaseLine** (Single) | Shifts the characters vertically relative to the baseline, in font pixel units. |
| **GroupSeparator** (String) | Splits the text into groups for animation. Empty means a space, \n means a line break. Line breaks start a new group only for whitespace separators. |
| **HideSeparator** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **PointBuffer** | T3.Core.DataTypes.BufferWithViews |
| **SpriteBuffer** | T3.Core.DataTypes.BufferWithViews |
| **Texture** | T3.Core.DataTypes.Texture2D |
| **GroupCount** | System.Int32 |

