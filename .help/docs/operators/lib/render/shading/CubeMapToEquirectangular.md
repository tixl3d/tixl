# CubeMapToEquirectangular

*in [Lib.render.shading](README.md)*

Unwraps a cube map into a panorama image that shows all directions at once, e.g. to save or post-process a [RenderToCubeMap] or [RaymarchToCubeMap] result.

The image covers all directions around in its width and from straight up to straight down in its height, the layout [ProjectOntoStage] and most 360° tools read. Equi-angular cube maps are decoded automatically.

AKA: equirectangular, panorama, latlong, 360, unwrap, cubemap

See also: [TextureToCubeMap], [RenderToCubeMap], [RaymarchToCubeMap], [ProjectOntoStage]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **CubeMap** (Texture2D Required) | The cube map to unwrap. |
| **Resolution** (Int2) | Size of the image. At 0 it is four times the face size wide and two times high, which keeps the detail of the cube map. |
| **Orientation** (Single) | Turns the panorama around the vertical axis, in full turns. |
| **GenerateMips** (Boolean) | Generates mip levels, so the image can be sampled smaller without flickering. |

## Outputs
| Name | Type |
|---|---|
| **Texture** | T3.Core.DataTypes.Texture2D |

