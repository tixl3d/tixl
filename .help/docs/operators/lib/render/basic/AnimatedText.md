# AnimatedText

*in [Lib.render.basic](README.md)*

Draws text whose characters or words build in and out one after another.

Combines [TextSprites], [TextBuildup] and [DrawPointSprites] with the most useful parameters. Each unit moves from a hidden state (offset, rotation, scale and the edges of the gradient) to its resting place when RangeEnd passes its index, and leaves again when RangeStart passes it.

AKA: text animation, typewriter, reveal, kinetic typography, build in

Tips:
- Animate RangeEnd from 0 to the number of words with linear keyframes, or set RangeMode to Normalized and animate it from 0 to 1.
- Separate phrases with a GroupSeparator like "," to animate them as a whole.
- For full control, combine [TextSprites], [TextBuildup] and [DrawPointSprites] directly.

See also: [Text], [TextSprites], [TextBuildup]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Text** (String) | — |
| **Font** (String) | Path to a BMFont .fnt file. The MSDF .png texture with the same name is loaded from the same folder. |
| **Color** (Vector4) | — |
| **Size** (Single) | — |
| **Spacing** (Single) | Additional spacing between characters in font pixel units. |
| **Position** (Vector3) | — |
| **VerticalAlign** (Int32) | — |
| **HorizontalAlign** (Int32) | — |
| **LineHeight** (Single) | — |
| **GroupSeparator** (String) | Splits the text into the groups that are animated together. Empty means a space, \n means a line break. Line breaks start a new group only for whitespace separators. |
| **Unit** (Int32) | Animates single characters, or the groups defined by GroupSeparator. |
| **RangeMode** (Int32) | Index measures RangeStart and RangeEnd in units. Normalized maps 0 to before the first unit and 1 to the last unit fully built, independent of the text length. |
| **RangeEnd** (Single) | Units with an index below this value are built in. Animate it from 0 to the unit count to reveal the text, or from 0 to 1 with RangeMode Normalized. |
| **RangeStart** (Single) | Units with an index below this value are built out again. |
| **Spread** (Single) | Length of each unit's transition, in units. 1 plays them one after another, larger values overlap them, smaller values leave pauses. |
| **GainAndBias** (Vector2) | — |
| **Randomize** (Single) | Blends the order of the units towards a random shuffle. Only 0 and 1 guarantee one unit at a time. |
| **Seed** (Int32) | — |
| **PositionOffset** (Vector3) | Offset of a unit before it is built in. |
| **RotationOffset** (Vector3) | Rotation in degrees around the pivot before a unit is built in. |
| **Scale** (Vector2) | Scale around the pivot before a unit is built in. |
| **Pivot** (Vector2) | Center of rotation and scale within the bounds of the unit. (0,0) is the center, (-1,-1) the bottom left corner. |
| **OutDirection** (Single) | Multiplies the position and rotation offsets while units build out. -1 lets them leave the opposite way they came in. |
| **Gradient** (Gradient) | Color over a unit's whole life: the left edge before the build-in, the center while fully visible, the right edge after the build-out. The default fades units in and out. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

