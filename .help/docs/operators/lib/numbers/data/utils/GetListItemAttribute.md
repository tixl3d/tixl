# GetListItemAttribute

*in [Lib.numbers.data.utils](README.md)*

Returns a float field of a structured list item via reflection.

This is slow.

See also: [GetPointDataFromList]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **DataList** (StructuredList Required) | — |
| **ItemIndex** (Int32) | — |
| **FieldIndex** (Int32) | — |
| **OrFieldName** (String) | Alternative field name. The first field matching either FieldIndex or this name is used. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

