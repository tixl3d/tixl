# DrawMeshAtPoints

*in [Lib.mesh.draw](README.md)*

Draws a PBR shaded instance of a mesh at each point of a point buffer.

Each instance uses the position, rotation and color of its point. It uses the current material, point lights, fog and environment settings. The size can additionally be scaled by the point's F1 or F2 attribute, and a texture atlas can assign different texture cells to instances.

See also: [DrawMesh], [RepeatMeshAtPoints], [CustomDrawMesh]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **Mesh** (MeshBuffers Required) | — |
| **Size** (Single) | Uniform scale of each instance. |
| **ScaleFactor** (Int32) | Additionally scales each instance by a point attribute.<br/><br/>None: no extra scaling.<br/>F1: scales by the point's F1.<br/>F2: scales by the point's F2. |
| **UsePointScale** (Boolean) | If enabled, instances are stretched non-uniformly by the points' Scale attribute. |
| **Color** (Vector4) | Tints the mesh. Multiplied with the material colors set by [SetMaterial]. |
| **AlphaCutOff** (Single) | Fragments with an alpha below this value are discarded. 0 disables alpha testing. |
| **BlendMode** (Int32) | — |
| **FillMode** (Int32) | Solid or wireframe rendering. |
| **CullMode** (CullMode) | Which faces are hidden.<br/><br/>None: both sides are drawn.<br/>Front: front faces are hidden, only back faces are visible.<br/>Back: back faces are hidden (default). |
| **Shading** (Int32) | Default: uses the mesh normals.<br/>Flat: computes facet normals per pixel, giving a faceted look. |
| **SpecularAA** (Single) | Reduces specular aliasing on silhouettes and in high-frequency normal map regions. |
| **EnableZWrite** (Boolean) | If enabled, the mesh writes into the depth buffer so it can occlude itself and geometry drawn later. |
| **EnableZTest** (Boolean) | If enabled, fragments hidden behind already drawn geometry (according to the depth buffer) are discarded. |
| **ColorField** (ShaderGraphNode) | Optional field whose color is multiplied with each fragment, evaluated at the world position.<br/><br/>Try [SphereSDF] -> [SDFToColor] -> FragmentField. |
| **AtlasSize** (Int2) | Number of columns and rows of the texture atlas. 1x1 disables the atlas. |
| **AtlasMode** (Int32) | How the atlas cell of each instance is selected.<br/><br/>BufferOrder: by the index of the point.<br/>F1: by the point's F1 attribute.<br/>F2: by the point's F2 attribute. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

