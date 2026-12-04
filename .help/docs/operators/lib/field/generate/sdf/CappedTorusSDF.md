# CappedTorusSDF

*in [Lib.field.generate.sdf](README.md)*

Generates a torus that can be cut open to an arc, with rounded ends, as an SDF.

Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance]. Modify it with [TransformField], [BendField], [RepeatPolar] and other field operators.

See also: [TorusSDF], [ChainLinkSDF], [TorusMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3) | — |
| **Fill** (Single) | Opening angle of the arc. Around 0.93 the ring disappears completely, around 3.22 it is closed. Values in between show an arc. |
| **Radius** (Single) | Radius of the ring. |
| **Thickness** (Single) | Radius of the ring's cross section. |
| **Axis** (Int32) | Axis around which the ring is oriented. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

