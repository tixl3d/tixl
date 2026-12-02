# Round

*in [Lib.numbers.float.adjust](README.md)*

Rounds a value to steps, with an adjustable smooth transition between the steps.

With RoundRatio 1 the value is rounded to the nearest step. Lower ratios keep a linear ramp between the steps, and 0 leaves the value unchanged. See https://www.desmos.com/calculator/rojg8taxot for a visualization.

AKA: quantize, snap, steps

See also: [Ceil], [Floor]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single) | — |
| **StepsPerUnit** (Single) | Number of steps per unit. 1 rounds to integers, 4 to multiples of 0.25. |
| **RoundRatio** (Single) | 0: no rounding. 1: hard rounding to the nearest step. Values in between produce smooth stairs. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

