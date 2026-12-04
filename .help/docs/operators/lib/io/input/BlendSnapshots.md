# BlendSnapshots

*in [Lib.io.input](README.md)*

Procedurally triggers and cross-fades the snapshots of the composition this operator lives in.

Drives the editor's snapshot blend from operator inputs, so snapshots can be sequenced or mixed from LFOs, audio reactions, or other animation without touching the Variations window. Provide a list of snapshot indices and a matching list of weight factors; the weights are normalized and applied as a live blend while Enable is on.

This is an editor-only operator: an exported player has no snapshot system, so it has no effect there. Connect Result into a command chain so the operator is evaluated every frame.

AKA: snapshot mixer, preset blend, variation crossfade

Tips:
- Use Mode 'ControllerIndices' to address snapshots by their launchpad/MIDI index, which stays stable when you reorder them.
- Weight factors below or at zero are ignored, so a single non-zero weight simply activates that snapshot.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Enable** (Boolean) | While on, the listed snapshots are blended into the composition. Turning it off releases control back to manual blending. |
| **SnapshotIndices** (List`1) | Which snapshots to blend, interpreted according to Mode. |
| **WeightFactors** (List`1) | Blend weight for each entry in SnapshotIndices. Normalized internally, so only the relative proportions matter. |
| **Mode** (Int32) | How SnapshotIndices are interpreted: by controller/launchpad index (stable) or by ordinal position. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Command |

