# TextureToCubeMap

*in [Lib.render.shading](README.md)*

Converts an equirectangular 2D image (e.g. an HDRI loaded with [LoadImage]) into a cube map, e.g. for [SetEnvironment].

If changes in this operator have no visible effect, it may be necessary to temporarily enable UpdateLive in the following [SetEnvironment].

AKA: cubemap, hdri, equirectangular, skybox

See also: [SetEnvironment], [Equirectangle], [ConvertEquirectangle]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | Equirectangular source image. |
| **Orientation** (Single) | Rotates the image around the vertical axis. |
| **Resolution** (Int32) | Width and height of each cube face in pixels. |

## Outputs
| Name | Type |
|---|---|
| **OutputTexture** | T3.Core.DataTypes.Texture2D |

