# WrapString

*in [Lib.string.transform](README.md)*

Wraps a string at a column width.

See also: [BuildRandomString]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputText** (String) | — |
| **WrapColumn** (Int32) | Maximum line length in characters, clamped to 1..10000. |
| **Mode** (Int32) | DontWrap: keeps the string unchanged.<br/>WrapAtWords: breaks lines at spaces and punctuation.<br/>WrapAtCharacters: deprecated, does nothing.<br/>WrapToFillBlock: removes existing line breaks and rewraps at words.<br/>SolidBlock: removes line breaks and breaks exactly at the column. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.String |

