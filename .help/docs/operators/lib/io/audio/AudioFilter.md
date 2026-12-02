# AudioFilter

*in [Lib.io.audio](README.md)*

Filters the audio flowing through it with a low-pass or high-pass filter.

Everything wired into Input shares the effect. Wire Result into an [AudioBus], directly or through other audio ops.

AKA: LPF, HPF, EQ, equalizer, cutoff, resonance, sweep

Tips

Animate Cutoff for filter sweeps; changes glide, so it doesn't click.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Input** (AudioGraphNode) | Audio sources or audio graph nodes to process. |
| **Volume** (Single) | Gain folded into all contained sources. 1 keeps the level unchanged. |
| **Mode** (Int32) | LowPass keeps what is below Cutoff, HighPass what is above it. |
| **Cutoff** (Single) | Frequency in Hz where the filter starts to attenuate at 12 dB per octave, clamped to 20..20000. |
| **Resonance** (Single) | Emphasis around Cutoff, clamped to 0.1..20. 0.707 has no peak; higher values boost and ring. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.AudioGraphNode |

