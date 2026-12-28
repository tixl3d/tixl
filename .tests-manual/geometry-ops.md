---
id: geometry-ops
title: Procedural Geometry Ops
scope: geometry
tags: [regression]
added: 2026-09-02
added-in-version: 4.3
prerequisites:
  - An empty project is open.
related-help:
  - ../.help/docs/using/ProceduralGeometry.md
---

Verifies the CPU procedural geometry chain: generating, beveling, transforming and
compiling geometry for rendering.

## Step: Building the basic chain

**Action:**
Add `[CubeGeometry]`, `[GeometryToMesh]` and `[DrawMesh]` and connect them
in that order. Pin the `[DrawMesh]` output.

**Expected:**
- A lit, solid cube renders (not inside-out, no missing faces).
- The wire between the geometry ops is teal-green; the compiled mesh wire is red.

## Step: Beveling

**Action:**
Insert a `[BevelGeometry]` between `[CubeGeometry]` and `[GeometryToMesh]`.

**Expected:**
- All twelve edges and eight corners show smooth rounded bevels.
- No dark notches, spikes or holes at the corners.

## Step: Animating the bevel width

**Action:**
Drag the `Width` parameter continuously between 0 and 0.3.

**Expected:**
- The bevel follows interactively at full frame rate.
- The width stops growing when the automatic clamp kicks in; no self-intersections appear.

## Step: Chamfer and flat shading

**Action:**
Set `Segments` to 1 and `Roundness` to 0, then enable `FlatShading`.

**Expected:**
- The bevel becomes a straight chamfer.
- With `FlatShading` enabled, every face reads as a hard plane (no smooth gradients
  across the bevel strips).

## Step: Round corners

**Action:**
Set `Segments` to 4 and `Roundness` to 1, then enable `RoundCorners`.

**Expected:**
- Corners change from a flat fan into a spherical patch: the edge profile
  continues through the corner in concentric rings.
- No spikes at the corners, even when `Width` is dragged up to the clamp.

## Step: Custom scalar field

**Action:**
Replace the field input of `[DisplaceGeometry]` with a `[CustomScalarField]` and set
its `Code` to `return Sin(p.X * B) * Sin(p.Y * B) * Sin(p.Z * B) * A;` with `A` = 1
and `B` = 8.

**Expected:**
- The mesh shows a regular sine bump pattern; editing `A`/`B` updates it live.
- Entering invalid code logs a warning in the console (with the snippet line
  number) and the last working field keeps rendering.

## Step: Voronoi fracture

**Action:**
Feed the beveled cube into a `[VoronoiFracture]`, its `Points` from a
`[ScatterPointsInVolume]` (Count ~12), then through an `[ExplodeGeometry]`
(Distance ~0.3) into the `[GeometryToMesh]`.

**Expected:**
- The cube breaks into chunks that separate with Distance; each chunk is closed
  (no holes), with smooth beveled outer surfaces and flat cut faces.
- Selecting the `[VoronoiFracture]` shows "watertight" in the output view and
  a dash in every row of the parts table's open-edges column; the volume equals
  the beveled cube's. This holds up to hundreds of seeds.
- Changing the scatter `Seed` produces a different, deterministic fracture.
- Degenerate chunks are dropped: no part has fewer than four points or zero volume, so the old flat triangle chunks are
  gone.
- A chunk at a zero-width hole bridge of the input can stay open at that corner (a non-planar four-edge loop) instead of
  being closed with a folded patch; all other chunks stay closed.
- With many seeds (hundreds) and a large Distance, fully interior fragments
  (all faces cut, no original surface) are present in the exploded cloud — the
  solid's inside is not hollow.
- Shrink the scatter `Size` to a small cluster inside the cube: the large outer
  chunks still have closed cut faces toward the cluster. Disabling
  `FillInterior` reproduces the old dark gaps (expected for that setting, which
  exists for open or non-manifold meshes).

## Step: Toggling interior cells and preserving openings

**Action:**
Use a closed cube extending from -1 to 1 on each axis with seven seed points: the center and one at each of ±0.5 on X, Y and Z.
Feed it into [VoronoiFracture] with **Async** disabled, then toggle **FillInterior** and inspect the output parts.

**Expected:**
- With **FillInterior** enabled, seven fragments are present, including the center cell.
- With **FillInterior** disabled, six fragments remain and the center cell is absent.

**Action:**
Remove the cube's top face and use two seed points at (-0.5, 0, 0) and (0.5, 0, 0).
Toggle **FillInterior** again and inspect the pieces' open edges.

**Expected:**
- Both settings preserve the top openings; enabling **FillInterior** does not seal the input's missing face.

## Step: Fracturing a concave shape

**Action:**
Feed a concave solid into `[VoronoiFracture]` instead of the cube: either
`[StringToCurves]` -> `[ExtrudeCurves]` (text `Xg8`, Depth 0.2) or
`Lib:meshes/ring-bevelled.obj` via `[LoadObjGeometry]`. Scatter 10 to 40 seeds
across it and pin the fracture's output.

**Expected:**
- The geometry output view reports 0 boundary edges and the same volume as the
  input (a plane cuts such a shape in several separate loops, and each has to
  become its own cap).
- No chunk shows a huge flat face spanning the whole model.
- No chunk reaches outside the input's silhouette. In a front view, turning on the
  geometry view's wireframe must show every cut face inside the outline, with no
  triangles bridging the empty space between letters.
- Isolating single chunks with `[FilterGeoPartsByIndex]` shows closed pieces.

## Step: Sweeping the seed orientation

**Action:**
Feed `[VoronoiFracture]` (input: `[StringToCurves]` text `X` -> `[ExtrudeCurves]`)
with 100 seeds from `[RadialCPoints]`, radius 1, and animate the `Axis` with a
`[PerlinNoise]` so the ring of seeds tumbles through the glyph.

**Expected:**
- At most orientations the geometry output view reports 0 boundary edges.
- Known limit: a few orientations put two seeds so close that their cell is a
  hair-thin slab; the cap of such a slab across the concave X shows overlapping
  faces (boundary edges, exact volume). This is the open item noted in the plan,
  not a regression to report.

## Step: Fracturing an open mesh

**Action:**
Point `[LoadObjGeometry]` at `examples:meshes/low-poly-people/female-dancing.obj`
and fracture it.

**Expected:**
- A warning appears in the log naming the number of open and non-manifold edges
  in the input, and it appears once per input change rather than every frame.
- The chunks have holes; this follows from the input, not from the operator.

## Step: Coloring fracture cuts per chunk

**Action:**
Insert a `[SetColorFromList]` between `[VoronoiFracture]` and
`[ExplodeGeometry]`. Feed its `Colors` from a `[ColorsToList]` with three
distinct colors, set `Attribute` to "Part Seed Index" and `Selection` to `IsCut`.

**Expected:**
- Each chunk's cut faces show one palette color (cycling through the list);
  the original beveled surface keeps its material color.
- With `Selection` on `<Auto>`, whole chunks take their palette color. The table of `[VoronoiFracture]` lists
  `IsCut` on the primitives, but no `Selection`.

## Step: Slicing chunks and reading stats

**Action:**
Insert a `[FilterGeoPartsInBox]` after the `[VoronoiFracture]` and shrink its
`Size.Y` to a thin slab through the cluster; then add a `[GetGeometryStats]` on
the fracture output and look at its `Report`.

**Expected:**
- Only chunks whose pivot lies in the slab remain (`KeptCount` shows how many);
  `Mode` = KeepOutside shows the complement. The box has a gizmo when selected.
- The report lists point/face/triangle/part counts, size, bounds, volume,
  boundary edges (0 = watertight) and the evaluation time.

## Step: Geometry output view

**Action:**
Select (or pin) the `[VoronoiFracture]` itself, then the `[BevelGeometry]`.

**Expected:**
- The output window shows a stats view instead of an empty view: a headline
  with face and part counts, then points, triangles, size, bounds, volume, a
  surface line and the attribute list (name, type, domain).
- The surface line reads "watertight" in green for the beveled cube and lists
  boundary edges in the attention color for an open mesh.
- For the fracture, a scrollable parts table lists every chunk with face count,
  open edges (highlighted when non-zero), volume, seed index and pivot.

## Step: GPU chunks

**Action:**
Feed the `[VoronoiFracture]` into a `[GeometryToMeshChunks]`. Connect its `Buffers`
to `Mesh`, `GPoints` to `GPoints` and `ChunkIndices` to `ChunkIndices` of a
`[DrawMeshChunks]`; pin that op. Then insert a `[TransformPoints]`
between `GPoints` and the draw op and raise its `Scale` to ~1.8.

**Expected:**
- Without the transform, the chunk render sits exactly where `[DrawMesh]` shows
  the fractured cube.
- With the scale, the chunks fly apart from the cube center while each chunk
  keeps its shape; the CPU `[ExplodeGeometry]` is no longer needed for this.
- `ChunkCount` equals the number of fracture seeds.
- With a `[SetColorFromList]` upstream, every chunk keeps its color in
  the chunk draw (vertex colors are used, multiplied with the point color).
- Dragging the `[TransformPoints]` scale is as smooth as `[DrawMesh]`; changing
  the seed count re-fits the draw without a visible hitch.
- Changing the `[ScatterPointsInVolume]` Seed (same seed count) redraws every
  chunk as a closed piece; no torn slivers from the previous fracture remain.
- Routing `Points` through `[TransformCPoints]` and `[UploadToGpu]` instead of
  `GPoints` through `[TransformPoints]` gives the same picture for the same
  Scale and Rotation values.

## Step: Placing geometry at points

**Action:**
Scale the beveled cube down with a `[TransformGeometry]` (Scale ~0.15), feed it
into a `[RepeatAtGeoPoints]`, connect `[ScatterPointsInVolume]` (Count 40, Size 2) ->
`[PointsToGeometry]` to its Points, and render the result through `[GeometryToMesh]`.

**Expected:**
- 40 small cubes appear at the scattered positions; the output view shows 40
  parts and "watertight".
- Feeding points with orientation and scale (e.g. `[RadialCPoints]`) rotates and
  scales the copies; `UseOrientation` / `UseScale` off places them axis-aligned
  at unit size.
- `Scale` resizes all copies around their points, also with `UseScale` off.
- Colored input points color the copies when `UseColor` is on.
- With `[StringToCurves]` (text `O`) as Points, the cubes follow the letter's outline: X runs along it.
- With `[CubeGeometry]` as Points and a small `[StringToCurves]` as Geometry, the text is repeated at the 8 corners as
  round, unbroken curves.
- `[SelectGeometry]` (Count -1, Step 2) between `[PointsToGeometry]` and `[RepeatAtGeoPoints]`, followed by a
  `[TransformGeometry]` (Translation Y 1): every second cube moves up.

## Step: Isolating a single chunk

**Action:**
Replace the `[FilterGeoPartsInBox]` with a `[FilterGeoPartsByIndex]` (`Start` 0,
`Count` 1) and step `Start` up with the arrow keys.

**Expected:**
- Exactly one chunk renders at a time and each step shows the next one;
  `PartCount` reports the total number of chunks.
- `Count` 0 shows everything from `Start` on; a negative `Start` counts from the end.

## Step: Bypassing geometry modifiers

**Action:**
Select the `[BevelGeometry]` and toggle its bypass (parameter window button or
the graph shortcut) several times, with the output window showing the fractured
result.

**Expected:**
- Every toggle takes effect on the next frame: bevels vanish and return, and the
  downstream fracture recomputes each time (the chunk count changes).

## Step: Async computation

**Action:**
On a heavy setup (e.g. a fractured OBJ mesh), enable the `Async` parameter on
`[VoronoiFracture]` (and/or `[BevelGeometry]`), then drag upstream parameters.

**Expected:**
- The UI keeps its frame rate while dragging; the geometry snaps to the new
  result shortly after, showing the previous result in between.
- Changing a parameter while a long computation is still running restarts it
  with the new values right away (e.g. lowering the seed count of a slow
  fracture doesn't wait for the slow result first).
- Switching `Async` off returns to immediate (blocking) updates with identical
  results.
- Rendering to a file waits for pending results (no stale frames in the export).

## Step: Centering geometry

**Action:**
Insert a `[CenterGeometry]` after a `[LoadObjGeometry]` with an off-center mesh
and set `Pivot` to (0, -0.5, 0).

**Expected:**
- The mesh moves so its bounding-box bottom center sits on the world origin.
- Pivot (0,0,0) centers the bounding box; other pivots pick the matching
  normalized position inside the box.

## Step: Progress bar

**Action:**
On a heavy async op (e.g. `[VoronoiFracture]` with many seeds on a dense mesh),
change a parameter so the computation takes more than about half a second.

**Expected:**
- After ~0.5s an orange progress bar appears at the bottom edge of the op's
  graph node and fills as the computation proceeds; quick updates show no bar.

## Step: Loading an OBJ file

**Action:**
Replace the `[CubeGeometry]` with a `[LoadObjGeometry]` pointing at
`Lib:meshes/camera-gizmo.obj` and set `Scale` to ~6.

**Expected:**
- The mesh renders with its original smooth/hard shading (normals from the file).
- Editing and re-saving the OBJ file reloads it automatically.
- Downstream geometry ops (bevel, fracture, explode) work on the loaded mesh.

## Step: Transforming before the bevel

**Action:**
Insert a `[TransformGeometry]` between `[CubeGeometry]` and `[BevelGeometry]` and
set its `Scale` to (2, 0.5, 1).

**Expected:**
- The stretched box shows even bevels on all edges (the bevel adapts to the
  transformed shape rather than being stretched with it).

## Step: Triangulation passthrough

**Action:**
Insert a `[TriangulateGeometry]` directly after `[CubeGeometry]`.

**Expected:**
- The rendered result is visually unchanged — triangulating before beveling adds
  no visible seams (flat edges between coplanar triangles produce no bevels).
- Mode is a dropdown with `Delaunay` (default) and `Fan`; on the cube's convex
  quads both give the same two triangles per face, so nothing changes.

## Step: Concave caps triangulated

**Action:**
Connect `[StringToCurves]` (text `O`) -> `[ExtrudeCurves]` (Caps `Polygons`) ->
`[TriangulateGeometry]` -> `[GeometryToMesh]` -> `[DrawMesh]` and look at the
output. Then set Mode of `[TriangulateGeometry]` to `Fan`.

**Expected:**
- With Mode `Delaunay` the caps render filled and flat, including the hole, with
  no dark slivers or faces folded across the outline or the hole.
- With Mode `Fan` the cap folds over itself and shows dark slivers, and the hole
  may be partly covered.
- The Stats of `[TriangulateGeometry]` show one primitive per triangle and the
  IsSide primitive attribute has one value per triangle.

## Step: Text as lines

**Action:**
In a new graph add `[StringToCurves]` (default text "TiXL", font
`Lib:fonts/Inter-Variable.ttf`), connect it to `[CurvesToPoints]`, then
`[DrawLines]`.

**Expected:**
- The word renders as outlines, one closed loop per contour (the i-dot and the
  counter of the letters are separate loops).
- Changing `Text`, `Size`, `Alignment` or `LineSpacing` updates immediately;
  the geometry output view lists one part per glyph with CodePoint/CharIndex
  attributes.
- Picking a different font file in the `Path` asset picker (Font asset type,
  `fonts` subfolder) swaps the outlines.

## Step: Text spacing, position and point orientation

**Action:**
In the text-as-lines graph set `LetterSpacing` to 0.2, then toggle `Alignment`
between Left, Center and Right. Drag the move gizmo of `[StringToCurves]` in the
output. Then insert `[DrawPoints]` or oriented sprites after `[CurvesToPoints]`
(or check the point rotations in the list view of `[CurvesToCPoints]`).

**Expected:**
- The letters spread evenly; with Center and Right the lines stay centered and
  right-aligned. Negative values tighten the text.
- The gizmo moves the whole text block and writes to `Position`.
- Every point's Z axis faces away from the letter's ink: outward on outlines,
  into the hole on the counters of "o", "a" and "e".

## Step: Offsetting outlines

**Action:**
Insert `[OffsetCurves]` between `[StringToCurves]` and `[CurvesToPoints]`. Sweep
`Offset` from -0.03 to 0.05 and switch `Join` between Miter, Round and Bevel.
Then feed the offset curves into `[ExtrudeCurves]` instead.

**Expected:**
- Positive values grow every letter and shrink its holes; negative values thin
  them. Corners of T, X and L stay sharp and closed with Miter, round with Round
  and cut flat with Bevel.
- Lowering `MiterLimit` towards 1 turns the sharpest miters (the tip of A) into
  bevels.
- The filled `[ExtrudeCurves]` result has no gaps at corners.
- Very large negative offsets can fold thin strokes into small loops; this is a
  known limit.

## Step: Text as solid mesh

**Action:**
Replace `[CurvesToPoints]` and the line ops with `[ExtrudeCurves]` ->
`[GeometryToMesh]` -> `[DrawMesh]`. Set `Text` to `TiXL Xg8&@`.

**Expected:**
- With `Depth` 0 the text is a flat fill with correct holes (g, 8, @) and the
  overlapping strokes of the X fill as one solid.
- With `Depth` 0.2 the geometry output view reports 0 boundary and 0
  non-manifold edges and a positive volume; walls are flat shaded.
- `Bevel` 0.01 rounds the edges smoothly; `BevelSegments` 1 gives a chamfer.
  A bevel much larger than the stroke width (e.g. 0.05 on "T") visibly folds the
  outline — this is the documented limit, not a bug.
- With a coarse `Tolerance` (0.03) the round sides of o and 8 still shade
  smoothly while the corners of T and X stay hard; lowering `SmoothAngle` below
  the outline's corner angles makes the round sides facet too.
- `FlatShading` facets every wall and bevel; caps are unaffected.
- `Weight` 0.03 gives a faux bold (sharp corners, counters shrink evenly),
  -0.01 a lighter cut; both stay closed (0 boundary edges). Beyond about 0.05
  thin counters close up, which is expected.
- `EvenOdd` turns the X's overlap into a hole; front/back/side flags remove the
  respective faces.
- `[SetColorFromList]` with the part-index option colors each letter
  differently; the `IsSide` primitive attribute separates walls from caps.

## Step: Set an attribute per letter

**Action:**
Connect [StringToCurves] (text `TiXL`) -> [SetAttribute] (Domain Parts, AttributeName `W`, Code
`return i == 1 ? 1f : 0f;`) -> [TransformGeometry] (Translation Y 0.1, Selection `W`), and look at the Output Window.

**Expected:**
- Only the `i` moves up; the other letters stay.
- In the Table of [SetAttribute]'s output, **Parts** shows a `W` column with 1 for the `i` and 0 elsewhere.
- A typo in Code gives the Code field an error border with the snippet's line and error below it; the last working values stay.

## Step: Color letters from an attribute

**Action:**
Connect [StringToCurves] (text `TiXL`) -> [SetAttribute] (Domain Parts, AttributeName `W`, Code
`return i * 0.25f;`) -> [SetColorFromGradient] (Domain Parts, Attribute `W`, Mapping FromStart, a black-to-white gradient)
-> [CurvesToCPoints] (Sampling Points), and look at the Output Window.

**Expected:**
- The four letters get four grey levels, from black for the `T` to light grey for the `L`.
- Switching Domain to Points and Input Mode to Index gives a ramp along all points; Random gives noise that changes with Seed.
- With an empty or misspelled Attribute the colors stay unchanged and the op shows a warning.
- An upstream [SelectGeometry] (Count -1, Step 2) recolors only every second point.

## Step: Subdivide a cube

**Action:**
Connect [CubeGeometry] -> [SubdivideGeometry] and look at the Output Window, Stats tab.

**Expected:**
- Smoothness 0 with 1 iteration gives 26 points and 24 quads; the volume stays 1 and the cube looks unchanged.
- Smoothness 1 gives a rounded shape (volume about 0.42) that shrinks with more iterations; Boundary edges stays 0 and the shading is smooth. 0.5 lies in between.
- Insert [SelectGeometry] (Domain Points, Count 3) before it and set SmoothnessFromAttribute to `Selection`: only the region around those points rounds off.
- With [StringToCurves] as input the curves pass through unchanged.

## Step: See and limit a face selection

**Action:**
Connect [CubeGeometry] -> [SubdivideGeometry] (Linear) -> [SelectGeometry] (Domain Primitives, Count -1, Step 5)
-> [TransformGeometry] (Translation Y 0.2), select [SelectGeometry] and look at the Output Window.

**Expected:**
- The selected faces are outlined in white with their corners as dots; edges hidden behind the cube are faint.
- Count 2 keeps only two faces from Start; animating Start moves them around the cube.
- On [TransformGeometry], Selection shows `<Auto: Selection>`. Clicking it opens a list just tall enough for `<Auto: Selection>`, `<All>` and the float attributes; `<All>` moves the whole cube.

## Step: Select by index

**Action:**
Connect [CubeGeometry] (Segments 8, 8, 8) -> [SelectGeometry], select it and look at the Output Window. Try the three
modes, each with Scatter 0 and 1.

**Expected:**
- Range: the white dots are the Count points from Start; Step 2 leaves out every second one, and animating Start moves
  them around the cube.
- Percentage: with Scatter 1, raising Percentage adds random points, and the selected ones stay. Seed changes them.
- Pattern: `0-100:2 ^10-20` selects every second point up to 100, without 10 to 20. `0-10 3x` still selects 0 to 10
  and warns about `3x`.
- Adding a second [SelectGeometry] with Combine at Add keeps the first selection.
- With Combine at Within, Mode at Percentage and Percentage at 0.5, the second one keeps exactly half of the points the
  first one selected; Scatter 1 picks them randomly and Invert keeps the other half. Without the first one, it selects
  half of all points.
- After an [ExtrudeFaces] with Mode at Individual, a [SelectGeometry] with Domain Primitives, Combine Within and
  Percentage 0.5 selects half of the moved faces and no walls.

## Step: Select by volume

**Action:**
Connect [CubeGeometry] (Segments 8, 8, 8) -> [SelectGeoByVolume] -> [TransformGeometry] (Translation Y 0.3). Move
[SelectGeoByVolume] to a corner of the cube with the gizmo, then try each Shape, FallOff and Rotation.

**Expected:**
- Only the points inside the volume move, and less towards its surface. With FallOff 0, all of them move equally.
- Plane selects everything below it; Invert selects what is above.

## Step: Set a geometry's color

**Action:**
Connect [CubeGeometry] (Segments 2, 2, 2) -> [ExtrudeFaces] (Mode Individual) -> [SetGeometryColor] (red) -> [GeometryToMesh]
-> [DrawMesh]. Add a second [SetGeometryColor] (blue, Selection `IsSide`), then a [SetColorFromGradient] (Domain Primitives,
Selection `IsSide`) at the end.

**Expected:**
- Only the moved faces are red, with hard borders; the walls stay white.
- The second one makes the walls blue and leaves the caps red. Strength 0.5 gives a lighter blue.
- The gradient shows on the walls, and the caps stay red.
- After a [SelectGeoByVolume] with a FallOff on points, the color fades out softly.
- With [StringToCurves] -> [SetGeometryColor] -> [ExtrudeCurves] or [FillCurves] the letters are colored, and
  [CurvesToPoints] -> [DrawLines] draws colored lines.
- [SetColorFromList] with Domain Points blends its colors across the faces, with Primitives each face is flat.

## Step: Draw a geometry with several materials

**Action:**
Connect [StringToCurves] -> [SetGeometryMaterial] (MaterialIndex 0) -> [ExtrudeCurves] -> [SetGeometryMaterial] (MaterialIndex 1,
Selection `IsSide`) -> [GeometryToScene] -> [DrawScene]. Connect the Reference outputs of a red and a blue [SetMaterial] to
Materials, red on top. Then change the color of the blue one, set the second MaterialIndex to 5, and disconnect both materials.

**Expected:**
- The fronts and backs of the letters are red and the sides blue. Color changes show immediately.
- With index 5, the sides use the default material and [GeometryToScene] warns that material 5 isn't connected.
- The output of [GeometryToScene] lists the materials by their MaterialId.
- After [CombineGeometry] with a [CubeGeometry], the cube uses the default material and the letters keep theirs.
- Without a [SetGeometryMaterial], [GeometryToScene] suggests adding one.

## Step: Mirror a geometry

**Action:**
Connect [CubeGeometry] -> [TransformGeometry] (Translation X 0.5) -> [ExtrudeFaces] -> [MirrorGeometry] -> [GeometryToMesh] ->
[DrawMesh]. Turn on MirrorY and MirrorZ, then only MirrorX again, and turn KeepOriginal off and on. Select [MirrorGeometry] and drag
its gizmo. Then add [SetGeometryColor] (Selection `IsMirrored`) behind it. Set the Scale of [TransformGeometry] to -1, 1, 1 and finally
put a [FlipGeometryNormals] in front of [GeometryToMesh].

**Expected:**
- Both sides are symmetrical and lit from outside. While the plane touches the cube, the Stats show Boundary edges 0.
- Moving the plane away separates the halves; moving it into the cube lets them overlap.
- Only the mirrored side is colored.
- With the negative scale, no faces are missing or inside out.
- [FlipGeometryNormals] turns everything inside out. With a [SelectGeometry] before it, only the selected faces.

## Step: Cut and mirror a model

**Action:**
Load a closed model with [LoadObjGeometry] and connect it to [MirrorGeometry] -> [GeometryToMesh] -> [DrawMesh]. Set Cut to
`KeepPositive`, then `KeepNegative`, and move and rotate the plane with the gizmo. Turn Merge off and on. Then replace the model with
[StringToCurves] -> [ExtrudeCurves], and then swap the two, so the curves are mirrored before they are extruded.

**Expected:**
- The model is symmetrical at any plane, without holes: the Stats show Boundary edges 0. Colors and UVs continue up to the cut.
- With Merge off there is a visible opening only if the halves are apart, and the Stats show Boundary edges along the cut.
- Moving the plane past the model shows a warning that Cut removed everything.
- Letters are cut cleanly, including their holes, in both orders.

## Step: Mirror half an outline

**Action:**
Create an open curve that starts and ends at X 0 and bulges to the right, and connect it to [MirrorGeometry] -> [ExtrudeCurves] ->
[GeometryToMesh] -> [DrawMesh].

**Expected:**
- The result of [MirrorGeometry] is one closed curve without a kink where the handles were horizontal at X 0.
- It extrudes to a solid shape. With Merge off, there are two open curves.

## Step: Combine geometries with different attributes

**Action:**
Connect [CubeGeometry] -> [SetColorFromGradient] (Domain Primitives) and a second [CubeGeometry] next to it to
[CombineGeometry] -> [GeometryToMesh] -> [DrawMesh]. Then add a [SetColorFromGradient] (Domain Points) to the second cube.

**Expected:**
- The second cube is white, not black.
- With the second [SetColorFromGradient], each cube looks as it does on its own: sharp face colors and smooth point colors.

## Step: Randomize geometry

**Action:**
Connect [CubeGeometry] (Segments 8, 8, 8) -> [RandomizeGeometry] -> [GeometryToMesh] -> [DrawMesh]. Try each Domain, then
animate RandomPhase.

**Expected:**
- Points: every point is offset and the surface stays closed. The edges of the cube stay hard, its sides are smooth.
- Primitives: the points move less, because each takes the average of its faces.
- Range 0, 1, 0 only moves points up and down. OffsetMode Add only moves them up.
- Space Point with Range 0, 0, 1 only moves points in or out along the surface normal.
- RandomPhase fades smoothly without pulsing. With Interpolation None the points jump, each at its own time.
- An upstream [SelectGeoByVolume] limits and fades the effect.
- With [StringToCurves] -> [ExtrudeCurves] as input and Domain Parts, whole letters move without changing their shape.
- Attribute `Depth`, Domain Primitives and OffsetMode Add before an [ExtrudeFaces] (Mode Individual, DepthFromAttribute
  `Depth`): every face is extruded by a different amount.
- Attribute `Color`, Domain Primitives, OffsetMode Add and Strength 1: every face gets a random color.

## Step: Set Attributes of other operators

**Action:**
Look at the collapsed group `Set Attributes...` of [VoronoiFracture], [ExtrudeCurves], [FillCurves] and [BevelGeometry].
Connect a [SetColorFromList] after each of them and pick the attribute it sets.

**Expected:**
- The defaults are `SetCut` `IsCut`, `SetSides` `IsSide`, `SetInset` `IsInset`; `SetCap` of [ExtrudeCurves] and
  `SetBevel` are empty. With them, nothing changes compared to before.
- [VoronoiFracture] with `SetCut` at `MyCut` offers `MyCut` instead of `IsCut`. Changing the name also works with Async.
- [ExtrudeCurves] with `SetCap` at `Selection` and `Caps` at Polygons: a following [ExtrudeFaces] continues from the
  front of the letters. With a negative Depth it continues from their back.
- [FillCurves] with Inset 0.02 and `SetInset` at `Selection`: only the ring is selected.
- [BevelGeometry] with `SetBevel` at `IsBevel`: strips and corners are marked, the original faces are not.

## Step: Dropdowns before the first evaluation

**Action:**
Add a [SetAttribute] without connecting it, and look at its parameters.

**Expected:**
- Name shows `Value` right away, not an empty field.

## Step: Read attributes in a snippet

**Action:**
Connect [CubeGeometry] -> [SetAttribute] (Domain Points, AttributeName `W`, Code `return p.Y;`) ->
another [SetAttribute] (AttributeName `Selection`) -> [TransformGeometry] (Translation Y 0.2).

**Expected:**
- Code `return @W > 0;` moves the top four corners.
- Domain Primitives with `return @W > 0.4f;` selects only the top face; Domain Vertices with `return @Normal.Y > 0.5f;` too.
- `return @Nope > 0;` moves nothing and the op warns that the attribute is missing.
- Add a [SetAttribute] (Domain Primitives, AttributeName `FN`, Type Vector3, Code `return Vector3.Normalize(@Normal);`)
  after the cube. Below its Code field a dimmed note says `@Normal averaged from vertices`.
- The second [SetAttribute] (Domain Primitives) with `return @FN.Y > 0.9f;` moves only the top face.
- Snippets can use the parameters `C` and `D` like `A` and `B`. `float C = 1; return C;` still compiles.

## Step: Sample a field into an attribute

**Action:**
Connect [CubeGeometry] -> [SubdivideGeometry] (Smoothness 0, Iterations 3) -> [AttributeFromField] (Domain Points,
SetAttribute `N`, Field from a [NoiseField]) -> [SetColorFromGradient] (Attribute `N`) and look at the Output Window.

**Expected:**
- The cube shows the noise as a gradient; changing the noise changes the colors.
- Without a connected Field the op warns and passes the geometry through.

## Step: Flat text and a depth wave

**Action:**
Connect [StringToCurves] (text `TiXL`) directly to [GeometryToMesh] -> [DrawMesh].

**Expected:**
- The letters render flat and filled, holes included; turning FillCurves off on [GeometryToMesh] hides them and the op
  warns that there is nothing to draw.
- [StringToCurves] -> [FillCurves] -> [GeometryToMesh] looks the same; the Stats of [FillCurves] show polygons, one part
  per letter.
- Insert [SetAttribute] (Domain Parts, AttributeName `Depth`, Code `return 0.5f + 0.5f * Sin(i * 0.8f + A);`) and
  [ExtrudeCurves] (DepthFromAttribute `Depth`) before [GeometryToMesh]: each letter gets its own depth; animating A moves
  the wave. A misspelled DepthFromAttribute warns and extrudes all letters equally.
- With KeepCurves on [ExtrudeCurves], the front caps don't flicker: [GeometryToMesh] doesn't fill the kept curves again.

## Step: Segmented cube and curves through mesh ops

**Action:**
Set Segments of [CubeGeometry] to 2, 1, 3 and look at the Stats. Then connect [ExtrudeCurves] (KeepCurves on) to
[BevelGeometry], [TriangulateGeometry], [SeparateLooseParts] and [VoronoiFracture] in turn.

**Expected:**
- The cube has 24 points and 22 quads, Boundary edges 0 and volume 1; 1, 1, 1 gives the plain cube.
- Each op's output still contains the letter outlines as curves (Stats, Table Primitives), after all parts.
- After [TriangulateGeometry], the IsSide primitive attribute has one value per triangle.

## Step: Adaptive subdivision

**Action:**
Connect [CubeGeometry] -> [SelectGeometry] (Domain Primitives, Start 4) -> [SubdivideGeometry]
(Smoothness 0, Iterations 3, LevelAttribute `Selection`) and look at the Output Window, Stats tab.

**Expected:**
- Only the top face is refined: 69 polygons (64 + 5), Boundary edges 0, volume 1.
- Smoothness 1 rounds the top while the border to the other faces stays closed (Boundary edges 0).
- With [GeometryToMesh] -> [DrawMesh] after it, the cube's edges stay hard (SmoothAngle 60); SmoothAngle 180 blends
  the shading across them.
- A [SetAttribute] (Domain Primitives, AttributeName `Selection`, Code `return i == 4 ? 0.5f : 0f;`) in its place with Iterations 4 refines the top face twice (21 polygons).
- With LevelAttribute empty, a [CubeGeometry] of Size 4, 1, 1 and MaxEdgeLength 0.6 gives far fewer faces than
  without MaxEdgeLength, with the long sides refined more than the ends.

## Step: Merge overlapping curves

**Action:**
Connect [StringToCurves] (text `TiXL`) -> [MergeCurves] -> [ExtrudeCurves] and look at the Stats of each.

**Expected:**
- Without overlaps, [MergeCurves] keeps 5 curves in 4 parts; the dot of the `i` stays in the `i`'s part.
- With [SubdivideCurves] in front of [MergeCurves], `RemoveStraightPoints` leaves points only at corners and along
  round shapes; turning it off brings back the points on straight edges. The outline looks the same.
- With LetterSpacing -0.2 on [StringToCurves], the letters merge into one outline in one part, and the extrusion is
  closed (Boundary edges 0) without walls inside the overlaps.
- Xor turns overlaps into holes; Intersect keeps only the overlapping areas.
- A [CubeGeometry] as input passes through with the warning that there are no closed curves.

## Step: Extrude with polygon caps

**Action:**
Connect two overlapping `[NGonCurve]` through `[CombineGeometry]` -> `[ExtrudeCurves]`, set `Caps` to `Polygons` and look
at its Stats. Then switch `Front`, `Back` and `Sides` off one at a time and set `Depth` to 0 and to -0.2.

**Expected:**
- 2 cap polygons plus one quad per outline segment; no triangles. With `Caps` at `Triangles` the Volume is the same.
- Boundary edges 0, non-manifold edges 0, and Volume = outline area × Depth.
- The solid runs from the curves at Z 0 to +Depth, towards the viewer in the default camera; with -0.2 it runs from
  -0.2 to 0.
- `Front`, `Back` and `Sides` off remove the respective faces; `Depth` 0 gives the flat front caps only.
- `Lattice` above 0 has no effect with polygon caps and warns.

## Step: Polygon caps with holes, bevel and segments

**Action:**
Connect [StringToCurves] (text `B8@%`) -> [ExtrudeCurves] (Caps `Polygons`) -> [GeometryToMesh] -> [DrawMesh]. Set
Bevel to 0.004 with BevelSegments 3, then Segments to 4, then Distribution to 0.5 / 0.2. Then turn EvenOdd on.

**Expected:**
- The holes are open and the island of `@` is filled. Boundary edges stay 0 after every change, and `Volume` doesn't
  change with Segments and Distribution.
- Each hole has one slit on the front and back cap; its edges carry the `IsBridge` edge attribute. Slits cross neither
  outlines nor each other.
- With Distribution at 0.5 / 0.5 the wall rings are evenly spaced between the bevels; with 0.5 / 0.2 they move towards
  the back.
- [BevelGeometry] after it bevels whole edges instead of triangle edges.
- [VoronoiFracture] after it resolves the slits into real holes before clipping, so cells at a hole don't inherit them.

## Step: Extrude slices at their height

**Action:**
Connect [CubeGeometry] -> [SliceGeometryToCurves] (Slice Count 3) -> [ExtrudeCurves] (Depth 0.05).

**Expected:**
- Three slabs, each starting at the height of its slice. The table lists the vertex attribute `TexCoord`.

## Step: Extrude faces

**Action:**
Connect [CubeGeometry] (Segments 2, 2, 2) -> [ExtrudeFaces] (Depth 0.5) -> [GeometryToMesh] -> [DrawMesh] and pin the
output. Look at the Stats while changing the parameters.

**Expected:**
- The cube becomes a 3D cross: each side forms one arm with walls only around it, and its caps keep the 2x2 grid.
- `Mode` at `Individual` gives every quad its own arm.
- The arms connect to one closed surface: Boundary edges is 0. With `StartCap` on, every arm is a closed solid of its
  own. With `EndCap` off the tips are open.
- At `Depth` 0 it looks like the cube, but the numbers of points and polygons are the same as with a depth. A
  negative `Depth` pushes the sides in.
- Back at `KeepTogether`, `NormalThreshold` 90 keeps the whole cube together, so it grows evenly and has no arms.
- [StringToCurves] (text `B8@`) -> [ExtrudeCurves] -> [ExtrudeFaces]: Boundary and non-manifold edges are 0 with both
  `Caps` types, and the holes stay open.

## Step: Extrude selected faces

**Action:**
Connect [CubeGeometry] -> [SelectGeometry] (Domain Primitives) -> [ExtrudeFaces] -> [GeometryToMesh] ->
[DrawMesh]. Turn `StartCap` on and off again, then set Selection to `<All>`.

**Expected:**
- Only one side of the cube is extruded; the others stay as they are.
- The result is one closed surface with 0 boundary edges. With `StartCap` on, the arm is a solid of its own and
  the rest of the cube has 4 boundary edges.
- `<All>` extrudes every side. An unknown name extrudes none and warns.

## Step: Continue from extruded faces

**Action:**
Connect [QuadGeometry] (Segments 5, 5) -> [SelectGeometry] (Domain Points, Count 4, Scatter 1) -> [ExtrudeFaces]
(Inset 0.03) and select the [ExtrudeFaces]. Then add a second [ExtrudeFaces] after it.

**Expected:**
- All faces around the selected points are extruded, and the whole moved faces are highlighted; the walls are not.
- The second [ExtrudeFaces] extrudes the moved faces further and leaves the walls alone.
- Open the collapsed group `Set Attributes...` of the first one: `SetCap` is `Selection` and `SetSides` is `IsSide`. With
  `SetSides` at `Selection` and `SetCap` empty, only its walls are highlighted, and the second one extrudes those.
- Without [SelectGeometry], the moved faces are highlighted too. With `SetCap` empty nothing is.
- With `SetSides` at `Walls1` and `Walls2`, the Selection of a following [SetColorFromGradient] offers both, one per extrusion.

## Step: Extrude a mix of curves and polygons

**Action:**
Connect [CubeGeometry] and [StringToCurves] (text `B8`) to [CombineGeometry] -> [ExtrudeCurves] -> [GeometryToMesh] ->
[DrawMesh] and look at the Stats of [ExtrudeCurves]. Turn `KeepCurves` on and off again, then replace [ExtrudeCurves]
with [ExtrudeFaces] and with [FillCurves].

**Expected:**
- [ExtrudeCurves] shows the cube and the solid letters, with one part each and 0 boundary edges. `KeepCurves` adds the
  outlines of the letters.
- [ExtrudeFaces] extrudes the cube; the letters stay curves, and [GeometryToMesh] fills them flat.
- [FillCurves] shows the cube and flat letters.
- With only the cube connected, the cube is unchanged, and [ExtrudeCurves] and [FillCurves] warn that there is nothing
  for them to do.

## Step: Shape extruded faces

**Action:**
Set `Segments` of [ExtrudeFaces] to 12, `TwistAngle` to 90 and `Scale` to 0. Then reset both and drag
`Distribution`.

**Expected:**
- The arms twist around their centers and end in a point. Boundary edges stay 0.
- `Distribution` moves the rings towards one end; the overall shape stays the same.

## Step: Inset faces

**Action:**
Connect [CubeGeometry] (Size 2, 1, 1) -> [ExtrudeFaces] (Depth 0) -> [GeometryToMesh] -> [DrawMesh]. Set `Scale` to 0.6, then
back to 1 and `Inset` to 0.1. Then set `Depth` to 0.3 and `Inset` to 5. Finally set `Inset` to 0.2, `Segments` to 12 and
draw a rounded `Profile` curve from 1 to 0.

**Expected:**
- `Scale` makes the border of the long sides wider at their short ends. With `Inset` it has the same width all around, and
  also on the square sides.
- With `Inset` 5 the long sides end in a ridge like a roof, and the square sides in a point.
- The curve rounds the sides like a bevel; with `Scale` 1 and `Inset` 0 it has no effect.
- A flat curve at 1 disables `Inset` and `Scale`, and the operator warns about it.
- Boundary edges stay 0, also with more segments on the [CubeGeometry].

## Step: Attributes of extruded faces

**Action:**
Insert [SetAttribute] (Domain Primitives, AttributeName `Rnd`, code `return MathUtils.Hash01(i);`) before
[ExtrudeFaces], set `Mode` to `Individual` and pick `Rnd` as `DepthFromAttribute`. Set `SetPosition` to `Pos` and add
[TransformGeometry] with Selection `Pos` after it.

**Expected:**
- Every arm has its own depth. An unknown DepthFromAttribute warns and uses the full Depth.
- The table lists `Pos` for points, from 0 at the original faces to 1 at the end. Moving [TransformGeometry] bends the
  arms: the original faces stay, the ends move fully.

## Step: Obsolete Extrude

**Action:**
Open a project from before v4.5 that uses [Extrude].

**Expected:**
- It looks as before and still extrudes towards -Z. The description of [Extrude] points to [ExtrudeCurves].

## Step: Weld duplicated points

**Action:**
Load an .obj whose positions are listed once per face, e.g. one exported by [WriteObj] after [GeometryToMesh], with
[LoadObjGeometry] -> [MergeVertices] (Tolerance 0.0001), and look at the Stats of each.

**Expected:**
- [LoadObjGeometry] has one point per `v` line and many more vertices; its Boundary edges show that no faces share
  edges.
- After [MergeVertices], Points drops to the number of unique positions, Vertices stays the same, and Boundary edges
  shrink because the faces now share edges through the welded points. The status reports how many points were merged.
- With the output of [FillCurves] as input, the status says no points to merge: the fill already shares its points.
- A Tolerance larger than the spacing of the mesh collapses thin faces; 0 merges only exactly coincident points.
- With multiple parts the vertices are welded within each part only: `[VoronoiFracture]` -> `[MergeVertices]` keeps the
  part count and does not raise Non-manifold edges, because the chunks share the coincident positions along their cut
  boundaries but not their points. Turning Keep Parts Separate off welds those shared positions too, dropping the point
  count and raising Non-manifold edges at the fused boundaries.

## Step: Merge duplicate mesh vertices

**Action:**
Connect [StringToCurves] (text `TiXL`) -> [FillCurves] -> [GeometryToMesh] -> [WriteObj], export once with Merge
Duplicate Vertices off and once with it on, and count the `v` lines of both files.

**Expected:**
- With the option off, the export has one vertex per face corner, several times the Points count of [FillCurves].
- With it on, the exported vertex count equals the Points count of [FillCurves]; the faces, UVs and normals are
  unchanged and the render looks the same.
- Corners whose position, normal, UVs or color differ, e.g. at a UV seam, stay separate vertices.
- `[VoronoiFracture]` -> `[GeometryToMesh]` -> `[WriteObj]` writes one `o part_NNN` and `g part_NNN` per chunk and one
  position per unique corner position *within* that chunk. Blender imports the chunks as separate objects; they are
  welded inside each object and no position is shared between objects, so joining and separating by loose parts
  reproduces the same chunks.

## Step: Lattice caps

**Action:**
Connect [StringToCurves] (text `TiXL`) -> [ExtrudeCurves] (Lattice 0.05) -> [SubdivideGeometry] (Smoothness 1,
Iterations 2) -> [GeometryToMesh] -> [DrawMesh], and compare with Lattice 0.

**Expected:**
- With Lattice, the front and back caps are a grid of squares with small pieces along the outline; without it, long
  thin triangles span the letters. The subdivided result shows no streaks across the caps.
- The Stats of [ExtrudeCurves] and [SubdivideGeometry] show Boundary edges 0; the volume of [ExtrudeCurves] is the
  same with and without Lattice.
- With a Bevel, or a Lattice so small that it needs more than 40000 cells, the op warns and builds the plain caps.
- [FillCurves] with Lattice gives the same grid as a flat surface.

## Step: Inset the filled outline

**Action:**
Connect [StringToCurves] (text `TiXL\naeBC`) -> [SubdivideCurves] (MaxEdgeLength 0.05) -> [FillCurves] (Inset 0.02)
-> [GeometryToMesh] -> [DrawMesh] and look at the Stats of [FillCurves].

**Expected:**
- A ring of quads runs along every outline, with the fill inside it; the outer bounds and the silhouette don't change.
- The Stats show no non-manifold edges; boundary edges are the outline edges, plus a few where a tiny counter collapses.
- Set Lattice 0.05: the cap inside the ring becomes a grid, but the ring stays one quad per outline edge: the cap's
  border cells snap to the nearest inset point instead of adding points on the ring. No non-manifold edges appear.
  Without the ring, the letters show long triangles from the outline.
- Set Inset 0.5 on letters with a thin stem: the op warns that the inset was limited, and the rings stop before
  opposite outlines overlap.
- Weight still offsets the whole letter first; the ring is built inside the offset outline.
- Add [SetColorFromList] (Attribute `IsInset`, Colors white and blue): the ring faces become blue and the cap
  stays white; with Inset 0 every face stays white.
- With Lazenby Computer Liquid and text `Cc`, both letters get a complete inset ring: hairline edges in the outlines
  are welded before insetting.

## Step: Constrained Delaunay caps

**Action:**
Connect [StringToCurves] (text `aeBC`) -> [SubdivideCurves] (MaxEdgeLength 0.05) -> [FillCurves] -> [GeometryToMesh]
-> [DrawMesh]. Toggle ConstrainedDelaunay and compare, also with Inset and Lattice on.

**Expected:**
- With ConstrainedDelaunay on, the caps show fewer and less extreme long thin triangles than the default fill; holes
  stay open and the Stats keep the same area.
- Turning it off restores the default fill. With Lattice and ConstrainedDelaunay on, the cap keeps the lattice's point
  density but is triangulated into better-shaped triangles instead of quads; with Lattice alone it stays a grid of
  quads. With Inset the cap still meets the ring without gaps or non-manifold edges. Where the inset rings cross, the
  op warns and falls back to the regular cap (the lattice grid if it is on, otherwise the default fill).
- On very thin stems some slivers can remain because the outline points are fixed; the op does not warn.

## Step: Polygon edges as lines

**Action:**
Connect [CubeGeometry] -> [CurvesToPoints] -> [DrawLines] and set PolygonEdges.

**Expected:**
- None draws nothing (no curves), All and Sharp draw the 12 cube edges.
- After [SubdivideGeometry] (Smoothness 0, Iterations 2), All draws the whole grid, Sharp still only the cube's edges.
- On [ExtrudeCurves] of a text, Sharp outlines the letters on both caps and the corners of the walls, without lines
  across the caps, also with Lattice.

## Step: Filter by a selection

**Action:**
Connect [CubeGeometry] -> [SelectGeometry] -> [FilterGeometry] and look at the Stats of [FilterGeometry].

**Expected:**
- [SelectGeometry] Domain Points, Count 2: 2 points and no primitives remain (loose points).
- Domain Primitives, Start 4, Count 1: the top face with its 4 points remains; Invert keeps the other 5 faces.
- A misspelled Attribute warns and passes the geometry through.

## Step: Attributes from another domain

**Action:**
Connect [CubeGeometry] -> [SetAttribute] (Domain Points, AttributeName `Wave`, Type Float, Code `return i;`) ->
[SetColorFromGradient] (Domain Primitives, Attribute `Wave`, Mapping FromStart, Range 8). Then replace [SetColorFromGradient] with
[SetColorFromList] (Attribute `Wave`) and with [FilterGeometry] (Domain Primitives, Attribute `Wave`,
Threshold 6.5).

**Expected:**
- [SetColorFromGradient] gives every face one flat color and shows the tip `Wave averaged from points`. With Domain Auto it
  colors the points and shows no tip.
- [SetColorFromList] lists `Wave` in its dropdown and colors all faces; an unknown attribute name warns.
- [FilterGeometry] keeps the 3 faces around the last point, although no face has all its points above the threshold.

## Step: Quad geometry

**Action:**
Connect [QuadGeometry] (Segments 4, 2) -> [GeometryToMesh] -> [DrawMesh] with a texture that has a clear orientation,
next to a [QuadMesh] with the same texture.

**Expected:**
- Rotation -90, 0, 0 turns it into a floor that is lit from above, 0, 90, 0 into a wall that faces +X, and 0, 180, 0
  shows the back. The lighting follows while Rotation is animated, and the pivot point stays at Center.
- The Stats show 15 points and 8 polygons, and the surface isn't watertight.
- Both quads show the texture the same way round and are lit from the same side.
- Pivot 0.5, 0.5 moves the bottom left corner to the origin; Center moves the whole quad.

## Step: Selection limits an op

**Action:**
Connect [CubeGeometry] -> [SubdivideGeometry] (Smoothness 0, Iterations 3) -> [SetAttribute] (Domain Points,
AttributeName `Selection`, Code `return p.X * 2;`) -> [DisplaceGeometry] with a [NoiseField]. Then replace [DisplaceGeometry] with [ColorFromField].
For parts, connect [StringToCurves] -> [SelectGeometry] (Domain Parts, Count -1, Step 2) -> [ExplodeGeometry].

**Expected:**
- `Selection` shows `<Auto: Selection>`. Only the right half is displaced, fading out towards the middle.
- [ColorFromField] fades the color in the same way and keeps an upstream [SetColorFromGradient]'s colors elsewhere.
- Every second letter moves away. `<All>` moves all of them, and an unknown name moves none and warns.

## Step: Extrude only selected letters

**Action:**
Connect [StringToCurves] (text `BOX`) -> [SelectGeometry] (Domain Parts, Count -1, Step 2) -> [ExtrudeCurves] ->
[GeometryToMesh] -> [DrawMesh]. Then set Selection to `<All>`. Repeat with Caps at `Polygons`.

**Expected:**
- `B` and `X` are solid with their holes, `O` stays flat.
- The table of [ExtrudeCurves] has three parts; the second contains only curves.
- `<All>` extrudes every letter. An unknown name extrudes none and warns.

## Step: Bevel only selected edges

**Action:**
Connect [CubeGeometry] -> [SelectGeometry] (Domain Primitives) -> [BevelGeometry] (Segments 4) ->
[GeometryToMesh] -> [DrawMesh]. Then turn FlatShading off, and set Selection to `<All>`. Then put
[VoronoiFracture] in place of [SelectGeometry] and set Selection to `IsCut`.

**Expected:**
- Only the four edges around one face are rounded; the edges leading away from it are shorter but stay sharp.
- Without FlatShading, the untouched faces stay flat without gradients.
- `<All>` rounds every edge. An unknown name bevels nothing and warns.
- After the fracture, the original cube edges stay sharp, and the Stats show Boundary edges 0.

## Step: Round the outline of separate quads

**Action:**
Connect [CubeGeometry] -> [ExtrudeFaces] (Mode `Individual`, Inset 0.1) -> [FilterGeometry] (Attribute `Selection`) ->
[BevelGeometry] (Segments 4, Selection `<All>`) and turn BevelCorners on. Raise Width far beyond the size of the quads.
Then append [ExtrudeFaces] with StartCap on. Then connect [CubeGeometry] directly to [BevelGeometry].

**Expected:**
- The quads keep their size and get round corners; with BevelCorners off, they shrink and stay sharp.
- With a large Width, the arcs meet in the middle of the shorter edges and never cross.
- The extruded tiles have round sides, and the Stats show Boundary edges 0.
- BevelCorners has no effect on the closed cube.

## Step: Attributes survive rebuilding ops

**Action:**
Connect [NGonCurve] -> [SelectGeometry] (SetAttribute `MyValue`, Domain Points, Count 3) -> [MergeCurves] and open
the geometry table view of [MergeCurves]. Then put [SelectGeometry] in front of [ExtrudeCurves] (Caps `Polygons`), [SliceGeometryToCurves],
[BevelGeometry] and [VoronoiFracture] (on a [CubeGeometry] for the polygon ops) and compare their tables.

**Expected:**
- [MergeCurves] keeps `MyValue` on the points: 1 on the selected corners, 0 on the others. Where two overlapping
  shapes cross, the new point blends both curves' values.
- [ExtrudeCurves] has `MyValue` on the front and back ring points; every cap and wall face keeps the curve's primitive
  attributes.
- [SliceGeometryToCurves] interpolates point and vertex attributes onto the cut points, and each curve keeps the
  primitive attributes of the face it starts on.
- [BevelGeometry]: all points around a beveled corner carry that corner's value; inset faces keep their face's
  primitive attributes.
- [VoronoiFracture]: surface points interpolate the source values, surface faces keep their primitive attributes, and
  cut faces and points inside the solid are 0.
