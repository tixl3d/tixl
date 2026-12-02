# Shear

*in [Lib.render.transform](README.md)*

Applies a shearing transformation to the connected subgraph, slanting it like an italic font.

AKA: skew, slant, italic

See also: [Transform]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | — |
| **Translation** (Vector3) | Shear amounts:<br/>X = Shifts x proportional to y<br/>Y = Shifts y proportional to x<br/>Z = Adds a projective term that tapers the content along the x-axis |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

