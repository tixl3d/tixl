# LoadDataClip

*in [Lib.io.data](README.md)*

Loads a recorded .data file and presents it as a timeline-bound DataClip. Appears in the timeline clip area; drag and trim like any other TimeClip.

The Clip output exposes a DataClip value containing the parsed DataSet plus the current timeline-to-source mapping. Downstream consumers (SimulateIoData for replay, future analysis ops) read .Set for content and .Mapping for timing.

Load / unload is shared via DataSetCache so multiple LoadDataClip ops referencing the same file share one parsed dataset.

## Outputs
| Name | Type |
|---|---|
| **Clip** | T3.Core.DataTypes.DataSet.DataClip |

