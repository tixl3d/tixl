# Locator

*in [Lib.render.gizmo](README.md)*

Adds a visible point with an interactive transform gizmo to a scene and outputs its position.

The Pos output can be connected to position inputs of other operators to link them, e.g. a [PointLight], a [Transform] or the [GodRays] effect. The DistanceToCamera output allows using the locator as a visible focus target for [DepthOfField].

The locator is only drawn if gizmos are enabled (see Visibility).

AKA: null, empty, helper, target, marker

See also: [TransformPoints], [TransformMesh], [RotateTowards]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Position** (Vector3) | — |
| **Size** (Single) | Scales the drawn locator. |
| **Thickness** (Single) | Line thickness of the drawn locator. |
| **Color** (Vector4) | — |
| **Label** (String) | Name displayed next to the locator in the viewport. |
| **Visibility** (GizmoVisibility) | Off = Never visible<br/>On = Always visible<br/>IfSelected = Visible when selected in the graph<br/>Inherit = Visible when "Toggle Gizmos and Floor Grid" is enabled in the output window |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
| **Pos** | System.Numerics.Vector3 |
| **DistanceToCamera** | System.Single |

