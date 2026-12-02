# SDFToColor

*in [Lib.field.use](README.md)*

Maps the distance of an SDF to colors of a gradient.

This converts a distance field with potentially very large values into colors, e.g. for contour lines or for coloring with [RaymarchField] and [DrawMesh].

See also: [SetSDFMaterial], [VisualizeFieldDistance]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode Required) | — |
| **Gradient** (Gradient) | — |
| **Mapping** (Int32) | Centered: the surface maps to the gradient center. FromStart: the surface maps to the gradient start. PingPong and Repeat: the gradient repeats every Range. |
| **Range** (Single) | Distance range that is mapped onto the gradient. |
| **Offset** (Single) | Shifts the mapping. |
| **GainAndBias** (Vector2) | Shapes the mapping before the gradient is sampled. 0.5/0.5 is linear. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

