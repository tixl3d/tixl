# Equirectangle

*in [Lib.render.shading](README.md)*

Renders the connected scene in all directions into an equirectangular color and depth image, e.g. for 360° video, VR or fulldome projection.

The scene is rendered into the six faces of a cube map, which are then converted to an equirectangular image. The scene must not contain its own camera.

AKA: 360, panorama, vr, fulldome, latlong, spherical

See also: [PolarCoordinates], [ConvertEquirectangle], [TextureToCubeMap]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputCommand** (Command) | The scene to render. |
| **Dimension** (Int32) | Resolution of each cube face in pixels. Use powers of two like 256, 512, 1024 or 2048. |

## Outputs
| Name | Type |
|---|---|
| **OutputColor** | T3.Core.DataTypes.Texture2D |
| **OutputDepth** | T3.Core.DataTypes.Texture2D |

