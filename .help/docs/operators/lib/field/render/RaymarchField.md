# RaymarchField

*in [Lib.field.render](README.md)*

Renders an SDF field by raymarching it into the current render target.

The field is shaded with the PBR material from [SetMaterial] (or colors from [SetSDFMaterial]), and uses the current [SetFog] and [PointLight] settings. With WriteDepth it writes to the depth buffer, so the result intersects correctly with meshes and other geometry.

AKA: DrawField, DrawSDF, RaymarchSDF, raytrace

See also: [VisualizeFieldDistance], [RaymarchPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SdfField** (ShaderGraphNode Required) | — |
| **Color** (Vector4) | Color multiplier. Alternatively use [SetSDFMaterial] or [SetMaterial]. |
| **AmbientOcclusion** (Vector4) | Will apply an ambient occlusion color depending on the AO Distance parameter.<br/>You can use the alpha channel to control the intensity.<br/>Also try light colors to add some kind of inner glow effect. |
| **AoDistance** (Single) | Controls the distance and intensity of the Ambient Occlusion. |
| **TextureScale** (Single) | Scales the texture defined by [SetMaterial]. |
| **UVMapping** (Int32) | Defines how texture coordinates for [SetMaterial] are generated: global or local triplanar, or a planar projection in local space. |
| **NormalSamplingD** (Single) | Defines the look-up distance when calculating the surface normal. This controls how sharp objects appear.<br/>Too small values will cause artifacts. Larger values will apply some sort of smoothing effect. |
| **MaxSteps** (Single) | The number of raymarching steps. This has a major impact on the quality and performance. Normal values are between 50 and 150.<br/> |
| **MinDistance** (Single) | The distance threshold when the raymarching is marked as completed. |
| **MaxDistance** (Single) | A threshold after which the raymarching is aborted. |
| **StepSize** (Single) | An initial scaling factor. Lowering this can be useful to reduce artifacts caused by invalid Lipschitz continuities (e.g. by applying noise). |
| **DistToColor** (Single) | Blends the edges of the surface into the background to reduce artifacts when compositing. |
| **WriteDepth** (Boolean) | Writes the surface depth so the result can intersect with other geometry. |
| **SpecularAA** (Single) | Increases roughness where normals change quickly to reduce flickering highlights. |

## Outputs
| Name | Type |
|---|---|
| **DrawCommand** | T3.Core.DataTypes.Command |
| **ShaderCode** | System.String |

