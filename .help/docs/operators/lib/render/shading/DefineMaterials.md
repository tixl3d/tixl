# DefineMaterials

*in [Lib.render.shading](README.md)*

Defines materials for the connected subgraph so they can be selected by name, e.g. with the UseMaterialId parameter of [DrawScene].

See also: [SetMaterial], [UseMaterial], [DrawScene]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SubGraph** (Command Required) | — |
| **Materials** (PbrMaterial Required) | Reference outputs of [SetMaterial] operators with a MaterialId. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

