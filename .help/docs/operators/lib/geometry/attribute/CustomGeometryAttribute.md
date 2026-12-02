# CustomGeometryAttribute

*in [Lib.geometry.attribute](README.md)*

Writes a named attribute on the points, vertices, primitives or parts of a geometry from a C# snippet that runs for every element.

The snippet can read other attributes as @Name, so it covers constants (`return 1;`), copies (`return @Other;`) and any formula of them. The attribute flows with the geometry, so downstream ops can use it: [ExtrudeCurves] can scale its depth by a part attribute, [ColorGeometry] can map it to colors, and [TransformGeometry] can use a float as selection. A selection blends the new value over the old one, so only the selected elements change. To sample a field, use [AttributeFromField].

AKA: attribute create, attribute wrangle, set attribute, SetGeometryAttribute

Tips
- A snippet on the Parts of [StringToCurves] gives every letter its own value, e.g. `return 0.5f + 0.5f * Sin(i * 0.8f + A);`; animate A to move it.
- `return @Normal.Y * A;` on Vertices reads the normals of a mesh.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Domain** (Int32) | Which elements get the attribute: points, vertices, primitives (polygons and curves) or parts. |
| **Name** (String) | Name of the attribute to write, e.g. Depth for the depth of each part of an extrusion, or Color. |
| **Type** (Int32) | Value type of the attribute and of what the snippet returns: a float for Float and Int, otherwise the vector type. |
| **Code** (String) | Body of a C# method that returns the attribute's type (a float for Float and Int). In scope: index i, element count, position p (a primitive's center, a part's pivot) and the parameters A, B and the vector Offset. System.MathF is imported, e.g. `return 0.5f + 0.5f * Sin(i * 0.8f + A);`. Attributes of the input geometry are read as @Name, e.g. `@Normal.Y` or `@Selection` after an upstream [SelectGeometry]; the Table tab of the input lists them. Attributes of other domains are converted: a primitive averages its vertices or points, a vertex takes its point or primitive, a point averages the vertices around it; ints take the first value, and averaged normals need Normalize(). @P is the position. |
| **A** (Single) | Free parameter for the Custom snippet, e.g. to animate it. |
| **B** (Single) | Free parameter for the Custom snippet. |
| **Offset** (Vector3) | Free vector parameter for the snippet, available as Offset, e.g. a center to measure from: `return Vector3.Distance(p, Offset);`. While the op is selected, a gizmo in the Output Window moves it. |
| **Selection** (String) | Name of a float selection whose weight blends the new value over the old one. Empty uses the Selection from an upstream [SelectGeometry] if there is one, and otherwise sets every element. <All> ignores any selection. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

