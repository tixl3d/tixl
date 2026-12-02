# AudioReaction

*in [Lib.io.audio](README.md)*

Derives reactive values — level, hits, counts — from audio, for driving animation.

By default it analyses the final mix, so it reacts to whatever is audible with no wiring. Note that in Live Interactive projects the analysis comes from the audio input device instead of the mix.

To react to one source rather than everything, insert it into the audio graph: wire sources into Source and route Result on into an [AudioBus]. It then analyses just those sources and passes them through unchanged. Wiring Source while leaving Result unconnected cannot work for timeline clips or video audio — the operator warns when that happens.

InputBand selects what is measured (raw or normalized FFT, frequency bands, their peaks or attacks), and WindowCenter, WindowWidth and WindowEdge narrow it to part of the spectrum. Output picks what Level carries: a pulse per hit, time since the last hit, a hit count, the windowed level, or an accumulating total.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Amplitude** (Single) | Multiplier for the output value. |
| **InputBand** (Int32) | Analysis data the window is applied to.<br/>RawFft: FFT gain.<br/>NormalizedFft: normalized FFT.<br/>FrequencyBands: frequency band levels.<br/>FrequencyBandsPeaks: band peaks.<br/>FrequencyBandsAttacks: band attacks, good for detecting beats. |
| **WindowCenter** (Single) | Normalized position (0..1) of the analyzed frequency window across the bins. |
| **WindowEdge** (Single) | Normalized width of the soft falloff at both sides of the window. |
| **WindowWidth** (Single) | Normalized width (0..1) of the window's flat center. |
| **Threshold** (Single) | A hit is detected when the windowed level rises above this value. |
| **MinTimeBetweenHits** (Single) | Minimum time in bars between two detected hits. |
| **Output** (Int32) | Pulse: 1 at a hit, fading to 0 within one bar.<br/>TimeSinceHit: time in bars since the last hit.<br/>Count: number of hits since reset.<br/>Level: the windowed level.<br/>AccumulatedLevel: steadily increasing sum of the level, useful for driving speed. |
| **Bias** (Single) | Exponent applied to Pulse, TimeSinceHit and Level outputs. |
| **Reset** (Boolean) | Resets Count and AccumulatedLevel. |
| **Source** (AudioGraphNode) | Optional audio sources to analyze instead of the final mix. Route Result into an [AudioBus]. |

## Outputs
| Name | Type |
|---|---|
| **Level** | System.Single |
| **Result** | T3.Core.DataTypes.AudioGraphNode |
| **WasHit** | System.Boolean |
| **HitCount** | System.Int32 |

