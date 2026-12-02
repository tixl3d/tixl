# DrawQuiz

*in [Lib.flow.skillQuest](README.md)*

Compares a drawn solution with a reference scene for skill quest challenges.

Connect the solution commands to YourSolution. The DoNotChange input holds the hidden reference and must stay connected.

See also: [ImageQuiz], [ValueQuiz]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **YourSolution** (Command Required) | — |
| **DoNotChange** (Command Required) | This is the reference input.<br/>Do not disconnect. |
| **DifferenceRange** (Vector2) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

