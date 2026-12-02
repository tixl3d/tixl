# SetIntVar

*in [Lib.flow.context](README.md)*

Sets an int variable in the evaluation context that can be read by [GetIntVar] in the connected subgraph.

If SubGraph is connected, the variable is set while the subgraph is executed and a previous value is restored afterwards. Without a connected subgraph the variable stays set for everything evaluated later.

See also: [GetIntVar], [Loop]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Int32) | — |
| **VariableName** (String) | — |
| **SubGraph** (Command) | — |
| **LogLevel** (Int32) | None: no logging.<br/>Warnings: warns about an empty variable name.<br/>Changes: logs when a previous value is overridden.<br/>AllUpdates: also logs newly set variables. |
| **ClearAfterExecution** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

