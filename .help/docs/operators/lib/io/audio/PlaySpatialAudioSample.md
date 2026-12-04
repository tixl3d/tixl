# PlaySpatialAudioSample

*in [Lib.io.audio](README.md)*

Plays an audio file as a 3D positional sound source relative to a listener (usually the camera).

- Distance attenuation: volume decreases with distance between MinDistance (full volume) and MaxDistance (silent).
- Directional cones: inner/outer cone angles create directional sources (e.g. speakers).
- Listener orientation: panning follows the listener position and rotation.
- 3D mode: Normal (absolute positioning), Relative (source attached to the listener, e.g. for footsteps) or Off (mono playback).

See also: [PlayAudioSample], [SpatialAudioPlayerGizmo]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **AudioFile** (String) | — |
| **PlayAudio** (Boolean) | — |
| **StopAudio** (Boolean) | — |
| **PauseAudio** (Boolean) | — |
| **Volume** (Single) | The master volume level of the audio (0.0 = silent, 1.0 = full volume, >1.0 = amplified) |
| **Mute** (Boolean) | When enabled, mutes the audio output without stopping playback. |
| **Speed** (Single) | Playback speed multiplier (1.0 = normal speed, affects pitch) |
| **Seek** (Single) | Seeks to a normalized position in the audio file (0 = start, 1 = end). |
| **SourcePosition** (Vector3) | — |
| **SourceRotation** (Vector3) | Euler rotation of the source in degrees. Affects directional cones. |
| **MinDistance** (Single) | The distance the audio plays at full volume before attenuation begins |
| **MaxDistance** (Single) | Distance beyond which the audio is silent. Values not greater than MinDistance use MinDistance + 10. |
| **ListenerPosition** (Vector3) | — |
| **ListenerRotation** (Vector3) | The rotation/orientation of the listener (camera) in world space |
| **InnerConeAngle** (Single) | Inner cone angle in degrees (0..360). Audio plays at full volume inside it. |
| **OuterConeAngle** (Single) | Outer cone angle in degrees (0..360). Outside it the audio plays at OuterConeVolume. |
| **OuterConeVolume** (Single) | Volume outside the outer cone angle, clamped to 0..1. |
| **Audio3DMode** (Int32) | The 3D audio processing mode (e.g., normal, head-relative "footsteps/etc.", or disabled "mono") |
| **Visibility** (GizmoVisibility) | Controls the visibility of the spatial audio gizmo in the editor |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Command |
| **IsPlaying** | System.Boolean |
| **IsPaused** | System.Boolean |
| **GetLevel** | System.Single |

