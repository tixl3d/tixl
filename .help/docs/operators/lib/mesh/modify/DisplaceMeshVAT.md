# DisplaceMeshVAT

*in [Lib.mesh.modify](README.md)*

Animates a mesh with a vertex animation texture (VAT).

Each vertex samples the position offset texture at its TexCoord2 coordinate; rows of the texture usually contain the animation frames, so animating the V component of UVOffset plays the animation. The color channels are applied as X=R, Y=B, Z=G. Normals are read from the Normal texture; without one, enable RecomputeNormal.

AKA: vertex animation, houdini

Tips:
- Use [RepeatMeshAtPoints] with TexCoord2Factor to play the animation with different offsets per copy.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers) | Mesh with the VAT lookup coordinates in TexCoord2. |
| **UVOffset** (Vector2) | Offset added to TexCoord2 before sampling. Animate Y to step through the frames. |
| **Texture** (Texture2D) | Position offset texture. |
| **Normal** (Texture2D) | Optional normal texture with the same layout as the position texture. |
| **RecomputeNormal** (Boolean) | Recomputes the normals with [RecomputeNormals] after displacing. |
| **SplitMesh** (Boolean) | Splits shared vertices with [SplitMeshVertices] before displacing. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

