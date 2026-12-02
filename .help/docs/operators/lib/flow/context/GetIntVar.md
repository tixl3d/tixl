# GetIntVar

*in [Lib.flow.context](README.md)*

Reads an int variable from the evaluation context.

The variable has to be set further right in the graph with [SetIntVar] or [Loop]. If it is not defined, FallbackValue is returned.

See also: [SetIntVar], [GetFloatVar]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **VariableName** (String) | Name of the context variable. The dropdown lists variables currently defined in the context. |
| **FallbackValue** (Int32) | Returned if the variable is not defined in the current context. |
| **LogUpdates** (Int32) | None: no logging.<br/>Warnings: warns once if the variable is undefined.<br/>Changes: same as Warnings.<br/>AllUpdates: logs every read and every undefined access. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Int32 |

