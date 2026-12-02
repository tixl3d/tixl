# SwitchParticleForce

*in [Lib.particle.force](README.md)*

Passes one of the connected particle forces to the [ParticleSystem], selected by Index.

The index starts with 0 for the first input and wraps around the number of connected inputs. Negative values wrap as well, except -1, which keeps the previously selected force.

AKA: select, pick

See also: [ParticleSystem], [AxisStepForce], [TurbulenceForce]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Input** (ParticleSystem Required) | — |
| **Index** (Int32) | Index of the active force. Wraps around the number of connections; -1 keeps the previous selection. |

## Outputs
| Name | Type |
|---|---|
| **Selected** | T3.Core.DataTypes.ParticleSystem |

