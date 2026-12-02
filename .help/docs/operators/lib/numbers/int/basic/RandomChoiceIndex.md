# RandomChoiceIndex

*in [Lib.numbers.int.basic](README.md)*

Returns a pseudo-random index in the range 0 to Mod-1 for the given Value, without repeating the previous index.

The result is deterministic: the same Value always gives the same index. Increase Value (e.g. with [CountInt]) to step through a shuffled sequence for picking from a list or scenes.

AKA: shuffle

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Int32) | Position in the random sequence, e.g. a counter or beat index. |
| **Mod** (Int32) | Number of choices. Values below 2 always output 0; 2 alternates between 0 and 1. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Int32 |

