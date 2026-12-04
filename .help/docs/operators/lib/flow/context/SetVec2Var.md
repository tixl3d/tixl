# SetVec2Var

*in [Lib.flow.context](README.md)*

Sets a vec2 variable in the evaluation context that can be read by [GetVec2Var] in the connected subgraph.

If SubGraph is connected, the variable is set while the subgraph is executed and a previous value is restored afterwards. Without a connected subgraph the variable stays set for everything evaluated later.

See also: [GetVec2Var]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Vec2Value** (Vector2) | — |
| **VariableName** (String) | — |
| **SubGraph** (Command) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Command |

