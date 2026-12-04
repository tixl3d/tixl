# ColorFromField

*in [Lib.geometry.attribute](README.md)*

Writes a vertex Color attribute by sampling a ScalarField at each vertex position, remapping from ValueRange and blending ColorA to ColorB.

Note: the built-in mesh shaders don't display vertex colors yet.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Field** (ScalarField Required) | — |
| **ColorA** (Vector4) | — |
| **ColorB** (Vector4) | — |
| **ValueRange** (Vector2) | Field values mapped to ColorA (X) and ColorB (Y). Values outside are clamped. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

