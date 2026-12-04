# IcosahedronMesh

*in [Lib.mesh.generate](README.md)*

Generates an icosahedron mesh that can be subdivided into a geodesic sphere.

The mesh is generated on the CPU and becomes expensive with higher subdivisions, so its parameters should not be animated.

AKA: icosphere, geodesic, polyhedron

See also: [SphereMesh], [CubeMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Subdivisions** (Int32) | Number of subdivision levels (0..5). Each level splits every triangle into four. |
| **Spherical** (Boolean) | If enabled, vertices are pushed towards the sphere surface at each subdivision level. |
| **Strength** (Single) | How far subdivided vertices are pushed towards the sphere surface. 1 creates a sphere. Only used with Spherical. |
| **Stretch** (Vector2) | — |
| **Scale** (Single) | — |
| **Pivot** (Vector3) | — |
| **Center** (Vector3) | — |
| **Rotation** (Vector3) | Rotation in degrees. |
| **TexCoord** (Int32) | — |
| **TexCoord2** (Int32) | — |
| **Shading** (Int32) | Flat: each face has its own normal.<br/>Smoothed: normals are averaged across adjacent faces. |

## Outputs
| Name | Type |
|---|---|
| **Data** | T3.Core.DataTypes.MeshBuffers |

