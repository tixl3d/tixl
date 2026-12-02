# HasBooleanChanged

*in [Lib.numbers.bool.logic](README.md)*

Returns true if the connected input changed, either from False to True or vice versa. This can be useful to detect the moment of the mouse click or mouse release.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Boolean) | — |
| **Mode** (Int32) | - Changed: True on any change.<br/>- Increased: True when switching from false to true.<br/>- Decreased: True when switching from true to false. |

## Outputs
| Name | Type |
|---|---|
| **HasChanged** | System.Boolean |

