# CustomPointShader

*in [Lib.point.modify](README.md)*

Manipulates the points of a buffer with a short HLSL code fragment - a very fast way to write custom compute shaders.

Modify the prepared point `p` (Position, Rotation, Color, Scale, FX1/FX2). `idx` is the point index, `f` its normalized 0…1 position in the buffer. Helpers like SampleGradient(f), Biased(f) and quaternion functions are available. Explore the presets for examples.

Full documentation: https://help.tixl.app/advanced/UsingCustomShaders/

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Offset** (Vector3) | — |
| **A** (Single) | — |
| **B** (Single) | — |
| **C** (Single) | — |
| **D** (Single) | — |
| **GainAndBias** (Vector2) | — |
| **Image** (Texture2D) | — |
| **Gradient** (Gradient) | — |
| **ShaderCode** (String) | — |
| **AdditionalDefines** (String) | — |
| **TemplateFile** (String) | — |
| **Count** (Int32) | — |
| **ShaderResources** (ShaderResourceView) | — |
| **ConstantBuffers** (Buffer) | — |
| **TimeScale** (Single) | If not set to 0, the operator is updated every frame and no longer cached. |
| **Field** (ShaderGraphNode) | — |
| **UseSimBuffer** (Boolean) | Applies changes directly on the incoming buffer. This can be useful in combination with [PointSimulation].<br/>Check out the Flash Simulation preset example. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |
| **ShaderCode_** | System.String |

