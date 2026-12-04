# BlendStrings

*in [Lib.string.combine](README.md)*

Blends between connected strings with a scrambling animation similar to an airport flight display board.

Each character rolls through the Characters set from the character of one string to the next. Line breaks are kept.

See also: [BuildRandomString], [AnimRandomString]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputStrings** (String) | Strings to blend between. Blend selects the position within this list. |
| **Blend** (Single) | Float index into the connected strings. 1.5 blends halfway between the second and third string. |
| **BlendSpread** (Single) | How much the transition is spread across the characters from left to right. |
| **Scramble** (Single) | Fraction (0..1) of characters that get a random offset during the transition. |
| **ScrambleSeed** (Int32) | — |
| **MaxLength** (Int32) | Maximum number of characters, clamped to 1..10000. |
| **Characters** (String) | Ordered set of characters to roll through. Characters not in the set are treated as the first one. Empty uses a default set of letters, digits and symbols. |
| **InputTextA** (String Relevant) | Not used. |
| **InputTextB** (String Relevant) | Not used. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.String |

