# CompareFloatLists

*in [Lib.numbers.floats.process](README.md)*

Compares two float lists and outputs the normalized share of differing entries.

0 means all entries are equal, 1 means all differ. If the lists have different lengths, the missing entries count as different. If one list is empty, the result is 1.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ListA** (List`1 Required) | — |
| **ListB** (List`1 Required) | — |
| **Threshold** (Single) | Maximum difference for two entries to count as equal. |

## Outputs
| Name | Type |
|---|---|
| **Difference** | System.Single |

