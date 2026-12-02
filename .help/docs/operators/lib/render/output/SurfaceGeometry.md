# SurfaceGeometry

*in [Lib.render.output](README.md)*

Outputs one output-setup surface or region as a quad in the stage, at its real size and place.

It stands where the wall stands in the frame a projector camera is solved in, so whatever is drawn on it and rendered through [UseProjectorCam] lands on the real wall, together with 3D objects in front of it. Texture coordinates run 0..1 over it with the top at the surface's top, the layout of [SurfaceReferenceImage]: draw it with [DrawMeshUnlit] and that photo to design on the wall in 3D, or with a rendered [Layer2d] scene for 2D content on it. Wire it through [GeometryToMesh].

A region is lifted a millimetre off its parent so both can be drawn. A surface without a stage position (Facing and Position in the output setup) is drawn at the origin, which is right only for the surface the projector camera was solved from.

AKA: wall quad, surface mesh, projection surface, stage quad

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Surface** (Guid) | The surface or region to output. |
| **Surround** (Single) | Grows the quad by this share of its size on each side, to match a [SurfaceReferenceImage] with the same Surround. |

## Outputs
| Name | Type |
|---|---|
| **Geometry** | T3.Core.DataTypes.Geometry |

