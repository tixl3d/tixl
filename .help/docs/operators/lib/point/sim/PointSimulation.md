# PointSimulation

*in [Lib.point.sim](README.md)*

Creates a simulation buffer for applying simulation-like force fields, curl noise, or flocking simulations.

It initially creates a copy of the connected source point buffer. Operators in lib.point.sim then modify this copy on every frame. The simulation can be reset to the initial state or constantly blended towards it with MixOriginal, which helps to keep a simulation under control.

The [ParticleSystem] provides a more convenient setup for most particle effects.

See also: [SimulateBoidsExample]
Also check out the [HowToUsePoints] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **MixOriginal** (Single) | Controls how much of the original state is being restored:<br/><br/>- 0: The simulation runs completely free.<br/>- 0.03: A small percentage is constantly mixed into the simulation, thus avoiding too extreme deviations.<br/>- 1: Equivalent to resetting to the source.<br/><br/>For experimental effects, you can use mix values exceeding the range between 0 and 1. |
| **Reset** (Boolean) | Restores the simulation buffer from the input buffer. Equivalent to setting MixOriginal to 1. |
| **Update** (Boolean) | Enables the per-frame update of the simulation buffer. When disabled, the buffer is frozen until Reset is used. |
| **MinCapacity** (Int32) | If the size of the input buffer changes, the simulation will start from scratch.<br/>Setting this optional initial size will only reset the simulation if the new input buffer exceeds the reserved size. |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

