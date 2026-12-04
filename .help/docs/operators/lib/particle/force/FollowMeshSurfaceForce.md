# FollowMeshSurfaceForce

*in [Lib.particle.force](README.md)*

Keeps particles close to the surface of a mesh and lets them flow along it.

Each particle searches the closest face of the whole mesh every frame, so the cost grows with particle count times face count. Use simple low-poly meshes.

See also: [MeshVolumeForce], [FieldDistanceForce]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Amount** (Single) | The acceleration towards and on the surface. |
| **RandomizeSpeed** (Single) | A random factor on the target speed. |
| **SurfaceDistance** (Single) | The distance above the surface the particles will try to maintain.<br/><br/>Note: The effect does not work well with negative distances. |
| **RandomSurfaceDistance** (Single) | A random offset on the target surface distance. |
| **Spin** (Single) | Add a random rotation. This could be useful for wiggling or vein-like motions. |
| **RandomSpin** (Single) | A continuous random offset onto the spin. This can lead to more natural looking effects. |
| **RandomPhase** (Single) | Can be used to animate the random offsets mentioned above. |
| **MeshBuffers** (MeshBuffers Required) | Low-poly mesh the particles follow. |
| **ShowGizmo** (GizmoVisibility) | When enabled shows an outline of the mesh if the output window has the Show Gizmos enabled. |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

