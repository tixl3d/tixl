# ImageQuiz

*in [Lib.flow.skillQuest](README.md)*

Compares a solution image with a reference image for skill quest challenges.

Connect the solution image to YourSolution. The DoNotChange input holds the hidden reference and must stay connected.

See also: [DrawQuiz], [ValueQuiz]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **YourSolution** (Texture2D Required) | — |
| **DoNotChange** (Texture2D Required) | This is the reference input. <br/>Do not disconnect. |
| **DifferenceRange** (Vector2) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

