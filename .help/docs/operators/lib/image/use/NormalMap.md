# NormalMap

*in [Lib.image.use](README.md)*

Converts the brightness of an image into a normal map, e.g. for [SetMaterial].

The slope of the brightness between neighboring pixels defines the direction of the normals. Other modes output the slope as angle and magnitude or as a 2D offset for displacement effects.

AKA: bump, normals, height, emboss

See also: [CombineMaterialChannels], [SetMaterial]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **LightMap** (Texture2D) | Grayscale height image to convert. |
| **Impact** (Single) | Strength of the slopes. |
| **SampleRadius** (Single) | Distance in pixels to the neighboring samples used to compute the slope. Larger values give smoother normals. |
| **Resolution** (Int2) | — |
| **Twist** (Single) | Rotates the normal directions in degrees. |
| **Mode** (Int32) | Gray_ToNormalizedRGB: normal map with directions encoded in the 0 to 1 range.<br/>Gray_ToNormalizedRGBSigned: normal map with signed values.<br/>Gray_ToAngleAndMagnitude: slope angle in red and magnitude in green.<br/>Red_ToRG_KeepBA: slope of the red channel as 2D offset in red and green; blue and alpha are kept. |
| **OutputFormat** (Format) | — |
| **TextureRepeat** (TextureAddressMode) | How the image is sampled at its borders. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

