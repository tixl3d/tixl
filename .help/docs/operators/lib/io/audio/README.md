# Lib.io.audio

## Operators

- [**AudioBus**](AudioBus.md) — Output of the audio processing graph. Collects the audio sources wired into it (recursively, through [CombineAudio]s) and routes them into a bus under the operator mixer, with a master Volume.
- [**AudioClip**](AudioClip.md) — A timeline audio clip as an operator. Drop it on the timeline and it plays through the audio engine while the playhead is inside its time range — with all the standard clip interactions (drag, trim, split, snap, delete).
- [**AudioClipPlayer**](AudioClipPlayer.md) — Plays timeline [AudioClip]s. With AutoCollect on (default) it plays every [AudioClip] in the same composition — no wiring needed. You can also wire specific [AudioClip] outputs into it for explicit control.
- [**AudioCompressor**](AudioCompressor.md) — Adds a compressor to the audio flowing through it, evening out dynamics.
- [**AudioEcho**](AudioEcho.md) — Adds an echo/delay to the audio flowing through it.
- [**AudioFilter**](AudioFilter.md) — Filters the audio flowing through it with a low-pass or high-pass filter.
- [**AudioLevel**](AudioLevel.md) — A level-meter tap for the audio graph.
- [**AudioReaction**](AudioReaction.md) — Derives reactive values — level, hits, counts — from audio, for driving animation.
- [**AudioReverb**](AudioReverb.md) — Adds a reverb to the audio flowing through it.
- [**AudioToneGenerator**](AudioToneGenerator.md) — Generates a tone (sine, square, saw, triangle or noise) with an ADSR envelope as an audio-graph source.
- [**CombineAudio**](CombineAudio.md) — Combines audio sources into one reference and applies a Volume that folds into every source it contains.
- [**DuckAudioLevel**](DuckAudioLevel.md) — Converts a level signal into a smoothed ducking gain.
- [**PlayAudioSample**](PlayAudioSample.md) — Plays an audio file as a triggered sample, with an optional ADSR envelope.
- [**PlaySpatialAudioSample**](PlaySpatialAudioSample.md) — Plays an audio file as a 3D positional sound source relative to a listener (usually the camera).
- [**SpatialAudioPlayerGizmo**](SpatialAudioPlayerGizmo.md) — Debug visualization gizmo for spatial audio. Shows source/listener locators with direction indicators, min/max distance spheres, and directional cones

---

*Auto-generated from the operator library.*
