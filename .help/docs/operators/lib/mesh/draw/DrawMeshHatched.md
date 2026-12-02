# DrawMeshHatched

*in [Lib.mesh.draw](README.md)*

Draws a mesh in an abstract hatched line shading style.

The brightness from the scene lights is mapped through the Shading gradient and turned into screen-space stripes between ColorShade and ColorHighlight.

See also: [DrawMesh], [DrawMeshUnlit], [DrawMeshCelShading], [DrawMeshAtPoints]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ColorHighlight** (Vector4) | Defines the color in which the bright areas / lines are displayed. |
| **ColorShade** (Vector4) | Defines the color in which the dark / shaded areas are displayed |
| **LineWidth** (Single) | Thickness of the Lines / Highlighted areas |
| **FollowSurface** (Single) | Defines how strongly the line direction follows the surface normal, in degrees.<br/><br/>Low values: the lines mainly follow the screen orientation.<br/>High values: the lines increasingly flow along the surfaces of the mesh. |
| **OffsetDirection** (Single) | Rotates the line direction in degrees. |
| **RandomFaceDirection** (Single) | Randomly rotates all lines on all faces. |
| **RandomFaceLighting** (Single) | Brightens random faces to varying degrees. |
| **Shading** (Gradient) | Maps the light brightness to the line coverage. The red channel of the gradient is used. |
| **Culling** (CullMode) | Which faces are hidden.<br/><br/>None: both sides are drawn.<br/>Front: front faces are hidden, only back faces are visible.<br/>Back: back faces are hidden (default). |
| **EnableZTest** (Boolean) | If enabled, fragments hidden behind already drawn geometry (according to the depth buffer) are discarded. |
| **EnableZWrite** (Boolean) | If enabled, the mesh writes into the depth buffer so it can occlude itself and geometry drawn later. |
| **ColorMap** (Texture2D) | Optional texture, e.g. from [LoadImage]. |
| **Mesh** (MeshBuffers Required) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

