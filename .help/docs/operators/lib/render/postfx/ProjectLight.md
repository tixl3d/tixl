# ProjectLight

*in [Lib.render.postfx](README.md)*

Renders light rays from a projected image into a scene, including the shadows cast by scene objects.

This is a post render effect: it renders the scene from the view camera and from the projector, then combines the lit surfaces and volumetric rays with the given colors. If no Image is connected, a soft blob is projected.

AKA: projector, gobo, volumetric, lightshafts, spotlight

See also: [GodRays], [SetShadow]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Scene** (Command Required) | The scene to render. It must not contain its own camera. |
| **ViewCamReference** (Object Required) | Reference output of the camera the scene is viewed with, e.g. from [Camera]. Required. |
| **Image** (Texture2D Relevant) | Image projected by the light. If not connected, a soft blob is used. |
| **ProjectorType** (Int32) | 0 = Orthographic projection with parallel rays<br/>1 = Perspective projection with rays spreading from the Position |
| **Position** (Vector3) | — |
| **Target** (Vector3) | — |
| **Scale** (Single) | Size of the projection. In orthographic mode this is the size of the projected area, in perspective mode it controls the field of view. |
| **Roll** (Single) | — |
| **LightColor** (Vector4) | — |
| **RayIntensity** (Single) | — |
| **RaysDecay** (Single) | — |
| **StepCount** (Int32) | Number of ray marching samples for the volumetric rays. Higher values are smoother but slower. |
| **AmbientColor** (Vector4) | — |
| **SurfaceIntensity** (Single) | — |
| **ShadowResolution** (Int32) | — |
| **ShadowBias** (Single) | — |
| **ShadowForm** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

