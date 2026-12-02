# CombineFieldColor

*in [Lib.field.combine](README.md)*

Combines the colors of two or more connected fields.

When bypassed, only the first connected field is passed through.

See also: [CombineSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputFields** (ShaderGraphNode Required) | — |
| **K** (Single) | Mix factor. Only used with the Mix method. |
| **CombineMethod** (Int32) | Mix: blends towards each following field by K.<br/>Add: adds the colors.<br/>Multiply: multiplies the colors. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

