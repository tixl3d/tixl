# ImageSequenceClip

*in [Lib.image.generate.load](README.md)*

Plays the images of a folder as a sequence within a time clip in the timeline.

Like other time clips, it is shown as a bar in the DopeSheet of the timeline and can be moved, trimmed and arranged next to and on top of other clips like in video editing software. The sequence is only rendered while the time is within the clip.

AKA: sequence, frames, flipbook

See also: [TimeClip], [MidiClip], [LoadImage]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **FilePath** (String) | Folder containing the images of the sequence. |
| **FrameRate** (Single) | Number of images shown per second. |
| **TriggerUpdate** (Boolean) | Rescans the folder for files. |
| **Color** (Vector4) | Tints the images of the sequence. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

