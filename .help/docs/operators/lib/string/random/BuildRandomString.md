# BuildRandomString

*in [Lib.string.random](README.md)*

Builds up a string by repeatedly inserting or overwriting text, producing a wide selection of text writer effects.

On each frame with Insert enabled, InsertString and Separator are written at the current position, which then advances. This can be driven by audio reactions or triggers.

Tips:
- Connect [MockStrings] or [PickStringPart] to InsertString for interesting results.

See also: [BlendStrings], [StringBuilderToString]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **WriteMode** (Int32) | Insert: inserts at the current position.<br/>Overwrite: overwrites existing characters.<br/>OverwriteAtFixedOffset: overwrites and advances the position by OverwriteOffset. |
| **Clear** (Boolean) | Clears the string while true. |
| **Insert** (Boolean) | Writes InsertString on every update while true. |
| **JumpToRandomPos** (Boolean) | Moves the write position to a random location before each insertion. |
| **InsertString** (String) | Text written at the current position. |
| **Separator** (String) | Appended after each insertion. Use "\n" for line breaks. |
| **OverwriteOffset** (Int32) | Position step per insertion in OverwriteAtFixedOffset mode. |
| **MaxLength** (Int32) | Maximum length of the result. 0 or less returns an empty string. |
| **WrapLines** (Int32) | DontWrap, WrapAtWords, WrapAtCharacters, WrapToFillBlock or SolidBlock. |
| **WrapLineColumn** (Int32) | Line length for wrapping, clamped to 1..1000. |
| **ScrambleRatio** (Single) | Fraction (0..1) of characters that get scrambled per update. |
| **Scramble** (Boolean) | Enables scrambling of existing characters. |
| **ScrambleSeed** (Int32) | — |
| **OverrideBuilder** (StringBuilder) | Optional external string builder to write into instead of the internal one. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.String |
| **Builder** | System.Text.StringBuilder |

