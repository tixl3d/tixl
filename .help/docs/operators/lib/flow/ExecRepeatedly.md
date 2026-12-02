# ExecRepeatedly

*in [Lib.flow](README.md)*

Controls how often the connected subgraph is executed per frame.

The subgraph is executed RepeatCount times, but only every SkipFrameCount+1 evaluations. This can be useful for speeding up or slowing down simulations.

See also: [Loop], [Execute]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | — |
| **RepeatCount** (Int32) | Number of executions per update, clamped to 0..100. 0 disables execution. |
| **SkipFrameCount** (Int32) | Number of evaluations to skip between executions. 0 executes every frame. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

