# NoiseDisplaceSDF

*in [Lib.field.adjust](README.md)*

Displaces the surface of an SDF by adding 3D simplex noise to its distance.

This breaks the Lipschitz continuity of the field and can cause artifacts when raymarching. Lowering StepFactor (or StepSize in [RaymarchField]) reduces them at the cost of performance.

See also: [SpatialDisplaceSDF], [PushPullSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode Required) | — |
| **Amount** (Single) | Strength of the distance offset in world units. Negative values invert the bumps. |
| **Scale** (Single) | Size of the noise features. Larger values give smoother, larger bumps. |
| **Offset** (Vector3) | Offset of the noise field. Animate it to make the noise flow, e.g. with [AnimVec3]. |
| **StepFactor** (Single) | Multiplies the resulting distance. Values below 1 reduce raymarching artifacts but need more steps. |
| **UseLocalSpace** (Boolean) | If enabled, the noise is sampled with the position after the transformations of the input field, so it sticks to the transformed object. Otherwise it is sampled with the incoming position. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

