# SimpleLiquid2

*in [Lib.image.fx.feedback](README.md)*

Simulates a simple 2D fluid of colored mass in a compute shader. A port of "simple detailed fluid" (https://www.shadertoy.com/view/sl3Szs) by Lomateron.

It yields very interesting results when combined with an FxTexture that can include the following channels:
- RG: Velocity vectors (0.5 is neutral)
- B: Mass to add or remove
- A: Effect amount

AKA: fluid, liquid, simulation

See also: [SimpleLiquid], [FluidFeedback]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **TriggerReset** (Boolean) | — |
| **Gravity** (Vector2) | — |
| **BorderStrength** (Single) | — |
| **MassAttraction** (Single) | — |
| **ApplyFxTexture** (Single) | Overall strength of the FxTexture. |
| **FX_RG_Velocity** (Single) | Strength of the velocity from the red and green channels of the FxTexture. |
| **SpeedFactor** (Single) | Applied to the velocity each frame. Values below 1 add friction, values above 1 add dynamism. |
| **FX_B_AddRemoveMass** (Single) | Strength of the mass added or removed by the blue channel of the FxTexture. |
| **StabilizeFactor** (Single) | Lowers too intense and amplifies too low mass values. |
| **ResetFillFactor** (Single) | — |
| **MouseClick_Force** (Single) | — |
| **OnClick_AddRemoveMass** (Single) | — |
| **FxTexture** (Texture2D) | — |
| **Iterations** (Int32) | Number of simulation steps per frame. Higher values speed up the simulation. |

## Outputs
| Name | Type |
|---|---|
| **ColorBuffer** | T3.Core.DataTypes.Texture2D |

