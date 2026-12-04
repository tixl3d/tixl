# StageGeometry

*in [Lib.render.output](README.md)*

Emits the active output setup's physical surfaces as geometry in the stage.

One quad per surface and per region with a corner pin of its own, at its stage pose and real size in metres, so the room can be drawn, previewed and projected onto from the graph. TexCoord runs over each surface. TexCoordSource decides what TexCoord carries: Surface (0..1 over each surface), OutputCanvas (where the surface lands on the output named by Canvas: its mapping there, else a patch on that output carrying the surface's name, else its first mapping anywhere; textured with that output's composite or pixel map, every wall shows its own picture), StageTriplanar (the world position on each face's plane, in metres over UvScale, for a seamless material) or StageTopDown (the world position from above, for a floor plan image over the whole room). TexCoord2 keeps the canvas coordinates for [ProjectOntoStage].

Use [GeometryToMesh] to compile it for [DrawMesh].

AKA: room, floor plan, walls, venue, previz, stage, 3d

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Canvas** (Guid) | Where the surfaces are placed on the canvas. An output: on that output's canvas. None: each surface's first mapping, which is all you need with a single output. A surface: the picture is laid out as that surface is, which is what a [SendToOutput] cut by Create Slices from Regions expects, so a [ProjectOntoStage] feeding it lines up with the regions without the surface being on an output. |
| **TexCoordSource** (Int32) | What TexCoord carries, for texturing the mesh with [DrawMesh]: Surface (0..1 over each surface), OutputCanvas (where the surface lands on the output), StageTriplanar (world position, for a seamless material), StageTopDown (world position from above, for a floor plan image) or ReferenceImage (where the surface is traced on its photo).<br/><br/>[ProjectOntoStage] doesn't read this: it uses the canvas coordinates in TexCoord2. |
| **UvScale** (Single) | Size in metres of one texture repeat for StageTriplanar and StageTopDown. |

## Outputs
| Name | Type |
|---|---|
| **Geometry** | T3.Core.DataTypes.Geometry |

