# SetFloatVar

*in [Lib.flow.context](README.md)*

Sets a float variable in the evaluation context that can be read by [GetFloatVar] in the connected subgraph.

If SubGraph is connected, the variable is set while the subgraph is executed and a previous value is restored afterwards. Without a connected subgraph the variable stays set for everything evaluated later.

See also: [GetFloatVar], [Loop]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **FloatValue** (Single) | — |
| **VariableName** (String) | — |
| **SubGraph** (Command) | — |
| **ClearAfterExecution** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

