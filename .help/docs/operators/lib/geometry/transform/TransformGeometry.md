# TransformGeometry

*in [Lib.geometry.transform](README.md)*

Scales, rotates and translates geometry, as a whole or each point in its own orientation.

In Object space the geometry is transformed around the origin. In Point space every point is transformed in its own orientation, so translating along Y moves points across an outline and rotating turns their curve handles. A selection attribute weights the transform per point for partial or soft edits.

Every attribute follows its type: positions like points, vectors such as curve handles by rotation and scale, normals corrected for non-uniform scale, orientations by rotation. Topology and other attributes are passed through.

Tips
- [SubdivideCurves] → [SelectGeometry] (Every 2) → TransformGeometry (Point space, Translation Y) turns an outline into a zigzag.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Translation** (Vector3) | — |
| **Rotation** (Vector3) | Rotation in degrees around X, Y and Z. |
| **Scale** (Vector3) | — |
| **UniformScale** (Single) | Multiplies Scale. |
| **Space** (Int32) | Object transforms the geometry as a whole around the origin. Point transforms every point in its own orientation: X along its curve, Z along the curve's or surface's normal, Y across, or an Orientation point attribute. Translating along Y in point space moves points across an outline. |
| **Selection** (String) | Name of a float selection attribute whose weight blends the transform per point; vertex, primitive and part selections apply to their points. Empty uses the Selection from an upstream [SelectGeometry] if there is one, and otherwise transforms everything. <All> ignores any selection. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

