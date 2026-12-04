# Lib.image.use

## Operators

- [**Blend**](Blend.md) — Blends one image on top of another with a blend mode like normal, screen or multiply.
- [**BlendImages**](BlendImages.md) — Cross-fades between the connected images using a float index.
- [**BlendWithMask**](BlendWithMask.md) — Blends two images by the brightness of a third mask image.
- [**Combine3Images**](Combine3Images.md) — Combines channels of up to three images into the RGB channels of a new image.
- [**CombineMaterialChannels**](CombineMaterialChannels.md) — Combines roughness, metallic and ambient occlusion maps into a single texture for PBR materials with [SetMaterial].
- [**CombineMaterialChannels2**](CombineMaterialChannels2.md) — Combines selected channels of up to three images into a single texture for PBR materials with [SetMaterial].
- [**CustomPixelShader**](CustomPixelShader.md) — Computes the color of every pixel of a texture from a short HLSL code fragment.
- [**DepthBufferAsGrayScale**](DepthBufferAsGrayScale.md) — Converts a depth buffer into a grayscale texture of linear scene depth.
- [**FirstValidTexture**](FirstValidTexture.md) — Outputs the first connected texture that is not null.
- [**Fxaa**](Fxaa.md) — Smooths jagged edges of an image with Fast Approximate Anti-Aliasing (FXAA).
- [**KeepInTextureArray**](KeepInTextureArray.md) — Stores copies of a texture in the slices of a texture array and outputs the array and one selected slice.
- [**KeepPreviousFrame**](KeepPreviousFrame.md) — Keeps a copy of the incoming image so the previous frame can be compared with the current one.
- [**NormalMap**](NormalMap.md) — Converts the brightness of an image into a normal map, e.g. for [SetMaterial].
- [**PickTexture**](PickTexture.md) — Outputs one of the connected textures selected by Index.
- [**RenderWithMotionBlur**](RenderWithMotionBlur.md) — Renders the incoming graph several times per frame with slightly offset local time and averages the results to create motion blur.
- [**SwapTextures**](SwapTextures.md) — Swaps two textures if EnableSwap is true.
- [**UseFallbackTexture**](UseFallbackTexture.md) — Outputs a fallback texture if the main texture is missing.
- [**UseTextureReference**](UseTextureReference.md) — Provides a reference to the texture of a [RenderTarget] to implement feedback effects.

---

*Auto-generated from the operator library.*
