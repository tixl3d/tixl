# SelectGeometry

*in [Lib.geometry.attribute](README.md)*

Selects elements of a geometry by index pattern or a C# snippet and writes the result as a float attribute.

The selection is a named attribute (default `Selection`) with a weight from 0 to 1 on the chosen domain: points, vertices, primitives or parts. It flows with the geometry, so downstream ops such as [TransformGeometry] act on it by name. An existing selection of the same name can be extended, reduced or intersected.

Tips
- After [SubdivideCurves], points are numbered along each curve, so Every 2 selects every second point of an outline.
- In Custom mode a snippet can return a bool, e.g. `return p.Y > A;`, or a float weight for soft selections.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Domain** (Int32) | Which elements to select: points, vertices, primitives (polygons and curves) or parts. |
| **Mode** (Int32) | IndexPattern selects every Nth element from Offset, optionally only Count of them. Custom runs the C# snippet in Code for each element. |
| **Every** (Int32) | Selects every Nth element: 2 selects every second one. |
| **Offset** (Int32) | Index of the first selected element in the pattern. |
| **Count** (Int32) | How many elements the pattern selects, starting at Offset and wrapping past the end; animate Offset to move them. 0 selects every match. |
| **Code** (String) | Body of a C# method that returns a bool (selected or not) or a float weight from 0 to 1. In scope: index i, element count, position p (a primitive's center, a part's pivot) and the parameters Center, A and B. System.MathF is imported, e.g. `return p.Y > A;`. Attributes of the input geometry are read as @Name, e.g. `@Normal.Y` or `@Selection` after an upstream [SelectGeometry]; the Table tab of the input lists them. Attributes of other domains are converted: a primitive averages its vertices or points, a vertex takes its point or primitive, a point averages the vertices around it; ints take the first value, and averaged normals need Normalize(). @P is the position. |
| **A** (Single) | Free parameter for the Custom snippet. |
| **B** (Single) | Free parameter for the Custom snippet. |
| **Center** (Vector3) | A point for the Custom snippet, movable with the transform gizmo, e.g. `return (p - Center).Length() < A;` selects a sphere around it. |
| **ClampResult** (Boolean) | Saturates the weights to 0..1 before Gain And Bias. Off lets a Custom snippet write weights outside that range. |
| **GainAndBias** (Vector2) | Applies gain (X) and bias (Y) to the weights, after Clamp Result. 0.5 leaves them unchanged; weights outside 0..1 pass through. |
| **Invert** (Boolean) | Selects what the pattern or snippet doesn't. |
| **Combine** (Int32) | How the new selection combines with an existing one of the same name: Replace, Add (maximum), Remove or Intersect (minimum). |
| **Name** (String) | Name of the float attribute to write. Downstream ops pick their selection by this name. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

