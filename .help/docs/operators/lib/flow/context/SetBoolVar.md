# SetBoolVar

*in [Lib.flow.context](README.md)*

Sets a bool variable in the evaluation context that can be read by [GetBoolVar] in the connected subgraph.

If SubGraph is connected, the variable is set while the subgraph is executed and a previous value is restored afterwards. Without a connected subgraph the variable stays set for everything evaluated later.

See also: [GetBoolVar]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **BoolValue** (Boolean) | — |
| **VariableName** (String) | — |
| **SubGraph** (Command) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Command |

