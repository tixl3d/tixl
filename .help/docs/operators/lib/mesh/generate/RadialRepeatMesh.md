# RadialRepeatMesh

*in [Lib.mesh.generate](README.md)*

Repeats a mesh along a circle, spiral or helix and combines the copies into a single mesh.

Internally it uses [RadialPoints] and [RepeatMeshAtPoints]; the parameters match those of [RadialPoints]. For many instances, draw with [DrawMeshAtPoints] instead.

AKA: array, clone, circular, polar

See also: [GridRepeatMesh], [RepeatMeshAtPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers Required) | — |
| **Count** (Int32) | — |
| **Radius** (Single) | — |
| **OffsetRadius** (Single) | How far the radius of the last copy deviates from the radius of the first. |
| **Center** (Vector3) | — |
| **Axis** (Vector3) | — |
| **OffsetCenter** (Vector3) | Offset of the last copy relative to the first, e.g. to create a helix. |
| **StartAngle** (Single) | — |
| **Rotations** (Single) | Number of full turns. |
| **GainAndBias** (Vector2) | Shapes the distribution of the copies along the circle. |
| **Stretch** (Vector3) | Non-uniform scale of each copy. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

