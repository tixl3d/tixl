# LogMessage

*in [Lib.flow](README.md)*

Prints a message to the console log when evaluated and executes the connected subgraph.

This can be useful for debugging updates, caching, and timing in complex graphs. Nested LogMessage ops are indented.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SubGraph** (Command) | — |
| **OnlyOnChanges** (Boolean) | Only logs and executes the subgraph when the message changed. |
| **Message** (String) | — |
| **LogLevel** (Int32) | None: logs nothing.<br/>Messages: logs the message, the local time and the damped update duration.<br/>UpdateTime: additionally logs the update duration of the subgraph. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

