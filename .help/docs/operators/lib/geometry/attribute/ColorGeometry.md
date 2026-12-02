# ColorGeometry

*in [Lib.geometry.attribute](README.md)*

Colors the points, vertices, primitives or parts of a geometry from a gradient, driven by an attribute, the element order, a random value or a field.

The value is mapped onto the gradient like in [MapPointAttributes] (Mapping, Range, Phase) and can be shaped with gain and bias and randomized per element. The result is the Color attribute of the chosen domain, which [GeometryToMesh] and [CurvesToPoints] pick up. A selection blends the new color over the old one.

AKA: color by attribute, colorize, gradient, Cd

Tips
- On the Parts of [StringToCurves], Attribute CharIndex with Mapping FromStart and Range set to the text length gives one color per letter.
- Animate Phase to scroll the gradient over the geometry.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Domain** (Int32) | Which elements get the color: points, vertices, primitives (polygons and curves) or parts, e.g. one color per letter of [StringToCurves]. Auto uses the domain of the Attribute. |
| **InputMode** (Int32) | What drives the gradient: a numeric Attribute of the domain (vectors use X), the element Index, a Random value, or a scalar Field sampled at each element. |
| **Attribute** (String) | The attribute to map, e.g. CharIndex on the parts of a text or W written by [CustomGeometryAttribute] or [AttributeFromField]. |
| **Field** (ScalarField) | Scalar field sampled at each element's position in Field mode. |
| **Mapping** (Int32) | How the value is mapped onto the gradient, as in [MapPointAttributes]: Centered around the middle, FromStart, PingPong or Repeat. |
| **Range** (Single) | How much of the value range spans the gradient. Smaller values stretch the gradient. |
| **Phase** (Single) | Shifts the gradient along the values; animate it to scroll colors. |
| **GainAndBias** (Vector2) | Shapes the mapped value before the gradient is sampled. |
| **Randomize** (Single) | Adds a random offset per element before mapping. |
| **Seed** (Int32) | Seed for Random mode and Randomize. |
| **Gradient** (Gradient) | The colors sampled by the mapped value. |
| **WriteMode** (Int32) | Replace writes the gradient color; Multiply tints an existing Color. |
| **Selection** (String) | Name of a float selection whose weight blends the new color over the old one. Empty uses the Selection from an upstream [SelectGeometry] if there is one, and otherwise colors every element. <All> ignores any selection. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

