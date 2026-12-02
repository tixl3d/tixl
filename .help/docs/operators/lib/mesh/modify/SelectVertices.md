# SelectVertices

*in [Lib.mesh.modify](README.md)*

Sets the selection value of mesh vertices from a volume shape.

The selection can then be used by other operators with a UseVertexSelection option, e.g. [DisplaceMesh], [TransformMesh] or [ScatterMeshFaces], to apply effects only to parts of the mesh.

AKA: mask, weight, falloff

See also: [SelectVerticesWithSDF], [ScatterMeshFaces]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers Required) | — |
| **VolumeShape** (Int32) | Shape of the selection volume.<br/><br/>Sphere and Box: the unit volume transformed by Center, Rotate, Scale and Stretch.<br/>Plane: selects everything below the XZ plane of the volume.<br/>Zebra: repeating stripes along the Y axis of the volume.<br/>Noise: 3D simplex noise. |
| **Center** (Vector3) | — |
| **Stretch** (Vector3) | — |
| **Scale** (Single) | — |
| **Rotate** (Vector3) | — |
| **FallOff** (Single) | Width of the soft transition at the border of the volume. |
| **Mode** (Int32) | How the new selection is combined with the existing one.<br/><br/>Override: replaces it.<br/>Add: adds the volume to it.<br/>Sub: subtracts the volume from it.<br/>Multiply: multiplies it by the volume.<br/>Invert: selects the volume only where nothing was selected before. |
| **ClampResult** (Boolean) | Clamps the resulting selection to 0..1. |
| **Strength** (Single) | Scales the selection of the volume. |
| **Phase** (Single) | Shifts the Box, Zebra and Noise patterns; can be animated. |
| **Threshold** (Single) | Changes the coverage of the Zebra and Noise shapes. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

