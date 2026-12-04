# TimeClipPlayer

*in [Lib.flow](README.md)*

Renders timeline Command time clips. With AutoCollect on (default) it executes every unwired time clip in the same composition — no wiring needed. Specific clip outputs can also be wired into it for explicit control.

Clips on upper timeline rows draw on top of lower rows. Each clip still respects its own time range and time remapping. Wiring a clip into any consumer removes it from auto-collection — the consumer takes over.

Tips:
- Use only one auto-collecting [TimeClipPlayer] per composition, wired into the render chain (e.g. via a [Group]).

See also: [TimeClip]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Clips** (Command) | Optional: wire specific time-clip outputs here to render them in this order, before any auto-collected clips. |
| **AutoCollect** (Boolean) | When on (default), execute every sibling time clip whose clip output is not connected. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

