# Sigmoid

*in [Lib.numbers.float.adjust](README.md)*

Applies the logistic sigmoid function 1/(1+e^(Stretch*Value)).

The output is between 0 and 1 and is 0.5 for a Value of 0. With a positive Stretch the output decreases as Value increases; use a negative Stretch for a rising curve.

See also: [SmoothStep], [Remap]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single) | — |
| **Stretch** (Single) | Steepness of the curve. The sign flips the direction. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

