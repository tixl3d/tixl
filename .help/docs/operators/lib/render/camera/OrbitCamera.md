# OrbitCamera

*in [Lib.render.camera](README.md)*

Sets a camera that orbits around the scene with optional random wobble for an easy dynamic camera setup.

Each angle input combines a base value in degrees (X) with a random wobble range (Y) that is animated with Perlin noise controlled by WobbleSpeed, WobbleComplexity and Seed. The Reference output can be used like that of a [Camera].

This operator was previously known as RandomCamera.

AKA: turntable, orbit, random, shake, handheld

See also: [Camera], [ActionCamera]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | Scene input |
| **CameraTargetPosition** (Vector3) | Point the camera looks at. Note that the orbit itself stays centered around the world origin. |
| **FOV** (Single) | Defines the field of view (fov) or focal length of the camera in degrees |
| **DistanceToTarget** (Single) | Radius of the orbit around the world origin. |
| **SpinRate** (Single) | Orbit revolutions per time unit (bar). |
| **SpinOffset** (Single) | Orbit angle offset in degrees. |
| **OrbitAngleAndWobble** (Vector2) | X = Elevation angle of the orbit in degrees<br/>Y = Random wobble range in degrees |
| **AimRollAngleAndWobble** (Vector2) | X = Rolls the camera in degrees<br/>Y = Random wobble range in degrees |
| **AimPitchAngleAndWobble** (Vector2) | X = Turns the view direction up or down in degrees<br/>Y = Random wobble range in degrees |
| **AimYawAngleAndWobble** (Vector2) | X = Turns the view direction left or right in degrees<br/>Y = Random wobble range in degrees |
| **SpinAngleAndWobble** (Vector2) | X = Additional orbit angle in degrees, same as SpinOffset<br/>Y = Random wobble range in degrees |
| **WobbleSpeed** (Single) | Speed of the random wobble of all angle inputs. |
| **WobbleComplexity** (Int32) | Number of noise octaves for the wobble (1 to 8). |
| **Damping** (Single) | Smooths the camera motion over time. 0 = no damping, values close to 1 are very smooth. |
| **Seed** (Int32) | Random seed for the wobble and the initial orbit angle. |
| **NearFarClip** (Vector2) | Defines the start and end of the area in which objects are rendered by the camera. |
| **RotationOffset** (Vector3) | Additional aim rotation in degrees (X: yaw, Y: pitch, Z: roll). |
| **PositionOffset** (Vector3) | Offsets the camera position, rotated with the orbit. |
| **AspectRatio** (Single) | For values of 0 or below, the aspect ratio of the current render resolution is used. |
| **Up** (Vector3) | Up vector of the camera before the roll is applied. |
| **OverrideTime** (Single) | If connected, replaces the local time used for spinning and wobble. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
| **Reference** | System.Object |

