# AttributesFromImageChannels

*in [Lib.point.modify](README.md)*

Modifies point attributes like position, rotation, scale, F1 or F2 from the brightness and RGB channels of an image sampled at each point position.

The image is projected onto the XY plane (-1...1 covers the full image). For each of Brightness, Red, Green and Blue select the target attribute and scale the channel value with its Factor and Offset. The image alpha scales the effect.

See also: [TransformWithImage], [LinearSamplePointAttributes], [SamplePointColorAttributes]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **Brightness** (Int32) | Target attribute for the average of the RGB channels. |
| **BrightnessFactor** (Single) | — |
| **BrightnessOffset** (Single) | — |
| **Red** (Int32) | Target attribute for the red channel. |
| **RedFactor** (Single) | — |
| **RedOffset** (Single) | — |
| **Green** (Int32) | Target attribute for the green channel. |
| **GreenFactor** (Single) | — |
| **GreenOffset** (Single) | — |
| **Blue** (Int32) | Target attribute for the blue channel. |
| **BlueFactor** (Single) | — |
| **BlueOffset** (Single) | — |
| **Texture** (Texture2D Required) | — |
| **Center** (Vector3) | — |
| **Stretch** (Vector2) | — |
| **Scale** (Single) | — |
| **TextureRotate** (Vector3) | — |
| **TextureMode** (TextureAddressMode) | — |
| **Visibility** (GizmoVisibility) | — |
| **RotationSpace** (Int32) | Object: rotations also rotate the point positions around the origin. Point: only the point orientation is rotated. |
| **TranslationSpace** (Int32) | Object: position offsets are applied in world axes. Point: offsets are rotated by each point orientation. |
| **Mode** (Int32) | Currently not used. |
| **Strength** (Single) | — |
| **StrengthFactor** (Int32) | Optionally scales the strength per point with its F1 or F2 attribute. |
| **GainAndBias** (Vector2) | Applied to the sampled channel values before the factors. |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

