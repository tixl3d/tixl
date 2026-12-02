# GetPosition

*in [Lib.flow.context](README.md)*

Returns the current position, scale and transform matrix of the evaluation context.

The outputs only update when the UpdateCommand output is executed, so it must be connected into a command chain inside the transform hierarchy of interest.

See also: [Transform]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Space** (Int32) | WorldSpace: object to world.<br/>CameraSpace: relative to the current camera.<br/>ClipSpace: projected into clip space (not divided by w). |
| **PositionOffset** (Vector3) | Local offset that gets transformed into the selected space. |

## Outputs
| Name | Type |
|---|---|
| **UpdateCommand** | T3.Core.DataTypes.Command |
| **Position** | System.Numerics.Vector3 |
| **Scale** | System.Numerics.Vector3 |
| **ObjectToWorld** | System.Numerics.Vector4[] |

