# RepeatFieldAtPoints

*in [Lib.field.space](README.md)*

Places a copy of the incoming field at each connected point.

Each copy uses the position and orientation of its point and is tinted with the point color. This is very slow, especially with [RaymarchField], so only the first 100 points are used. Use point generators like [RadialPoints] or [SpherePoints] for the points.

It needs an incoming field like [BoxSDF] or [TorusSDF]. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance].

See also: [RepeatField3], [RepeatPolar]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode Required) | — |
| **Points** (BufferWithViews Required) | Position, orientation and color of the copies. |
| **K** (Single) | Blend radius for the soft and round combine methods. |
| **CombineMethod** (Int32) | How overlapping copies are combined. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

