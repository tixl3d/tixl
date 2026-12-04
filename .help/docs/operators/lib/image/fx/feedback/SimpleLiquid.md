# SimpleLiquid

*in [Lib.image.fx.feedback](README.md)*

Simulates a simple 2D fluid of colored mass in a compute shader. A port of "simple detailed fluid" (https://www.shadertoy.com/view/sl3Szs) by Lomateron.

An optional FxTexture can push the simulation. [SimpleLiquid2] is the newer version with more controls.

AKA: fluid, liquid, simulation

See also: [SimpleLiquid2], [FluidFeedback]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ShouldReset** (Single) | — |
| **Gravity** (Vector2) | — |
| **BorderStrength** (Single) | — |
| **Damping** (Single) | — |
| **MassAttraction** (Single) | — |
| **Brightness** (Single) | — |
| **StabilizeMass** (Single) | — |
| **StabilizeMassTarget** (Single) | — |
| **FxTexture** (Texture2D) | — |
| **ApplyFxTexture** (Vector4) | — |

## Outputs
| Name | Type |
|---|---|
| **ColorBuffer** | T3.Core.DataTypes.Texture2D |

