# KeyColor

*in [Lib.image.color](README.md)*

Keys out a color or a range of colors in an image, for instance for blue screen or green screen footage.

The distance of each pixel to the Key color is computed from weighted hue, saturation and brightness differences. Pixels close to the key are considered keyed and can be made transparent, filled or extracted depending on the Return mode.

AKA: chromakey, greenscreen, bluescreen, keyer

See also: [LoadImage], [PlayVideo], [RemoveStaticBackground]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **Key** (Vector4) | The color to key out. |
| **Exposure** (Single) | Multiplies the color distance. Higher values give a harder, more contrasted mask. |
| **WeightHue** (Single) | Influence of hue differences on the key. Ignored for unsaturated pixels. |
| **WeightSaturation** (Single) | Influence of saturation differences on the key. |
| **WeightBrightness** (Single) | Influence of brightness differences on the key. |
| **Amplify** (Single) | Subtracted from the color distance. Higher values key a wider range of colors. |
| **Choke** (Single) | Radius in pixels by which the keyed area is grown. |
| **Return** (Int32) | RemoveKeyed: keyed areas become transparent.<br/>FillKeyed: keyed areas are filled with Background.<br/>KeyedWhiteOnBackground: outputs a mask with keyed areas white on Background.<br/>ReturnKeyed: keeps only the keyed areas. |
| **Background** (Vector4) | Color used by FillKeyed and KeyedWhiteOnBackground. In ReturnKeyed mode its alpha blends the result over this color. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

