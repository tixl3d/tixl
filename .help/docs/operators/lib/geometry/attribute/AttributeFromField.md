# AttributeFromField

*in [Lib.geometry.attribute](README.md)*

Samples a scalar field at every point, vertex, primitive or part of a geometry and writes the value as a float attribute.

Downstream ops can use the attribute like any other: [ColorGeometry] maps it to colors, [SubdivideGeometry] can smooth by it, [TransformGeometry] can use it as selection, and [CustomGeometryAttribute] snippets read it as @Name. A selection blends the new value over the old one.

AKA: sample field, field to attribute

Tips
- [NoiseField] -> AttributeFromField -> [ColorGeometry] colors a mesh by noise.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Domain** (Int32) | Which elements get the attribute: points, vertices, primitives (at their center) or parts (at their pivot). |
| **Name** (String) | Name of the float attribute to write, e.g. Depth or Weight. |
| **Field** (ScalarField Required) | Scalar field sampled at each element's position, e.g. a [NoiseField] or [DistanceToPointsField]. |
| **Selection** (String) | Name of a float selection whose weight blends the new value over the old one. Empty uses the Selection from an upstream [SelectGeometry] if there is one, and otherwise sets every element. <All> ignores any selection. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

