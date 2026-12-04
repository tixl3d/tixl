# AnalyzeFloatList

*in [Lib.numbers.floats.process](README.md)*

Computes the minimum, maximum and average of a float list.

NaN and infinite entries are skipped for min and max; the AllValid output is false if the list contains any of them. An empty list outputs NaN.

AKA: statistics, min, max, mean

See also: [SumRange]

## Outputs
| Name | Type |
|---|---|
| **Min** | System.Single |
| **Max** | System.Single |
| **AverageMean** | System.Single |
| **AllValid** | System.Boolean |

