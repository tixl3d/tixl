# ConeGizmo

*in [Lib.render.gizmo](README.md)*

Generates line points for a wireframe cone, e.g. to visualize the directional cone of a spatial audio source.

The cone starts at the origin and extends along the negative z-axis (forward). The output contains line segments for the base circle and radial lines from the apex to the base, separated by separator points, and can be drawn with [DrawLines].

See also: [DrawSpatialAudioGizmos]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Angle** (Single) | The full cone angle in degrees from edge to edge, not the half angle. Values of 180 and above do not produce a valid cone. |
| **Length** (Single) | The length of the cone from apex to base. |
| **Segments** (Int32) | Number of segments for the base circle. |
| **RayCount** (Int32) | Number of radial ray lines from apex to base (set to 0 for circle only). |

## Outputs
| Name | Type |
|---|---|
| **Points** | T3.Core.DataTypes.StructuredList |

