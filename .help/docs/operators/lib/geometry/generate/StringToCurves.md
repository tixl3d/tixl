# StringToCurves

*in [Lib.geometry.generate](README.md)*

Lays out text with a TrueType or OpenType font and outputs the glyph outlines as curves.

Each glyph becomes one part of closed cubic-bezier curve primitives, with HandleIn and HandleOut as point attributes and the part attributes CodePoint, GlyphId, CharIndex, WordIndex, LineIndex and Advance for selection and styling downstream. Size is the em height in scene units; LetterSpacing adds tracking relative to it, and Position moves the whole block. Weight drives a variable font's wght axis (Inter Variable: 100..900); Axis and AxisValue set one more axis by its four-letter tag (e.g. opsz). Static fonts ignore them. Whitespace advances the layout but produces no geometry. Flatten with [CurvesToPoints] to draw as lines, or fill with [ExtrudeCurves].

AKA: text to curves, font, outlines, typography, glyphs

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Text** (String) | — |
| **Path** (String) | Font file (.ttf, .otf or .ttc). |
| **Size** (Single) | — |
| **LineSpacing** (Single) | Line spacing as multiple of the font's line height. |
| **LetterSpacing** (Single) | Extra space between characters as a fraction of Size. Negative values tighten the text. |
| **HorizontalAlign** (Int32) | Horizontal alignment of the lines. |
| **VerticalAlign** (Int32) | — |
| **Kerning** (Boolean) | Applies the kerning of the font. |
| **Weight** (Single) | — |
| **Axis** (String) | Four-letter tag of an additional variable font axis, e.g. opsz. |
| **AxisValue** (Single) | Value for the axis set in Axis. |
| **Pivot** (Vector2) | Position of each glyph's part pivot within its bounding box: -1 is left/bottom, 1 is right/top. |
| **Position** (Vector3) | Offsets the whole text block, including the part pivots. |

## Outputs
| Name | Type |
|---|---|
| **Curves** | T3.Core.DataTypes.Geometry |
| **GlyphCount** | System.Int32 |

