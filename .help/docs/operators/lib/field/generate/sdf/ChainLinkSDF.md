# ChainLinkSDF

*in [Lib.field.generate.sdf](README.md)*

Generates a single chain link as an SDF.

Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance]. Modify it with [TransformField], [BendField], [RepeatPolar] and other field operators. Use [RepeatFieldLimit] together with [RotateAxis] to build a chain.

See also: [TorusSDF], [CapsuleLineSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3) | — |
| **Length** (Single) | Half the length of the straight section along the Y axis. |
| **Size** (Single) | Radius of the rounded ends. |
| **Thickness** (Single) | Radius of the wire. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

