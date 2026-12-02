# SetRequestedResolutionCmd

*in [Lib.flow.context](README.md)*

Internal helper. Overrides the requested resolution of the evaluation context while executing the connected commands.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture** (Command) | — |
| **Resolution** (Int2) | Used if both components are greater than 0. Otherwise the current requested resolution is kept. |
| **StretchResolution** (Vector2) | Per-axis factor applied to the resolution. |
| **ScaleResolution** (Single) | Factor applied to the resolution. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Command |

