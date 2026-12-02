# PickColorFromList

*in [Lib.numbers.color](README.md)*

Returns the color at the given index of a color list.

The index wraps around, so negative or too large values never fail. If the list is empty the last result is kept.

See also: [KeepColors], [CombineColorLists]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Input** (List`1) | — |
| **Index** (Int32 Relevant) | — |

## Outputs
| Name | Type |
|---|---|
| **Selected** | System.Numerics.Vector4 |

