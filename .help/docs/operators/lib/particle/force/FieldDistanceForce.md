# FieldDistanceForce

*in [Lib.particle.force](README.md)*

Pulls particles towards the surface of a signed distance field.

Particles outside the field are attracted towards its surface, particles inside are pushed outwards, so they gather on the surface.

See also: [FieldVolumeForce], [FollowMeshSurfaceForce]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Field** (ShaderGraphNode Required) | Signed distance field, e.g. from [SphereSDF] or [BoxSDF]. |
| **Amount** (Single) | Overall strength of the force. |
| **Attraction** (Single) | Acceleration towards the surface for particles outside. |
| **Repulsion** (Single) | Acceleration outwards for particles inside. |
| **NormalSamplingDistance** (Single) | Offset used to sample the field gradient for the surface normal. Larger values give smoother normals. |
| **DecayWithDistance** (Single) | How quickly the attraction decreases with the distance from the surface (exponent). 0 keeps it constant. |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

