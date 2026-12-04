# CubeGeometry

*in [Lib.geometry.generate](README.md)*

Generates a cube as CPU-side procedural geometry: six faces, each split into a grid of quads by Segments, with hard-edge corner normals and per-face UVs.

Use [GeometryToMesh] to compile the geometry for rendering with [DrawMesh].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Size** (Vector3) | Edge lengths of the cube. |
| **UniformScale** (Single) | — |
| **Segments** (Int3) | Number of segments along X, Y and Z. Each face becomes a grid of quads, e.g. 10, 1, 3 for a bar that bends along X; points along the edges are shared, so the cube stays closed. |

## Outputs
| Name | Type |
|---|---|
| **Geometry** | T3.Core.DataTypes.Geometry |

