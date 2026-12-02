# RemapFieldValues

*in [Lib.geometry.field](README.md)*

Composes a ScalarField with a RemapCurve: evaluates the field, then remaps its value (e.g. with [GainAndBiasCurve]).

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Field** (ScalarField Required) | — |
| **Curve** (RemapCurve Required) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ScalarField |

