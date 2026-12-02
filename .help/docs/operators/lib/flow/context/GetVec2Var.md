# GetVec2Var

*in [Lib.flow.context](README.md)*

Reads a vec2 variable from the evaluation context.

The variable has to be set further right in the graph with [SetVec2Var]. If it is not defined, FallbackDefault is returned.

See also: [SetVec2Var]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **VariableName** (String) | Name of the context variable. The dropdown lists variables currently defined in the context. |
| **FallbackDefault** (Vector2) | Returned if the variable is not defined in the current context. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Numerics.Vector2 |

