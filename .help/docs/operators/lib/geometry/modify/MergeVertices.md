# MergeVertices

*in [Lib.geometry.modify](README.md)*

Welds points that lie closer than a tolerance into one point.

The position-level counterpart of Blender's merge by distance: duplicated points, e.g. in geometry read with [LoadObjGeometry] or produced per face, become a shared point, so the surface joins up and stays connected through subdivision, beveling and export. Each merged point keeps the position and the attribute values of the first point of its group; points that end up without a vertex are removed. Primitive topology, parts and the vertex, primitive and part attributes stay unchanged; only the point attributes are rebuilt.

A selection scales the tolerance per point, so a soft selection welds tightly in one area and loosely in another; unselected points are kept unchanged and never absorb a selected neighbour.

Curve control points are welded too: the merged point keeps the handles of the first point, so welding control points that carry different handles changes the curve.

[GeometryToMesh] writes one vertex per face corner, so its mesh can contain duplicate vertices even when the points are already welded. Its Merge Duplicate Vertices option removes those as well.

AKA: weld, merge by distance, remove doubles, fuse, stitch

Tips
- Keep the tolerance small (0.0001) to weld exact duplicates; larger values also snap nearly coincident points and can collapse thin faces.
- The operator's status shows how many points were merged.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Tolerance** (Single) | Maximum distance between points that are merged. 0 merges only exactly coincident points. |
| **Selection** (String) | Name of a float selection attribute that scales the tolerance per point: two points merge within Tolerance times the smaller of their weights, and points weighted 0 are never merged. Vertex, primitive and part selections apply to their points. Empty uses the Selection from an upstream [SelectGeometry] if there is one, and otherwise welds everything with the full tolerance. <All> ignores any selection. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

