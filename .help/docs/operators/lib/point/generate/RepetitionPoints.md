# RepetitionPoints

*in [Lib.point.generate](README.md)*

Generates a list of points by repeatedly applying a transform step.

Each point i is placed with Translate, Rotate and Scale multiplied by (i + 1 + Phase). F1 is set to the relative scale plus StartW. This can be very useful in combination with [DrawMeshAtPoints].

By driving the Phase parameter with an LFO, seamlessly animated endless scenes can be produced.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Count** (Int32) | — |
| **StartPosition** (Vector3) | — |
| **StartW** (Single) | Added to the F1 attribute of all points. |
| **Translate** (Vector3) | — |
| **Scale** (Single) | — |
| **Rotate** (Vector3) | Rotation step in degrees per point. |
| **Pivot** (Vector3) | — |
| **Phase** (Single) | Offsets the repetition steps. Animate it to move all points along the repetition. |
| **AddSeparator** (Boolean) | Appends a separator so multiple lists can be combined into separate lines. |

## Outputs
| Name | Type |
|---|---|
| **ResultList** | T3.Core.DataTypes.StructuredList |

