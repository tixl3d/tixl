# StringInsert

*in [Lib.string.buffers.transform](README.md)*

Overwrites a part of the original string with the insertion string at a given position.

The length of the original string is kept. If the insertion is not shorter than the original, the result is not updated.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Original** (String) | Input for the string into which something is to be inserted |
| **Insertion** (String) | String to be inserted into the 'original' string |
| **Position** (Int32) | Character position of the insertion. Clamped to the valid range. |
| **UseModuloPosition** (Boolean) | Wraps the absolute position around the valid range instead of clamping it. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.String |

