# AnimFloatList

*in [Lib.numbers.anim.animators](README.md)*

Generates a list of beat-synced LFO values, each one shifted in time.

Each list entry evaluates the selected Shape like [AnimValue], with entry i offset by i × OffsetCycle in time. Note that Phase is added before Rate is applied, so it is measured in bars rather than in cycles.

See also: [AnimValue], [AnimVec3]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **OverrideTime** (Single) | If connected, used instead of the current time. |
| **Shape** (Int32) | — |
| **Bias** (Single) | — |
| **Ratio** (Single) | — |
| **AllowSpeedFactor** (Int32) | — |
| **OffsetNumber** (Int32) | Number of values in the output list. 0 or less returns an empty list. |
| **OffsetCycle** (Single) | Time offset in bars between consecutive list entries. |
| **Rate** (Single) | — |
| **Amplitude** (Single) | — |
| **Phase** (Single) | — |
| **Offset** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Collections.Generic.List`1[System.Single] |

