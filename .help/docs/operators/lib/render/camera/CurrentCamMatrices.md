# CurrentCamMatrices

*in [Lib.render.camera](README.md)*

Returns the world-to-clip-space matrix of the current context camera.

The Command output must be evaluated within the subgraph of a camera. The matrix is transposed and returned as an array of four Vector4 rows, e.g. to pass it into a shader constant buffer. This is used internally for things like rendering shadow maps.

See also: [CamPosition]

## Outputs
| Name | Type |
|---|---|
| **Command** | T3.Core.DataTypes.Command |
| **WorldToClipSpace** | System.Numerics.Vector4[] |

