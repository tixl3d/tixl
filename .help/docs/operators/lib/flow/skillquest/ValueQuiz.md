# ValueQuiz

*in [Lib.flow.skillQuest](README.md)*

Computes a visual comparison between a solution and a goal value animation for skill quest challenges.

Connect the solution to the Yours input.

See also: [DrawQuiz], [ImageQuiz]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Yours** (Single Required) | — |
| **Goal** (Single Required) | The reference goal for the current challenge.<br/>Needs to be connected to the (hidden) solution. |
| **DifferenceRange** (Vector2) | — |
| **DisplayValueRange** (Vector2) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

