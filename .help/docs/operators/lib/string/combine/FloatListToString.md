# FloatListToString

*in [Lib.string.combine](README.md)*

Converts a list of float numbers to a string.

Each value is formatted and followed by the separator (including the last one).

See also: [FloatToString]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (List`1) | — |
| **Format** (String) | Format for each value: either a .NET composite format like {0:0.00} or a plain number format like 0.00.<br/>Empty uses {0:0.00}. |
| **Separator** (String) | Appended after each value. Use "\n" for line breaks. |

## Outputs
| Name | Type |
|---|---|
| **Output** | System.String |

