# ColorFacesFromAttribute

*in [Lib.geometry.attribute](README.md)*

Colors faces by picking from a color list with an attribute as index.

The Attribute dropdown offers the part index, the part's seed index (one color per fracture chunk) and every face attribute of the incoming geometry. With OnlySelected, only faces with Selection > 0.5 are colored - so the cut faces of a [VoronoiFracture] get one color per chunk while the outer surface keeps its color. Wrap repeats or clamps the list.

AKA: palette, tint chunks, color by id, ColorFromAttribute

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Colors** (List`1 Required) | List of colors to pick from. |
| **Attribute** (String) | Attribute used as index into the color list. |
| **Wrap** (Int32) | Repeat: indices beyond the list start over. Clamp: they use the last color. |
| **OnlySelected** (Boolean) | Only colors faces with a Selection attribute above 0.5. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

