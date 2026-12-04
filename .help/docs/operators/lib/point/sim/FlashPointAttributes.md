# FlashPointAttributes

*in [Lib.point.sim](README.md)*

Flashes attributes onto a selection of points on a trigger and lets them recover to the incoming points over time.

Each rising edge of TriggerFlash blends the enabled attributes (position, rotation, scale, F1, F2, color) into the points selected by Index, Count, Step and Scatter. The op keeps its own copy of the flashed values and a per-point age, so flashed points fade back to the live input while the input keeps animating. Flashing a point that is still recovering continues from its current state.

The op is stateful: it only advances while time runs and does not follow timeline scrubbing.

Combines ideas of [PointSimulation], [SetPointAttributes] and [FilterPoints].

AKA: pulse, highlight, hit, accent

Tips:
- Flash one point per bar: connect an [AnimInt] to Index and an [AnimBoolean] to TriggerFlash.
- Set Scatter to 1 to flash random points; the selection changes on each trigger.
- Use a small GainAndBias bias for a fast fade-out with a long tail.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **TriggerFlash** (Boolean) | Flashes the selected points on each rising edge. |
| **Index** (Int32) | Index of the first flashed point. Wraps around the point count, so an animated counter can step through the points. |
| **Count** (Int32) | Number of points flashed per trigger. |
| **Step** (Single) | Index distance between flashed points. |
| **Scatter** (Single) | Randomly offsets the selected indices. 1 picks from all points. The random pattern changes with each flash. |
| **Seed** (Int32) | — |
| **Strength** (Single) | How far the flashed attributes are blended from the current state toward the set values. |
| **StrengthFactor** (Int32) | Multiplies Strength with the F1 or F2 attribute of the source points. |
| **SetPosition** (Boolean) | — |
| **Position** (Vector3) | — |
| **PositionMode** (Int32) | Offset moves points by Position, Replace moves them to Position. |
| **SetRotation** (Boolean) | — |
| **RotationAxis** (Vector3) | — |
| **RotationAngle** (Single) | Rotation in degrees applied on top of the current orientation. |
| **SetScale** (Boolean) | — |
| **Scale** (Vector3) | Multiplies the current scale. |
| **SetFx1** (Boolean) | — |
| **Fx1** (Single) | — |
| **SetFx2** (Boolean) | — |
| **Fx2** (Single) | — |
| **SetColor** (Boolean) | — |
| **Color** (Vector4) | — |
| **DecayMode** (Int32) | Curve recovers fully within Duration, shaped by GainAndBias. HalfLife recovers exponentially, halving the flash every Duration. |
| **Duration** (Single) | Recovery time in bars. |
| **GainAndBias** (Vector2) | Shapes the Curve recovery. 0.5/0.5 is linear. |
| **Reset** (Boolean) | Clears all flashes. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.BufferWithViews |

