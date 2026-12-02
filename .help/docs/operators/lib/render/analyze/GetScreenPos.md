# GetScreenPos

*in [Lib.render.analyze](README.md)*

Returns the screen space position of a point rendered with the current camera.

X ranges from -aspect ratio to +aspect ratio and Y from -1 to 1. This can be useful to attach labels or annotations to objects rendered by a camera.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **LocalPosition** (Vector3) | Position in the local space of the current object transform. |
| **SetDepthToZero** (Boolean) | Sets the Z component of the result to 0 instead of the clip space depth. In most cases this is what you want for a screen space position. |

## Outputs
| Name | Type |
|---|---|
| **UpdateCommand** | T3.Core.DataTypes.Command |
| **Position** | System.Numerics.Vector3 |

