# SetSDFMaterial

*in [Lib.field.adjust](README.md)*

Sets the color of an SDF, either with a constant color or with a connected color field.

Colors of several fields are blended when they are combined with [CombineSDF]. [RaymarchField] uses this color as albedo. With OverrideMaterial on, the field also gets its own roughness, metal and specular; blended fields mix their materials smoothly, and fields without a material keep the settings of [RaymarchField].

See also: [Raster3dField], [SDFToColor]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SdfField** (ShaderGraphNode Required) | — |
| **ColorField** (ShaderGraphNode) | Optional color field such as [Raster3dField] that defines the color per position. |
| **Color** (Vector4) | Albedo color. If a ColorField is connected, its color is multiplied with this. |
| **OverrideMaterial** (Boolean) | Gives the field its own roughness, metal and specular in [RaymarchField]. Off: the field uses the settings of [RaymarchField]. |
| **Roughness** (Single) | 0 gives sharp highlights and reflections, 1 a matte surface. |
| **Metal** (Single) | 0 for plastic, stone or wood, 1 for metals, which reflect in their own color. |
| **Specular** (Single) | Strength of highlights from lights. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

