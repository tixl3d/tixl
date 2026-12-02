# LenseFlareSetupAdvanced

*in [Lib.render.shading](README.md)*

Draws a pre-made lens flare like [LenseFlareSetup], but with separate intensity controls for each element.

Some elements can behave unpredictably if the point light position matches the camera target.

AKA: lensflare, flare, glare, anamorphic

See also: [LenseFlareSetup], [DefineLensFlare]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Brightness** (Single) | Overall intensity multiplied with all element intensities. |
| **RandomSeed** (Int32) | Varies the random edge glow and iris reflection elements. |
| **LightIndex** (Int32) | Index of the point light the flare is attached to. |
| **RandomizeColor** (Vector4) | Tint color for the center glow, edge glow and iris elements. |
| **Digital** (Single) | Intensity of secondary digital bars. |
| **Star** (Single) | Brightness and magnitude of the primary stellar element in the center of the light. |
| **Center** (Single) | Intensity and magnitude of the primary element in the center of the light. |
| **ColorEdgeGlow** (Single) | Intensity and size of the secondary blobs at the edge of the flare. |
| **MultiIris** (Single) | Intensity and transparency of the secondary lens reflections. |
| **Sparkle** (Single) | Visibility and intensity of the secondary rainbow glitter at the edge of the image. |
| **Shimmer** (Single) | Brightness and intensity of the primary glowing god rays. |
| **FlareSprites** (Single) | Brightness and intensity of the primary horizontal streak. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

