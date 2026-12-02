# Loop

*in [Lib.flow](README.md)*

Executes the subgraph multiple times. This can be useful for iterating a drawing function.

For each iteration the index (as int and float) and a normalized progress (0..1) are written to context variables that can be read with [GetIntVar] and [GetFloatVar].

Each iteration creates its own draw calls and invalidates the subgraph, so this is not meant for loop counts exceeding 1000 or more. For many instances, point-based instancing is far more efficient.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | — |
| **Count** (Int32) | — |
| **IndexVariable** (String) | Name of the int and float variable holding the iteration index. Default is "i". |
| **ProgressVariable** (String) | Name of the float variable holding the normalized progress from 0 to 1. Default is "f". |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

