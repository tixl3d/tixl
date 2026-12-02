# MidiClip

*in [Lib.io.midi](README.md)*

Loads a standard MIDI file (.mid / .midi) and presents it as a timeline-bound DataClip. Appears in the timeline clip area; drag and trim like any other TimeClip.

The file's tracks are converted into data channels following the MIDI recording conventions: notes become interval events carrying the raw velocity (0-127), control changes, pitch bend and channel pressure become tick events with raw MIDI values. The file name takes the place of the device name, so replaying through [SimulateIoData] drives [MidiInput] operators whose Device is set to the file name.

Parsing is shared, so multiple [MidiClip] ops referencing the same file share one converted dataset.

AKA: LoadMidiFile, midi file, mid

## Outputs
| Name | Type |
|---|---|
| **Clip** | T3.Core.DataTypes.DataSet.DataClip |

