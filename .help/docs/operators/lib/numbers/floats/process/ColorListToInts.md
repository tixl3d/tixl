# ColorListToInts

*in [Lib.numbers.floats.process](README.md)*

Converts color lists into a list of integer channel values between 0 and 255.

This can be useful for sending them with [ArtnetOutput] or [DmxOutput].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ColorLists** (List`1) | — |
| **OutputMode** (Int32) | Channels written for each color and their order: RGBA, ARGB, RGB, R only, or A only. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Collections.Generic.List`1[System.Int32] |

