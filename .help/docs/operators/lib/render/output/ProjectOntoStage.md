# ProjectOntoStage

*in [Lib.render.output](README.md)*

Paints an output canvas from the room's geometry, looking from a viewer into an environment.

The stage mesh is rasterized where each surface lands on the canvas (its second UV set), and every pixel looks from ViewerPosition through its point on the wall into the environment: an equirectangular Image, or a CubeMap when one is connected. One scene rendered once lands continuous across every wall, the way a spectator standing at the viewer's position would see it. The canvas takes the size of Resolution, else the requested resolution - the canvas of the output a [SendToOutput] routes it to.

Wire [StageGeometry] → [GeometryToMesh] → ProjectOntoStage → [SendToOutput] bound to the same output. RotateY turns the environment around the viewer; FlipHorizontal mirrors it.

AKA: immersive, projection, cubemap, equirect, panorama, dome, room, cave

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **Image** (Texture2D Required) | Equirectangular environment image. |
| **CubeMap** (Texture2D Required) | If a cube map is connected, it is used instead of Image. |
| **ViewerPosition** (Vector3) | — |
| **Resolution** (Int2) | Size of the canvas. 0x0 uses the requested resolution - the canvas of the output a [SendToOutput] routes it to, or the output window's size when viewed directly. |
| **Color** (Vector4) | — |
| **RotateY** (Single) | Rotation of the environment around the viewer in degrees. |
| **FlipHorizontal** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

