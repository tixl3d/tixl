# SplitString

*in [Lib.string.list](README.md)*

Splits a string at a separator character and returns a string list.

The list can be used with [PickStringFromList].

See also: [JoinStringList], [PickStringPart]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **String** (String) | — |
| **Split** (String) | Separator character. Only the first character is used. Empty or "\n" splits into lines. |

## Outputs
| Name | Type |
|---|---|
| **Fragments** | System.Collections.Generic.List`1[System.String] |
| **Count** | System.Int32 |

