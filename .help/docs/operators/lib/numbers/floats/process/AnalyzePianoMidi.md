# AnalyzePianoMidi

*in [Lib.numbers.floats.process](README.md)*

Analyzes a list of MIDI note values from [MidiInput] and outputs a velocity pulse and the last played note.

VelocityPulse rises with every newly played note and decays over time. LastNormalizedNote is the index of the strongest new note, normalized to 0 to 1 over the list length.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Input** (List`1) | — |
| **PeakDecay** (Single) | Factor the pulse is multiplied with on each update. Lower values decay faster. |
| **Amplitude** (Single) | Multiplier for VelocityPulse. |
| **GainAndBias** (Vector2) | X: gain, Y: bias. Shapes the velocity response. |

## Outputs
| Name | Type |
|---|---|
| **VelocityPulse** | System.Single |
| **LastNormalizedNote** | System.Single |

