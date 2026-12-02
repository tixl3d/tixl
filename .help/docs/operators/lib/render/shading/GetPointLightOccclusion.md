# GetPointLightOccclusion

*in [Lib.render.shading](README.md)*

Computes how visible the current point lights are by testing their positions against a depth buffer.

This can be used to fade effects like lens flares, glows or god rays when a light gets occluded by other objects. It must be evaluated within the context of the point lights and the camera, e.g. from a [PointLight] further right in the graph.

The Occlusion output returns the damped visibility (0 to 1) of the light selected by LightIndex, e.g. for the Brightness of [LenseFlareSetup]. The Output texture contains the visibility of all 8 lights as one pixel each.

See also: [LenseFlareSetup], [PointLight]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **DepthMap** (Texture2D Required) | Depth buffer of the rendered scene, e.g. from [RenderTarget]. |
| **NearFarRange** (Vector2) | Near and far clip planes of the camera. |
| **LightIndex** (Int32) | Index of the point light returned by the Occlusion output. |
| **Damping** (Single) | Smooths changes of the Occlusion output over time. |

## Outputs
| Name | Type |
|---|---|
| **Occlusion** | System.Single |
| **Output** | T3.Core.DataTypes.Texture2D |

