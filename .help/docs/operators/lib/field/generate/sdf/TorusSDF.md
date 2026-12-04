# TorusSDF

*in [Lib.field.generate.sdf](README.md)*

Generates a torus as an SDF.

Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance]. Modify it with [TransformField], [BendField], [RepeatPolar] and other field operators.

AKA: donut, ring

See also: [CappedTorusSDF], [ChainLinkSDF], [TorusMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3) | — |
| **Radius** (Single) | Radius of the ring. |
| **Thickness** (Single) | Radius of the ring's cross section. |
| **Axis** (Int32) | Axis around which the ring is oriented. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

