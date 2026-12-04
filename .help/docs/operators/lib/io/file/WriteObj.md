# WriteObj

*in [Lib.io.file](README.md)*

Exports the connected mesh as a Wavefront .obj file.

Per vertex it writes the position, the normal and the first UV set. Vertex colors are written if they exist. Faces are exported as triangles.

Limitations: OBJ can only store one UV set, so a second UV set (TexCoord2) is dropped and no materials or textures are written.

The file is written when Trigger Write is triggered. An existing file is overwritten without warning.

See also: [LoadObj], [LoadObjGeometry], [WriteToFile], [LoadObjAsPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **MeshBuffer** (MeshBuffers) | The mesh to export; its vertex positions, normals, UVs and optional vertex colors are written. |
| **Folder** (String) | Target folder as a project asset address (e.g. Username.MyProject:geometry) or an absolute path. Missing folders are created. |
| **FileName** (String) | Name of the file to write; the .obj extension is enforced and any other extension is replaced (mesh.ply becomes mesh.obj). Invalid characters are replaced with underscores. |
| **TriggerWrite** (Boolean) | Writes the file, if it already exists it'll be overwritten, no warning. |

## Outputs
| Name | Type |
|---|---|
| **Data** | T3.Core.DataTypes.MeshBuffers |
| **Result** | System.String |
| **OutFilepath** | System.String |

