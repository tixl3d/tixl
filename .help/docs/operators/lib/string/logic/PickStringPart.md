# PickStringPart

*in [Lib.string.logic](README.md)*

Gets characters, words, lines or sentences from the input string. Useful for typewriter effects.

The fragments are joined again with a matching delimiter (none, space, line break or ". ").

See also: [ReadFile], [RequestUrl], [GetAttributeFromJsonString], [SplitString]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputText** (String Relevant) | — |
| **SplitInto** (Int32) | Characters, Words, Lines or Sentences.<br/>Words are split at whitespace and punctuation, so punctuation is removed. |
| **FragmentStart** (Int32 Relevant) | Index of the first fragment. Wraps around the fragment count. |
| **FragmentCount** (Int32) | Number of fragments to return. Fragments wrap around to the beginning. |

## Outputs
| Name | Type |
|---|---|
| **Fragments** | System.String |
| **TotalCount** | System.Int32 |

