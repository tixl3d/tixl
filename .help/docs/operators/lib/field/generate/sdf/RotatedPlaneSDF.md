# RotatedPlaneSDF

*in [Lib.field.generate.sdf](README.md)*

Generates an infinite plane defined by a point and a normal vector as an SDF.

Similar to [PlaneSDF], but the normal can point in any direction. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3) | Point on the plane. |
| **Normal** (Vector3) | Direction the plane faces. It is normalized; everything behind the plane is inside. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

