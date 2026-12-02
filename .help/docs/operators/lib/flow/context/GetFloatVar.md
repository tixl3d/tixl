# GetFloatVar

*in [Lib.flow.context](README.md)*

Reads a float variable from the evaluation context.

The variable has to be set further right in the graph with [SetFloatVar] or [Loop]. If it is not defined, FallbackDefault is returned.

Tips:
- With [Loop], the normalized progress variable is "f" and the index is "i" by default.

See also: [SetFloatVar], [GetIntVar]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **VariableName** (String) | Name of the context variable. The dropdown lists variables currently defined in the context. |
| **FallbackDefault** (Single) | Returned if the variable is not defined in the current context. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

