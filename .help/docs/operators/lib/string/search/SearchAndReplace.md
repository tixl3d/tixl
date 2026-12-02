# SearchAndReplace

*in [Lib.string.search](README.md)*

Searches for text within a string and replaces all matches.

If Replace is empty, the original string is returned unchanged.

See also: [IndexOf], [SubString]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **OriginalString** (String) | — |
| **SearchPattern** (String) | Text to search for, or a regular expression if UseRegex is enabled. |
| **Replace** (String) | Replacement text. Use "\n" for line breaks. With regex, $1 etc. insert captured groups. |
| **UseRegex** (Boolean) | Interprets SearchPattern as a .NET regular expression (multiline and single line mode). |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.String |

