# GetBoolVar

*in [Lib.flow.context](README.md)*

Reads a bool variable from the evaluation context.

The variable has to be set further right in the graph with [SetBoolVar]. If it is not defined, FallbackDefault is returned.

See also: [SetBoolVar]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **VariableName** (String) | Name of the context variable. The dropdown lists variables currently defined in the context. |
| **FallbackDefault** (Boolean) | Returned if the variable is not defined in the current context. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Boolean |

