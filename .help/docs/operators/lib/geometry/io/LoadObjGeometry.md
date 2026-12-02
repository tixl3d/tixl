# LoadObjGeometry

*in [Lib.geometry.io](README.md)*

Loads a Wavefront OBJ file as Geometry for CPU geometry processing.

N-gon faces are preserved (quads stay quads, which beveling and subdivision rely on). OBJ objects and groups become parts with their centroid as pivot, so ops like [ExplodeGeometry] work per object. Normals and texture coordinates become corner attributes. The file is watched and hot-reloads on change.

AKA: import, wavefront, mesh file

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Path** (String) | Path of the .obj file. |
| **Scale** (Single) | Scales all positions on import. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

