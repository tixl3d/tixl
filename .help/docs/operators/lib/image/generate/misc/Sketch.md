# Sketch

*in [Lib.image.generate.misc](README.md)*

Draws freehand sketches over the output as annotations or storyboards.

Sketches are stored in pages that are bound to the time at which they were drawn, so a storyboard or frame-by-frame animation can be created by drawing at different times. Strokes are saved automatically to a file.

While the operator is selected and the mouse is over the output window, it takes over the keyboard shortcuts (Ctrl shortcuts like undo keep working):
- B: brush mode (Shift+drag continues the last stroke as a straight line)
- F: fill mode, each stroke becomes a filled shape in the stroke color
- E: erase mode, also erases the selection
- S: lasso select (Shift adds to the selection), Esc clears it
- G / R: move / scale the selection, click or Enter applies, Esc cancels
- C: copy the selection, or the whole page if nothing is selected
- X: cut the selection, or the whole page
- V: paste and select the copied strokes, also onto an empty frame or into another sketch
- 1-9: select brush size, [ / ] make it smaller / larger (ß / ´ on German keyboards), Ctrl+drag resizes it (right or up grows)
- Q: color square around the current color: horizontal is opacity, vertical is brightness, Shift with horizontal movement changes the hue. Click or Q applies, Esc cancels; hold Q, move and release to apply in one go. With a selection it recolors the selection, otherwise it sets the stroke color.

Changing the stroke color while strokes are selected recolors them. All edits can be undone with Ctrl+Z.

AKA: draw, paint, annotate, storyboard, doodle

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Scene** (Command) | Optional scene rendered behind the sketch. |
| **InputImage** (Texture2D) | Optional image shown behind the sketch. |
| **Filename** (String) | File in which the strokes are saved. A unique file path is assigned automatically. |
| **StrokeSize** (Single) | — |
| **StrokeColor** (Vector4) | — |
| **ColorMode** (Int32) | Stroke: StrokeColor applies to new strokes.<br/>Page: StrokeColor recolors all strokes of the current page. |
| **Background** (Vector4) | — |
| **ShowOnionSkin** (Boolean) | Shows faded strokes of neighboring pages. |
| **OverridePageIndex** (Int32) | If set, shows this page instead of the page at the current time. |
| **Resolution** (Int2) | — |
| **OnionSkinRange** (Single) | — |
| **SyncToKeyframes** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **ColorBuffer** | T3.Core.DataTypes.Texture2D |
| **Points** | T3.Core.DataTypes.BufferWithViews |

