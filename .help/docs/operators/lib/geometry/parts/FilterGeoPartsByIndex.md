# FilterGeoPartsByIndex

*in [Lib.geometry.parts](README.md)*

Keeps a range of parts by index (Start and Count).

Count 1 isolates a single chunk - the quickest way to inspect one fracture cell. Negative Start counts from the end; Count 0 keeps everything from Start on. PartCount reports the number of parts in the input. Geometry without parts counts as one part.

AKA: select chunk, isolate part, debug

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Start** (Int32) | Index of the first part to keep. Negative values count from the end. |
| **Count** (Int32) | Number of parts to keep. 0 keeps all parts from Start on. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |
| **PartCount** | System.Int32 |

