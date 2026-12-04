# ReflectField

*in [Lib.field.space](README.md)*

Mirrors the incoming field at a plane, so the part in front of the plane is copied to the back side.

It needs an incoming field like [BoxSDF] or [TorusSDF]. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance].

See also: [RepeatAxis], [RepeatPolar], [BendField]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode) | — |
| **PlaneNormal** (Vector3) | Orientation of the mirror plane. It is normalized. |
| **Offset** (Single) | Moves the mirror plane along its normal. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

