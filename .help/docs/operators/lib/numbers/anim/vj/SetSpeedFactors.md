# SetSpeedFactors

*in [Lib.numbers.anim.vj](README.md)*

Sets speed factors for animation operators in the connected subgraph.

This adjusts the pace of visuals while staying beat-synced. SpeedFactorA is used by [Counter], SpeedFactorB by [AnimValue], [AnimVec2] and [AnimVec3] (see their AllowSpeedFactor parameter). Both Commands and Texture subgraphs are supported, but only one per instance.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Commands** (Command Required) | — |
| **Texture** (Texture2D) | — |
| **SpeedFactorA** (Single) | — |
| **SpeedFactorB** (Single) | — |
| **ApplyAs** (Int32) | - NormalizedRates: 0.5 is neutral (factor 1); lower values give 1/2, 1/4, 1/8, 1/16 down to frozen; higher values give ×2, ×4, ×8, ×16, ×32.<br/>- Factor: The value is used as a multiplier. |

## Outputs
| Name | Type |
|---|---|
| **OutputCommand** | T3.Core.DataTypes.Command |
| **Output** | T3.Core.DataTypes.Texture2D |

