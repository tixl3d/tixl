# FilterGeometry

*in [Lib.geometry.modify](README.md)*

Keeps the points, primitives or parts of a geometry whose float attribute is above a threshold, e.g. only what [SelectGeometry] selected; Invert removes them instead.

A primitive stays only with all its points. Kept points that lose their primitives stay as loose points, parts are rebuilt from what remains, and the attributes of the kept elements come along.

AKA: blast, delete, keep, isolate, remove selection, filter by attribute

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Domain** (Int32) | Which elements the attribute decides on. Auto uses the attribute's own domain. A primitive stays only with all its points; kept points without a primitive stay as loose points. |
| **Attribute** (String) | Float attribute to test, e.g. the Selection from [SelectGeometry]. |
| **Threshold** (Single) | Elements whose value is above this stay. |
| **UseAbsolute** (Boolean) | Tests the absolute value, so negative weights count like positive ones. |
| **Invert** (Boolean) | Keeps the elements that fail the test instead, i.e. removes the selection. |
| **WhenMissing** (Int32) | What happens when the geometry has no such attribute: KeepAll passes it through with a warning, RemoveAll outputs empty geometry, e.g. to draw a selection only when there is one. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

