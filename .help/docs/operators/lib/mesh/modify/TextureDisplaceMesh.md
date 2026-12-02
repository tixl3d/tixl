# TextureDisplaceMesh

*in [Lib.mesh.modify](README.md)*

Displaces the vertices of a mesh by a texture that is projected onto it from the front.

The texture is projected along the Z axis of a plane defined by Center, TextureRotate, Scale and Stretch. Its RGB channels, centered around 0.5, are used as X, Y and Z offsets, e.g. from a signed normal map. Tangents and normals are updated from neighboring samples. A gizmo shows the projected texture.

See also: [DisplaceMesh], [DisplaceMeshNoise]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **Center** (Vector3) | Center of the projection plane. |
| **Stretch** (Vector2) | Size of the projection plane along X and Y. |
| **Scale** (Single) | Uniform size of the projection plane. |
| **TextureRotate** (Vector3) | Rotation of the projection plane in degrees. |
| **Amount** (Single) | Strength of the displacement. |
| **AmountDistribution** (Vector3) | Scales the offset per axis. |
| **RotationSpace** (Int32) | Object: the offset is applied in mesh space.<br/>Point: the offset is transformed by the current object-to-world transform. |
| **RotationLookupDistance** (Single) | Distance of the neighboring samples used to compute the new tangents and normals. |
| **UseVertexSelection** (Boolean) | Weights the displacement by the vertex selection, e.g. from [SelectVertices]. |
| **TextureMode** (TextureAddressMode) | How the texture repeats outside the projection area. |
| **Visibility** (GizmoVisibility) | Visibility of the projection gizmo. |
| **Texture** (Texture2D Required) | Texture whose RGB values (with 0.5 as neutral) define the offset. |

## Outputs
| Name | Type |
|---|---|
| **DisplacedMesh** | T3.Core.DataTypes.MeshBuffers |

