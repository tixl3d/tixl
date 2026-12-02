# ParticleSystem

*in [Lib.particle](README.md)*

Emits particles at the emit points and simulates them with the connected forces.

Each emitted particle starts at the position and orientation of its emit point and keeps its color, scale and F attributes. The output is a point buffer that can be drawn with [DrawPoints], [DrawBillboards], [DrawMeshAtPoints] or as lines with [DrawLines].

AKA: emitter, simulation, particles

See also: [TurbulenceForce], [DirectionalForce], [SwitchParticleForce]

Also check out the [HowToUseParticles] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **EmitPoints** (BufferWithViews Required) | Points from which particles are emitted. |
| **Emit** (Boolean) | Emits particles at the connected emit points while enabled.<br/><br/>For a fixed number of particles, set MaxParticleCount to -1 and use [Once] or [Trigger] to emit a single burst. |
| **Reset** (Boolean) | Clears all particles.<br/><br/>Connect [HasTimeChanged] to reset on rewind or looping. |
| **Update** (Boolean) | If disabled, the simulation is not updated. |
| **MaxParticleCount** (Int32) | The length of the cycle buffer holding the simulated particles. Depending on the number of emitted particles it defines the maximum possible particle lifetime.<br/><br/>If set to -1 it will use the count of emit points. |
| **EmitVelocity** (Single) | Initial velocity of emitted particles along the z-axis of their emit point. |
| **EmitVelocityFactor** (Int32) | Scales EmitVelocity by an attribute of the emit point.<br/><br/>None: no scaling.<br/>F1 / F2: scales by the F1 or F2 attribute. |
| **RadiusFactor** (Single) | Some of the forces use the particle radius for collision calculation. The radius is set on emit time by the emit point Scale and this factor.<br/>For consistency we aligned that factor with the default point size for [DrawPoints] which renders points with a radius of 1/100 units. |
| **EmitMode** (Int32) | How particles are inserted into the particle buffer. This order matters when drawing particles as lines. Changing it might require a reset.<br/><br/>Sequential: emitted particles are written one after another into the cycle buffer.<br/>ForLines: reserves a block of the buffer per emit point and inserts separators, so the particles of each emit point can be drawn as a connected line. |
| **LifeTime** (Single) | The lifetime of particles in bars (depending on the current BPM rate).<br/>A negative setting will compute the maximum lifetime from the MaxParticleCount and the number of currently emitted particles.<br/>This will lead to flickering if changing the emit count during playback. |
| **Speed** (Single) | The simulation speed. If set to 0 the simulation will be paused.<br/>Negative simulation speed can shortly look like rewinding but the simulation will quickly become inconsistent. |
| **OrientTowardsVelocity** (Single) | How strongly particles rotate to face their direction of movement. |
| **Drag** (Single) | A drag factor applied per simulation step. This can be useful for stabilizing simulations where forces insert too much energy (i.e., particle velocity) into the system. |
| **SetF1To** (Int32) | Overrides the F1 attribute of the particles, e.g. to control size or color in the draw operators.<br/><br/>KeepOriginal: keeps the value of the emit point.<br/>ParticleAge: normalized age (0 at emission, 1 at the end of the lifetime).<br/>ParticleSpeed: the particle velocity. |
| **SetF2To** (Int32) | Overrides the F2 attribute of the particles. Same options as SetF1To; the age is clamped to 0..1. |
| **ParticleForces** (ParticleSystem Required) | Forces such as [TurbulenceForce] or [SwitchParticleForce]. |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

