# Lib.render.postfx

## Operators

- [**AttachTextureBundle**](AttachTextureBundle.md) — Passes the render bundle (depth, normal, velocity and camera) of BundleFrom on to Texture.
- [**DepthOfField**](DepthOfField.md) — Blurs a rendered image depending on the distance to a focus plane, simulating the depth of field of a camera lens.
- [**GodRays**](GodRays.md) — Draws light rays (god rays) from a light position, using the depth buffer to let scene objects occlude the rays.
- [**HandleTextureBundle**](HandleTextureBundle.md) — Resolves the buffers and camera a post effect needs.
- [**MotionBlur**](MotionBlur.md) — Blurs moving parts of a rendered image along their motion, like a camera with an open shutter.
- [**ProjectLight**](ProjectLight.md) — Renders light rays from a projected image into a scene, including the shadows cast by scene objects.
- [**SSAO**](SSAO.md) — Adds screen space ambient occlusion (SSAO) to a rendered 3D scene.
- [**ScreenSpaceAO**](ScreenSpaceAO.md) — Darkens creases and contact areas by tracing short rays through the depth and normal buffers of the rendered scene.
- [**ScreenSpaceLighting**](ScreenSpaceLighting.md) — Adds contact shading, color bleeding and reflections of what is visible on screen, using the depth, normal and velocity buffers of the rendered scene.
- [**ScreenSpaceReflections**](ScreenSpaceReflections.md) — Adds reflections of what is visible on screen to surfaces, using the depth and normal buffers of the rendered scene.
- [**TXAA**](TXAA.md) — Temporal anti-aliasing (TXAA) that smooths edges and reduces specular flickering by accumulating frames rendered with sub-pixel camera jitter.
- [**TemporalAccumulation**](TemporalAccumulation.md) — Blends each new frame of an image over the accumulated result of the previous frames.

---

*Auto-generated from the operator library.*
