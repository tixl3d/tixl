# PolarCoordinates

*in [Lib.image.fx.distort](README.md)*

Converts an image between rectangular and polar coordinates. In other words, it wraps a strip into a circle or unwraps a round image into a strip.

AKA: polar, radial, wrap, unwrap, tunnel

See also: [Equirectangle], [ConvertEquirectangle], [BubbleZoom]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **Center** (Vector2) | — |
| **Radius** (Single) | — |
| **RadialBias** (Single) | Exponent applied to the radius. 1 is linear. |
| **RadialOffset** (Single) | Shifts the image along the radius. |
| **Twist** (Single) | Rotates the angle proportional to the radius. Only for Cartesian2Polar. |
| **Stretch** (Vector2) | Scales the angle (X) and radius (Y) lookups. Only for Cartesian2Polar. |
| **Resolution** (Int2) | — |
| **Mode** (Int32) | Cartesian2Polar: Wraps the image around the center. The horizontal axis becomes the angle, the vertical axis the radius.<br/>Polar2Cartesian: Unwraps a round image into a strip. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

