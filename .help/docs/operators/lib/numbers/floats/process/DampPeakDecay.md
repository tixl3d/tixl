# DampPeakDecay

*in [Lib.numbers.floats.process](README.md)*

Follows rising values immediately and lets falling values decay slowly.

This is similar to the peak indicators of equalizer visualizations.

See also: [Damp], [DampFloatList]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single) | — |
| **Decay** (Single) | Share of the remaining distance the value falls per frame at 60 fps. Higher values decay faster. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

