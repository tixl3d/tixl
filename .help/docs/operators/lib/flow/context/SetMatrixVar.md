# SetMatrixVar

*in [Lib.flow.context](README.md)*

Stores a matrix (as an array of four Vector4 rows) in the evaluation context.

This is used internally for passing transform matrices between render passes, e.g. for rendering shadow maps.

See also: [GetMatrixVar]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SubGraph** (Command Required) | — |
| **VariableName** (String) | — |
| **Value** (Vector4[] Required) | — |
| **ClearAfterExecution** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

