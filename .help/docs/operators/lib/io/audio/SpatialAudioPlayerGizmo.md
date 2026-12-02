# SpatialAudioPlayerGizmo

*in [Lib.io.audio](README.md)*

Debug visualization gizmo for spatial audio. Shows source/listener locators with direction indicators, min/max distance spheres, and directional cones

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ContextKey** (String) | Not used yet. |
| **SourcePosition** (Vector3) | — |
| **SourceRotation** (Vector3) | Rotation of the audio source (for directional cone) |
| **ListenerPosition** (Vector3) | — |
| **ListenerRotation** (Vector3) | Rotation/orientation of the listener |
| **MinDistance** (Single) | Radius of the inner (full volume) distance sphere. |
| **MaxDistance** (Single) | Radius of the outer (silent) distance sphere. |
| **InnerConeAngle** (Single) | Inner cone angle in degrees (full volume zone) |
| **OuterConeAngle** (Single) | Outer cone angle in degrees (attenuated volume zone) |
| **ConeLength** (Single) | Length of the cone visualization |
| **Color** (Vector4) | — |
| **Visibility** (GizmoVisibility) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

