# PrepareSvgLineTransition

*in [Lib.point.io](README.md)*

Writes a normalized progress offset into the F1 attribute of each line point so that line strokes (e.g. from [LoadSvg]) can be drawn in sequence.

It measures all strokes (lines separated by separators) and distributes their start and end across 0...1. [DrawLines] can then use F1 to animate the drawing of the strokes. Strokes need at least two points and there must be at least two strokes. Outputs the number of strokes as StrokeCount.

See also: [LoadSvg], [LineTextPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SourcePoints** (StructuredList) | — |
| **Spread** (Single) | 0: all strokes are drawn simultaneously.<br/>1: strokes are drawn one after another. |
| **SpreadMode** (Int32) | IgnoreStrokeLengths: every stroke gets the same duration.<br/>UseStrokeLength: stroke durations depend on their length.<br/>Weird: experimental. |
| **RandomizeStart** (Single) | Blends each stroke start time towards a random time (0...1). |
| **RandomizeDuration** (Single) | Blends each stroke duration towards a random duration (0...1). |

## Outputs
| Name | Type |
|---|---|
| **ResultList** | T3.Core.DataTypes.StructuredList |
| **StrokeCount** | System.Int32 |

