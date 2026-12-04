# AbsoluteSDF

*in [Lib.field.adjust](README.md)*

Takes the absolute value of an SDF's distance, turning every solid into an infinitely thin shell at its surface.

The inside of the shape gets positive distances, so the surface becomes a hollow boundary. Combine with [PushPullSDF] to give that shell a thickness.

See also: [InvertSDF], [CombineSDF]

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

