# MeshFacesPoints

*in [Lib.mesh.modify](README.md)*

Creates points at the centers, corners or edges of the faces of a mesh.

Centers are placed at the inscribed circle center of each triangle. The points are oriented along the face normal and get the color of the vertices, multiplied by Color and the optional texture sampled at their UV position.

Tips:
- Combine with [LoadObj] and [DrawPoints] or [DrawMeshAtPoints].

See also: [MeshVerticesToPoints], [PointsOnMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers) | — |
| **Mode** (Int32) | Defines which points are created per face. This defines the resulting point count.<br/><br/>Centers: one point per face.<br/>Corners: three points per face, one at each corner.<br/>EdgeLines: a closed line around each face (four points and a separator), e.g. for [DrawLines]. |
| **ScaleUniform** (Single) | — |
| **Stretch** (Vector3) | — |
| **ScaleWithFaceArea** (Boolean) | Scales the points by the inscribed circle radius of their face. |
| **OffsetScale** (Single) | Scales OffsetByTBN. In EdgeLines mode it also moves the line points between the face center (0) and the corners (1), e.g. to inset the edge loops. |
| **Fx1** (Single) | Value written to the F1 attribute of all points. |
| **Fx2** (Single) | Value written to the F2 attribute of all points. |
| **Color** (Vector4) | Multiplied with the vertex colors. |
| **Texture** (Texture2D) | Optional texture sampled at the UV position of each point and multiplied with the color. |
| **OffsetByTBN** (Vector3) | Moves the centers along the face tangent (X), bitangent (Y) and normal (Z). Multiplied by OffsetScale. |
| **Orientation** (Int32) | UseUpVector: aligns the points to the face normal using the world up vector. Looks more consistent in most cases.<br/>CalculateTBN: uses the face tangent space. More precise, e.g. for placing content aligned to the texture. |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

