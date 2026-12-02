# LenseFlareSetup

*in [Lib.render.shading](README.md)*

Draws a pre-made lens flare with center glow, star, shimmer, iris reflections and other elements for a point light.

Requires at least one [PointLight] or [SetPointLight] further right in the graph, i.e. in the context the flare is drawn in.

AKA: lensflare, flare, glare, anamorphic

See also: [LenseFlareSetupAdvanced], [DefineLensFlare], [GetPointLightOccclusion]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Brightness** (Single) | Controls the brightness of the Lensflare in relation to the intensity of the light source. |
| **RandomSeed** (Int32) | Varies the random edge glow and iris reflection elements. |
| **LightIndex** (Int32) | Index of the point light the flare is attached to. |
| **RandomizeColor** (Vector4) | Tint color for the center glow, edge glow and iris elements. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

