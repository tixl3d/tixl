# TriggerAnim

*in [Lib.numbers.anim.animators](README.md)*

Generates an animation value that is started by a boolean trigger.

It offers a variety of shapes and modes. An example setup: [HasValueIncreased] → [TriggerAnim] → [SampleGradient] → [Blob].

Tips:
- Hold CTRL to directly manipulate rate and shape in the graph.

See also: [AdsrEnvelope], [AnimValue]
Also check out the [HowToAnimate] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Trigger** (Boolean Relevant) | — |
| **Shape** (Int32) | — |
| **AnimMode** (Int32) | — |
| **Duration** (Single) | — |
| **Base** (Single) | — |
| **Amplitude** (Single) | — |
| **Delay** (Single) | — |
| **Bias** (Single) | — |
| **TimeMode** (Int32) | — |
| **UseTriggerVar** (String) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |
| **HasCompleted** | System.Boolean |

