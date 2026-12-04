# RenderToCubeMap

*in [Lib.render.shading](README.md)*

Renders the connected scene six times from one point into a cube map, e.g. for [ProjectOntoStage] or [SetEnvironment].

The cube map is placed with Position and Rotation, or follows a camera connected to CameraReference. Each face uses a 90° field of view. Cameras inside the connected scene are bypassed. During each face the int variable `CubeFace` holds the face index in cube map order (+X, -X, +Y, -Y, +Z, -Z).

With a TileSize above 1x1, each frame renders only one texel per tile and refines the rest over the following frames, from a coarse grid to every texel. With MaxSamples above 1, jittered samples keep accumulating, which anti-aliases the result. Moving the cube reprojects what was accumulated; changes to the scene are not detected, so use Reset or NeighborhoodClipping. Content that depends on the render resolution, like texture mip selection, point sizes or screen-space effects inside the scene, sees the reduced resolution.

The scene is evaluated six times per frame. Operators that advance state on every evaluation, like particle simulations or feedback effects, run six times as fast.

AKA: cubemap, environment map, skybox, reflection probe, 360

See also: [TextureToCubeMap], [Equirectangle], [RenderTarget]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | The scene rendered into each face. |
| **Resolution** (Int32) | Width and height of each cube face in pixels. |
| **ClearColor** (Vector4) | Background color of each face. |
| **TextureFormat** (Format) | Format of the cube map. sRGB formats are not supported. |
| **GenerateMips** (Boolean) | Generates mip levels, e.g. for blurred reflections. |
| **Multisampling** (Int32) | Multisample anti-aliasing for the faces. Smooths geometry edges that would otherwise show as staircases wherever the cube map is magnified, e.g. on [ProjectOntoStage] walls. Costs one face-sized multisampled buffer and a resolve per face. |
| **PostAntiAliasing** (Int32) | Smooths edges after rendering, per face. FXAA also catches aliasing MSAA cannot, e.g. inside textures and shader patterns, but softens fine detail slightly. |
| **Position** (Vector3) | Center of the cube map in world space. Ignored when CameraReference is connected. |
| **Rotation** (Vector3) | Rotation of the cube map in degrees. Keep at zero for reflections and environment lookups, which expect world-aligned cube maps. Ignored when CameraReference is connected. |
| **ClipPlanes** (Vector2) | Near and far clip distance of the faces. Ignored when a perspective camera is connected to CameraReference. |
| **CameraReference** (Object) | Optional camera whose position, rotation and clip planes override the parameters above. |
| **TileSize** (Int32) | Renders only one texel per tile each frame and refines the rest over the following frames, from a coarse grid to every texel. 8x8 costs about 1/64 of a full render for pixel-heavy content like [RaymarchField] and needs 64 frames until every texel has a sample. Mesh vertices are still processed in full every frame. 1x1 renders every texel. |
| **MaxSamples** (Int32) | Number of jittered samples averaged per texel, which anti-aliases the result. Higher values smooth further but react slower to changes. 1 renders every frame afresh, as without accumulation. |
| **NeighborhoodClipping** (Single) | Limits the accumulated colors to what this frame's samples around each texel allow, so animation and moving edges stop ghosting. 0 disables it; around 1 is tight, higher values keep more fine detail. With large tiles, detail smaller than a tile can flicker when it is tight. |
| **Reset** (Boolean) | Discards the accumulated samples, e.g. after changing the scene. |

## Outputs
| Name | Type |
|---|---|
| **CubeMap** | T3.Core.DataTypes.Texture2D |

