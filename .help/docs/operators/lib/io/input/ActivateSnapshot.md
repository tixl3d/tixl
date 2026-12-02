# ActivateSnapshot

*in [Lib.io.input](README.md)*

Activates one snapshot of the composition this operator lives in, selected by index.

When SetTrigger goes high, the snapshot at Index — taken modulo the number of snapshots in reading order, so any integer wraps to an existing snapshot — is applied, exactly as if its launchpad pad were pressed.

This is an editor-only operator: an exported player has no snapshot system, so it has no effect there. Connect Result into a command chain so the operator is evaluated every frame.

AKA: trigger snapshot, recall snapshot, snapshot index

Tips:
- Drive Index from a counter and pulse SetTrigger on the beat to step through snapshots.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Index** (Int32) | Which snapshot to activate, wrapped modulo the number of snapshots. |
| **SetTrigger** (Boolean) | On its rising edge the snapshot at Index is activated. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Command |

