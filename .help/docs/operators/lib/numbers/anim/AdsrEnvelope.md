# AdsrEnvelope

*in [Lib.numbers.anim](README.md)*

Generates an Attack, Decay, Sustain, and Release (ADSR) envelope, mapped to the Min/Max range.

Envelope:
- Attack: Time to rise from 0 to the peak level of 1.
- Decay: Time to fall from the peak to Sustain.
- Sustain: Level (not time) held after Decay, from 0 to 1.
- Release: Time to fall from the current level back to 0.

Modes:
- Gate: A false-to-true change starts Attack. While Gate stays true, the envelope completes Attack and Decay, then holds Sustain. Setting Gate false starts Release immediately, even during Attack or Decay. Duration is ignored.
- Trigger: Each false-to-true change restarts Attack. Setting Gate false does not release the envelope; Release starts when Duration has elapsed since the trigger. Duration excludes Release; zero or less disables automatic release.

Time Mode Frozen holds the current envelope position and ignores gate/trigger changes. Switching back resumes from that position without catching up on paused time. Attack, Decay, Release, and Duration use the selected Units (bars or seconds). IsActive stays true until Release finishes.

See also: [TriggerAnim]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Gate** (Boolean) | — |
| **Duration** (Single) | — |
| **Mode** (Int32) | — |
| **Envelope** (Vector4) | — |
| **Min** (Single) | — |
| **Max** (Single) | — |
| **TimeMode** (Int32) | — |
| **Units** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |
| **IsActive** | System.Boolean |

