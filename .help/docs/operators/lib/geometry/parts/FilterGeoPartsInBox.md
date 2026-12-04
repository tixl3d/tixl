# FilterGeoPartsInBox

*in [Lib.geometry.parts](README.md)*

Keeps or discards the parts of a geometry by whether their pivot lies inside a box volume.

Use it to isolate a slice of fracture chunks for inspection, or to cull chunks outside an area. Geometry without parts counts as one part. KeptCount reports how many parts passed. The box shows a transform gizmo when the op is selected.

AKA: discard chunks, hide parts, cull, slice

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Center** (Vector3) | — |
| **Size** (Vector3) | — |
| **Mode** (Int32) | KeepInside or KeepOutside: which parts are kept, based on their pivot. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |
| **KeptCount** | System.Int32 |

