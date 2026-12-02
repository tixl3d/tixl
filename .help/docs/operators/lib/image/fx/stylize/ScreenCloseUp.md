# ScreenCloseUp

*in [Lib.image.fx.stylize](README.md)*

Puts the incoming image on a virtual LCD screen in a 3D scene that looks as if it is filmed by a real camera, including depth of field.

Works great with [PlayVideo], [RenderTarget] or [ScreenCapture].

AKA: monitor, display, lcd, mockup

Tips:
- Add [ChromaticAbberation], [ColorGrade] or [Grain] to emphasize the illusion of a real camera.

See also: [RgbTV]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **Zoom** (Single) | Defines the distance to the virtual LCD/Screen |
| **Target** (Vector2) | Offsets the target of the virtual camera |
| **Tilt** (Vector2) | Tilts the virtual camera without moving the target.<br/>X = left / right<br/>Y = up / down |
| **FogStrength** (Single) | Defines the intensity of the fog (looks like a vignette) |
| **Glossy** (Single) | Defines the glossiness of the screen |
| **DepthOfField** (Single) | Defines how large the depth of field range is |
| **BackgroundColor** (Vector4) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

