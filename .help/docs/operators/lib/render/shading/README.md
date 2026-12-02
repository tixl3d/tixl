# Lib.render.shading

## Operators

- [**CubeMapToEquirectangular**](CubeMapToEquirectangular.md) — Unwraps a cube map into a panorama image that shows all directions at once, e.g. to save or post-process a [RenderToCubeMap] or [RaymarchToCubeMap] result.
- [**DefineMaterials**](DefineMaterials.md) — Defines materials for the connected subgraph so they can be selected by name, e.g. with the UseMaterialId parameter of [DrawScene].
- [**DirectionalLight**](DirectionalLight.md) — Adds a directional light, like sunlight, with an arrow gizmo to the connected subgraph.
- [**Equirectangle**](Equirectangle.md) — Renders the connected scene in all directions into an equirectangular color and depth image, e.g. for 360° video, VR or fulldome projection.
- [**GetPointLightOccclusion**](GetPointLightOccclusion.md) — Computes how visible the current point lights are by testing their positions against a depth buffer.
- [**IntToWrapmode**](IntToWrapmode.md) — Converts an integer into a texture wrap mode, e.g. to animate or switch the wrap mode of a sampler.
- [**LenseFlareSetup**](LenseFlareSetup.md) — Draws a pre-made lens flare with center glow, star, shimmer, iris reflections and other elements for a point light.
- [**LenseFlareSetupAdvanced**](LenseFlareSetupAdvanced.md) — Draws a pre-made lens flare like [LenseFlareSetup], but with separate intensity controls for each element.
- [**PointLight**](PointLight.md) — Adds a point light with a transform gizmo to the connected subgraph.
- [**RenderToCubeMap**](RenderToCubeMap.md) — Renders the connected scene six times from one point into a cube map, e.g. for [ProjectOntoStage] or [SetEnvironment].
- [**SetDirectionalLight**](SetDirectionalLight.md) — Adds a directional light, like sunlight, to the connected subgraph.
- [**SetEnvironment**](SetEnvironment.md) — Sets the environment map used for image-based lighting (IBL) and reflections by PBR draw operators in the connected subgraph, and optionally draws it as background.
- [**SetFog**](SetFog.md) — Adds distance fog to the connected subgraph.
- [**SetMaterial**](SetMaterial.md) — Sets the physically based rendering (PBR) material for the connected subgraph, used by [DrawMesh], [DrawScene] and other PBR draw operators.
- [**SetPointLight**](SetPointLight.md) — Adds a point light without a gizmo to the connected subgraph.
- [**SetRequestedResolution**](SetRequestedResolution.md) — Sets the requested resolution for the operators connected to the Texture input, similar to the resolution dropdown of the output window.
- [**SetShadow**](SetShadow.md) — Renders a shadow map of the connected subgraph from a light, so that [DrawMesh] operators inside it receive cast shadows.
- [**SetSpotLight**](SetSpotLight.md) — Adds a spot light to the connected subgraph.
- [**SpotLight**](SpotLight.md) — Adds a spot light with a cone gizmo to the connected subgraph.
- [**TextureToCubeMap**](TextureToCubeMap.md) — Converts an equirectangular 2D image (e.g. an HDRI loaded with [LoadImage]) into a cube map, e.g. for [SetEnvironment].
- [**UseMaterial**](UseMaterial.md) — Applies a material reference to the connected subgraph so that draw operators within it use it.

---

*Auto-generated from the operator library.*
