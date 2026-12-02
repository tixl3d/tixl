# CustomForce

*in [Lib.particle.force](README.md)*

Applies a custom particle force written as a short HLSL code fragment.

Modify the prepared variables `vel`, `col` and `pos`; they are blended back into the particle by the Amount parameter. `age` and a connected Field (GetDistance, GetNormal) help with building collision and flow effects. Explore the presets for examples.

Full documentation: https://help.tixl.app/advanced/UsingCustomShaders/

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Field** (ShaderGraphNode Required) | — |
| **Amount** (Single) | Blends the modified vel, col and pos back into the particle. 0 has no effect, 1 applies them fully. |
| **Offset** (Vector3) | — |
| **A** (Single) | — |
| **B** (Single) | — |
| **C** (Single) | — |
| **D** (Single) | — |
| **GainAndBias** (Vector2) | — |
| **Gradient** (Gradient) | — |
| **ShaderCode** (String) | HLSL code fragment executed for each particle. |
| **AdditionalDefines** (String) | Additional HLSL code inserted before the main function, e.g. #define statements or helper functions. |
| **NormalSamplingDistance** (Single) | — |
| **Color** (Vector4) | Color value available in the code as Color. |
| **Image** (Texture2D) | — |
| **TemplateFile** (String) | Path of the HLSL template the code is inserted into. |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

