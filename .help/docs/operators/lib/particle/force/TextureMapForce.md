# TextureMapForce

*in [Lib.particle.force](README.md)*

Accelerates particles by the vectors of a signed normal map that is stretched over the camera view.

Each particle is projected into the camera view and samples the map at that position. The R and G channels accelerate it along the screen X and Y axes, the alpha channel scales the effect. This can create particles flowing along images or tracing contours.

The map needs negative values. One option is [NormalMap] with the Gray_ToNormalizedRGBSigned mode, which works especially well together with the Twist parameter. ViewConfinement and DepthConcentration keep the particles within the visible area of the camera.

Tips:
- Use [ImageLevels] to verify that the texture contains negative values.

See also: [VectorFieldForce], [TurbulenceForce]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SignedNormalMap** (Texture2D Required) | Signed normal map whose RG channels define the acceleration. |
| **Amount** (Single) | How much are the particles accelerated by the signed normal map.<br/>You can use negative values to invert the direction. |
| **AmountXY** (Vector2) | Scales the acceleration along the screen X and Y axes. |
| **AmountVariation** (Single) | Add random variation to the amount of the effect. <br/>You can use the GainAndBias parameter to control the variation distribution. |
| **Twist** (Single) | Rotates the vectors of the map in degrees. |
| **TwistVariation** (Single) | Random variation of Twist per particle in degrees. |
| **Spin** (Single) | Rotates the particle velocity around the Z axis in degrees each frame. |
| **SpinVariation** (Single) | Random variation of Spin per particle in degrees. VariationGainAndBias shapes the distribution. |
| **VariationGainAndBias** (Vector2) | Shapes the random distribution used by the variation parameters. |
| **ViewConfinement** (Single) | Applies a force to push particles back into view. |
| **DepthConcentration** (Single) | Applies force to push particles towards distance from the camera that is defined by CenterDepth. |
| **CenterDepth** (Single) | Target distance from the camera plane when applying DepthConcentration. |
| **ShowGizmo** (GizmoVisibility) | — |
| **Colorization** (Vector4) | Color the particles are blended towards where the force is strong. |
| **Colorize** (Single) | Amount of colorization relative to the strength of the force. 0 disables it. |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

