# LoadAnimatedGltf

*in [Lib.mesh.generate](README.md)*

A small wrapper setup to load and pose an animated GLTF scene.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ClipIndex** (Int32) | Index of the animation clip. Wraps around the number of clips. |
| **Path** (String) | Path to a .glb or .gltf file. |
| **OverrideTime** (Single) | If connected, the clip is sampled at this time in seconds instead of the playback time. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

