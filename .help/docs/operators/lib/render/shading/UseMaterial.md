# UseMaterial

*in [Lib.render.shading](README.md)*

Applies a material reference to the connected subgraph so that draw operators within it use it.

The material is usually defined by the Reference output of a [SetMaterial], so one material can be reused in several places.

See also: [SetMaterial], [DefineMaterials]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SubTree** (Command Required) | — |
| **MaterialReference** (PbrMaterial) | Reference output of a [SetMaterial]. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

