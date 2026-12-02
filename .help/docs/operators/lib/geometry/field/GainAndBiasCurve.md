# GainAndBiasCurve

*in [Lib.geometry.field](README.md)*

Produces a RemapCurve applying Schlick gain and bias to a 0..1 value. X is gain, Y is bias; 0.5/0.5 is the identity.

Matches the remapping of GPU ops using GainAndBias parameters, so CPU fields and shaders shape values identically.

## Outputs
| Name | Type |
|---|---|
| **Curve** | T3.Core.DataTypes.RemapCurve |

