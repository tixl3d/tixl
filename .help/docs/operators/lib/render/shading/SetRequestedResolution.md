# SetRequestedResolution

*in [Lib.render.shading](README.md)*

Sets the requested resolution for the operators connected to the Texture input, similar to the resolution dropdown of the output window.

Image operators with a resolution of 0 use the requested resolution, so this can be used to render a whole image subgraph at a different resolution.

See also: [RequestedResolution], [SetRequestedResolutionCmd]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture** (Texture2D) | The image subgraph that is evaluated with the new resolution. |
| **Resolution** (Int2) | New resolution. Ignored unless both components are greater than 0. |
| **ScaleResolution** (Single) | Factor applied to either the new or the incoming requested resolution. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Texture2D |

