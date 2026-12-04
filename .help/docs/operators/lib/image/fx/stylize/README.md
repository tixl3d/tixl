# Lib.image.fx.stylize

## Operators

- [**AsciiRender**](AsciiRender.md) — Draws the incoming image as text characters, picking a character for each cell by its brightness, similar to "The Matrix".
- [**ChromaticAbberation**](ChromaticAbberation.md) — Simulates the chromatic aberration of camera lenses, which blurs and splits colors towards the outer edges of the image.
- [**ColorPhysarum**](ColorPhysarum.md) — Work in progress. Simulates physarum-like agents that move across an effect texture and leave colored trails, creating an edge-detect-like look.
- [**DetectEdges**](DetectEdges.md) — Detects edges in the incoming image by comparing each pixel with its neighbors.
- [**Dither**](Dither.md) — Converts an image to two colors using ordered (Bayer) or random dithering.
- [**FakeLight**](FakeLight.md) — Applies fake lighting to an image by treating its brightness as a height map.
- [**Glow**](Glow.md) — Adds a glow to the incoming image using several blurred passes at reduced resolutions.
- [**HoneyCombTiles**](HoneyCombTiles.md) — Creates a hexagonal tile pattern based on an incoming image.
- [**LightRaysFx**](LightRaysFx.md) — Adds volumetric light rays (god rays) that streak radially from a point through bright areas of the image.
- [**MosiacTiling**](MosiacTiling.md) — Subdivides the incoming image into recursive square tiles, with smaller tiles where the image has more detail.
- [**Pixelate**](Pixelate.md) — Reduces the image to a grid of uniform tiles, each filled with the color at its center.
- [**ScreenCloseUp**](ScreenCloseUp.md) — Puts the incoming image on a virtual LCD screen in a 3D scene that looks as if it is filmed by a real camera, including depth of field.
- [**StarGlowStreaks**](StarGlowStreaks.md) — Renders star-shaped glow streaks from bright areas of the incoming image.
- [**Steps**](Steps.md) — Quantizes the brightness of the input image into a number of steps that are colored with gradients. The steps can be shaded and animated.
- [**VoronoiCells**](VoronoiCells.md) — Creates a Voronoi cell pattern where each cell is filled with the color of the incoming image at its location.

---

*Auto-generated from the operator library.*
