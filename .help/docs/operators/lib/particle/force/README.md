# Lib.particle.force

## Operators

- [**AxisStepForce**](AxisStepForce.md) — Kicks randomly selected particles along a random X, Y or Z axis direction.
- [**CollisionForce**](CollisionForce.md) — Simulates collisions between particles treated as spheres.
- [**CustomForce**](CustomForce.md) — Applies a custom particle force written as a short HLSL code fragment.
- [**DirectionalForce**](DirectionalForce.md) — Accelerates all particles in a constant direction.
- [**FieldDistanceForce**](FieldDistanceForce.md) — Pulls particles towards the surface of a signed distance field.
- [**FieldVolumeForce**](FieldVolumeForce.md) — Uses a signed distance field as a volume that particles collide with, are attracted to or repelled from.
- [**FollowMeshSurfaceForce**](FollowMeshSurfaceForce.md) — Keeps particles close to the surface of a mesh and lets them flow along it.
- [**MeshVolumeForce**](MeshVolumeForce.md) — Uses a mesh as a volume that particles collide with, are attracted to or repelled from.
- [**ReconstructiveForce**](ReconstructiveForce.md) — Pulls particles back towards their matching target points inside a spherical volume.
- [**SnapToAnglesForce**](SnapToAnglesForce.md) — Gradually aligns the particle velocities to fixed angle steps within a plane.
- [**SwitchParticleForce**](SwitchParticleForce.md) — Passes one of the connected particle forces to the [ParticleSystem], selected by Index.
- [**TextureMapForce**](TextureMapForce.md) — Accelerates particles by the vectors of a signed normal map that is stretched over the camera view.
- [**TurbulenceForce**](TurbulenceForce.md) — Adds a curl noise turbulence to the particle velocities.
- [**VectorFieldForce**](VectorFieldForce.md) — Accelerates particles by the vectors of a vector field sampled at their positions.
- [**VelocityForce**](VelocityForce.md) — Accelerates, damps or limits the speed of particles without changing their direction.
- [**VerletRibbonForce**](VerletRibbonForce.md) — Experimental. Simulates particles as chains of connected segments, like ropes or ribbons, using Verlet integration.

---

*Auto-generated from the operator library.*
