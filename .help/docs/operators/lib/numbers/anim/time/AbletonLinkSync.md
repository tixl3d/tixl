# AbletonLinkSync

*in [Lib.numbers.anim.time](README.md)*

Synchronizes with Ableton Link sessions (experimental).

It uses the Ableton Link library to find available Link peers and connects to them automatically. All instances share the same connection. Several output formats map Link timing to TiXL time units.

If the connection is cancelled by the host or a client, a reconnect may need to be triggered.

See also: [SetPlaybackTime], [SetBpm]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **OutputType** (Int32) | We attempt to map the incoming timing signals to Tooll's measure units.<br/><br/>- Measure: 1 unit per bar (e.g. per 4 beats)<br/>- Phase: Phase returned by Link<br/>- Beats: Beats returned by Link offset by start measure<br/>- Time: Time returned by Link / 1000<br/>- Quantum: In order to enable the desired bar and loop alignment, an application provides a quantum value to Link that specifies, in beats, the desired unit of phase synchronization. Link guarantees that session participants with the same quantum value will be phase aligned, meaning that if two participants have a 4 beat quantum, beat 3 on one participant’s timeline could correspond to beat 11 on another’s, but not beat 12 (see Link documentation)<br/> |
| **TriggerStartPlaying** (Boolean) | Sends a start signal |
| **TriggerStopPlaying** (Boolean) | Sends a stop signal |
| **TriggerReconnect** (Boolean) | Closes and restarts the connection. This may be necessary if the host cancels the connection. |
| **AutoConnect** (Boolean) | If there are no peers found, we try to reconnect every 3 seconds. |
| **PauseIfDisconnected** (Boolean) | Normally Ableton Link would keep playing even if connection gets lost. If this option is enabled the output will be paused if there are no other peers. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |
| **Tempo** | System.Single |
| **IsConnected** | System.Boolean |

