# GetPointDataFromList

*in [Lib.numbers.data.utils](README.md)*

Returns position, orientation and W of a point in a point list.

This can be useful combined with [ReadPointsFromGpu].

See also: [GetListItemAttribute]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ItemIndex** (Int32) | — |
| **DataList** (StructuredList Required) | — |

## Outputs
| Name | Type |
|---|---|
| **Position** | System.Numerics.Vector3 |
| **W** | System.Single |
| **Orientation** | System.Numerics.Vector4 |

