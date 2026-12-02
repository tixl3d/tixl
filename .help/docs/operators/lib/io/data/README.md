# Lib.io.data

## Operators

- [**LoadDataClip**](LoadDataClip.md) — Loads a recorded .data file and presents it as a timeline-bound DataClip. Appears in the timeline clip area; drag and trim like any other TimeClip.
- [**SampleFloatFromDataClip**](SampleFloatFromDataClip.md) — Samples one channel of a DataClip at the current time: the value of the last event at or before the playhead.
- [**SampleGateFromDataClip**](SampleGateFromDataClip.md) — Samples a note channel of a DataClip at the current time: Gate is true while a note interval is active, Velocity carries its raw velocity (0-127).
- [**SimulateIoData**](SimulateIoData.md) — Replays one or more recorded DataClips so MidiInput and OscInput operators react identically to live hardware. Use case: tweak audio reactions, midi mappings, and animations against a captured live performance without the original devices plugged in.

---

*Auto-generated from the operator library.*
