# CollapseVertices

*in [Lib.mesh.modify](README.md)*

Snaps mesh vertices to a grid whose cell size depends on a selection volume.

Inside the volume vertices snap to the coarsest grid (GridSize); towards the falloff edge the grid becomes finer in power-of-two steps, so the mesh blends from blocky to its original shape. Outside the volume vertices are unchanged.

AKA: quantize, voxelize, pixelate

See also: [SelectVertices], [DisplaceMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Amount** (Single) | Blends between the original (0) and the snapped (1) positions. |
| **StepCount** (Int32) | Number of grid refinement levels between the volume center and its edge. Each level halves the cell size. |
| **SmoothSteps** (Single) | Smoothness of the blending between neighboring grid levels. 0 creates hard steps. |
| **GridSize** (Single) | Size of the coarsest grid cells, used where the volume is fully applied. |
| **GridOffset** (Vector3) | Offsets the grid. |
| **VolumeShape** (Int32) | Shape of the volume that controls the effect.<br/><br/>Sphere, Box, Plane (below the XZ plane), Zebra (repeating stripes along Y) or Noise. |
| **Center** (Vector3) | — |
| **Stretch** (Vector3) | — |
| **Scale** (Single) | — |
| **Rotate** (Vector3) | — |
| **FallOff** (Single) | Width of the transition at the volume border. |
| **Phase** (Single) | Shifts the Zebra and Noise patterns; can be animated. |
| **Extend** (Single) | Threshold of the Zebra and Noise volumes; changes the size of the selected areas. |
| **InputMesh** (MeshBuffers Required) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

