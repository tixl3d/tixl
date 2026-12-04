# DelaunayMesh

*in [Lib.mesh.generate](README.md)*

Generates a flat mesh by constrained Delaunay triangulation of a closed boundary outline on the XY plane. The boundary points become constraint edges, so concave outlines are filled correctly.

The boundary points are treated as an ordered polygon; separators are ignored. The inside can be filled with evenly spaced random points (FillDensity) or with a custom point list (ExtraPoints). UVs are mapped to the bounding box of the points. Only the X and Y coordinates are used.

AKA: triangulate, fill, polygon

See also: [NGonMesh], [QuadMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **BoundaryPoints** (StructuredList Required) | Ordered points describing the outline of the shape. |
| **ExtraPoints** (StructuredList) | Custom points inside the boundary added to the triangulation. Only used if FillDensity is 0. |
| **SubdivideLongEdges** (Single) | Adds extra points on long boundary edges. Higher values subdivide more (edges longer than 1 - SubdivideLongEdges are split). 0 disables it. |
| **FillDensity** (Single) | Density of the random fill points generated inside the boundary (0..1). 0 disables the fill and uses ExtraPoints instead. |
| **Seed** (Int32) | Seed for the random fill point distribution. |
| **Tweak** (Single) | Minimum distance of inner points from the boundary, relative to the fill point spacing. Inner points closer to the boundary are removed. |

## Outputs
| Name | Type |
|---|---|
| **Data** | T3.Core.DataTypes.MeshBuffers |

