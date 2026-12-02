# CustomScalarField

*in [Lib.geometry.field](README.md)*

Compiles a C# snippet into a ScalarField.

The snippet is the body of a method returning float. In scope: the sample position `p` (Vector3), the float parameters `A`-`D`, the optional point positions `Points` (Vector3[], separator-free), all System.MathF functions (Sin, Sqrt, ...), and helpers like DistanceToClosestPoint(p, Points). Compile errors are logged and the previous working field stays active while typing.

AKA: vex, code, expression, snippet

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Code** (String) | C# method body that returns a float for the sample position p. |
| **A** (Single) | — |
| **B** (Single) | — |
| **C** (Single) | — |
| **D** (Single) | — |
| **Points** (StructuredList) | Optional points, available as Points in the code. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ScalarField |

