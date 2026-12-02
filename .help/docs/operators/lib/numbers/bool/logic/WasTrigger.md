# WasTrigger

*in [Lib.numbers.bool.logic](README.md)*

Returns true for one frame when the selected trigger variable increased.

Trigger variables are float context variables. TriggerA and TriggerB read the internal variables __TriggerA and __TriggerB; Custom reads the variable named in CustomVariableName, e.g. one set with [SetFloatVar].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Trigger** (Int32) | — |
| **CustomVariableName** (String) | Name of the float variable used in Custom mode. |

## Outputs
| Name | Type |
|---|---|
| **WasTriggered** | System.Boolean |

