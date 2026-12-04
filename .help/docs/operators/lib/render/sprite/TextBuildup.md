# TextBuildup

*in [Lib.render.sprite](README.md)*

Animates text from [TextSprites] in and out, one character or group at a time.

Each unit (a character, or a group defined by the separator of [TextSprites]) transitions from a hidden state defined by position, rotation, scale and color offsets to its resting state when RangeEnd passes its index, and back when RangeStart passes it. Rotation and scale pivot around a point within the unit's bounds.

AKA: text animator, range selector, typewriter, reveal, build in

Tips:
- Connect both the points and sprites of [TextSprites], and draw the result with [DrawPointSprites].
- Enable UsePointScale on [DrawPointSprites] to scale the glyphs themselves.
- Animate RangeStart behind RangeEnd for a moving window of visible words. OutDirection sets which way they leave.

See also: [TextSprites], [DrawPointSprites], [DrawLinesBuildup]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Sprites** (BufferWithViews Required) | The sprite buffer from [TextSprites]. Provides the group index and bounds of each glyph. |
| **Unit** (Int32) | Animates single characters, or the groups defined by the separator of [TextSprites]. |
| **RangeMode** (Int32) | Index measures RangeStart and RangeEnd in units. Normalized maps 0 to before the first unit and 1 to the last unit fully built, independent of the text length. |
| **RangeEnd** (Single) | Units with an index below this value are built in. Animate it from 0 to the unit count to reveal the text, or from 0 to 1 with RangeMode Normalized. |
| **RangeStart** (Single) | Units with an index below this value are built out again. |
| **Spread** (Single) | Length of each unit's transition, in units. 1 plays them one after another, larger values overlap them, smaller values leave pauses. |
| **GainAndBias** (Vector2) | — |
| **Randomize** (Single) | Blends the order of the units towards a random shuffle. |
| **Seed** (Int32) | — |
| **Position** (Vector3) | Offset of a unit before it is built in. |
| **Rotation** (Vector3) | Rotation in degrees around the pivot before a unit is built in. |
| **Scale** (Vector2) | Scale around the pivot before a unit is built in. The glyphs themselves only scale if [DrawPointSprites] uses the point scale. |
| **Color** (Vector4) | Multiplied with the point color before a unit is built in. The default alpha of 0 fades the units in. |
| **Pivot** (Vector2) | Center of rotation and scale within the bounds of the unit. (0,0) is the center, (-1,-1) the bottom left corner. |
| **OutDirection** (Single) | Multiplies the position and rotation offsets while units build out. -1 lets them leave the opposite way they came in, 1 the way they came in. |
| **Gradient** (Gradient) | Multiplied with the point color over a unit's whole life: the left edge before the build-in, the center while fully visible, the right edge after the build-out. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

