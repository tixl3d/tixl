# DetectEdges

*in [Lib.image.fx.stylize](README.md)*

Detects edges in the incoming image by comparing each pixel with its neighbors.

Try the presets.

AKA: outline, sobel, contour, lines

See also: [Steps], [DistortAndShade], [Displace], [FakeLight], [Sharpen]
Also check out the [HowToUseImageEffects] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **SampleRadius** (Single) | Distance of the neighbor samples in pixels. |
| **Strength** (Single) | Multiplies the detected color difference. |
| **Contrast** (Single) | Added to the edge value. Negative values hide weak edges. |
| **ColorWeights** (Vector4) | — |
| **Color** (Vector4) | Multiplied with the edges, or used as edge color if OutputAsTransparent is enabled. |
| **MixOriginal** (Single) | Blends from the edges (0) to the original image (1). |
| **OutputAsTransparent** (Boolean) | Outputs Color with the edge strength as alpha instead of grayscale edges. |
| **Invert** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

