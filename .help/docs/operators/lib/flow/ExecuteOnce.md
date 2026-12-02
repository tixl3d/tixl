# ExecuteOnce

*in [Lib.flow](README.md)*

Obsolete. Use [Execute] or [RenderTarget] with [Once] connected to IsEnabled.

Executes the subgraph only once. This can be useful for initializing buffers or resetting states.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | — |
| **Trigger** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
| **OutputTrigger** | System.Boolean |

