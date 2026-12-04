# SetObjectVar

*in [Lib.flow.context](README.md)*

Sets a object variable in the evaluation context that can be read by [GetObjectVar] in the connected subgraph.

If SubGraph is connected, the variable is set while the subgraph is executed and a previous value is restored afterwards. Without a connected subgraph the variable stays set for everything evaluated later.

See also: [GetObjectVar]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ObjectValue** (Object) | — |
| **VariableName** (String) | — |
| **SubGraph** (Command) | — |
| **ClearAfterExecution** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

