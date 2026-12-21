# RepeatTransform

*in [Lib.render.transform](README.md)*

Draws the connected subgraph several times, transforming each copy further than the previous one.

The first copy is always drawn untransformed. In **Accumulate** mode the transform is applied once more for every copy, so copy 3 is moved, rotated and scaled three times. Combining rotation, scale and translation this way produces spirals, tunnels and stair-like stacks. In **Lerp** mode the parameters describe the transform of the last copy, and the copies in between are interpolated from the untransformed original. Gain and bias then shape how the copies are distributed along that path.

Scatter adds a random offset, rotation and scale to each copy without changing the path of the others. The Gradient colors the copies from first to last, and copies that are fully transparent are skipped. Ramping IndexOffset moves the copies along their path, wrapping the last one back to the start, which builds endless scrollers. The subgraph is evaluated with the same parameters for each copy otherwise; use [Loop] if the copies need to differ by more.

AKA: duplicate, clone, array, instance, copies, spiral

See also: [Transform], [Loop], [SpreadIntoGrid], [RepeatAtPoints]

Tips:
- Accumulated scale grows exponentially: 1.1 over 50 copies is more than 100×.
- Set the Pivot to rotate the copies around a point other than the origin.
- Set ReverseOrder to draw the copies back to front, so Z-offset copies can be layered behind the original when the repeated draw output doesn't write depth.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | The subgraph to repeat. |
| **Count** (Int32) | Number of copies, including the untransformed original. |
| **ReverseOrder** (Boolean) | Draws the copies in reverse order: the last transformed copy first and the untransformed original last. Enable this to make Z-offset copies appear behind the original when the repeated draw output doesn't write depth (for example Text). |
| **IndexOffset** (Single) | Moves the copies along their path by a fraction of a step. Copies that pass the last position wrap back to the first, so ramping this value builds endless scrollers. |
| **Mode** (Int32) | Accumulate applies the transform once more per copy. Lerp interpolates from the original to the transform of the last copy. |
| **Strength** (Single) | — |
| **Translation** (Vector3) | Accumulate: the offset added per copy. Lerp: the offset of the last copy. |
| **Rotation** (Vector3) | Rotation in degrees around the x-, y- and z-axis. Accumulate: per copy. Lerp: of the last copy; values beyond 180° keep spinning. |
| **Scale** (Vector3) | Scale along the individual axes. Accumulate: multiplied per copy. Lerp: of the last copy. |
| **UniformScale** (Single) | Uniformly scales the copies, combined with Scale. |
| **Pivot** (Vector3) | Center point for rotation and scaling. |
| **GainAndBias** (Vector2) | Shapes the spacing of the copies in Lerp mode. X: gain, Y: bias. 0.5/0.5 spaces them evenly. Ignored in Accumulate mode. |
| **ScatterTranslation** (Vector3) | Moves each copy by a random offset up to this distance, independent of the other copies. |
| **ScatterRotation** (Vector3) | Rotates each copy by a random angle up to these degrees around its pivot. |
| **ScatterScale** (Single) | Randomly scales each copy by up to this factor, e.g. 0.5 for 0.5× to 1.5×. |
| **Seed** (Int32) | Picks a different random scatter. |
| **Gradient** (Gradient) | Color of the copies from the first (left) to the last (right), multiplied with the incoming color. Fade both ends to transparent to hide copies wrapping around when animating IndexOffset. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
