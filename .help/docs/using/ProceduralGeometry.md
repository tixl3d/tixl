# Procedural Geometry

TiXL can build and modify meshes on the CPU before turning them into GPU buffers for rendering: bevel a box, extrude text into solid 3D letters, displace a surface with noise, or shatter an object into chunks. This page introduces the geometry operator family and the chains you'll use most.

> [!NOTE]
> Procedural geometry is **experimental and a work in progress**. Operators, parameters and wire types may still change between releases, and some combinations are slow or not yet handled. If something breaks or feels awkward, please [report it](../getting-started/ReportBugs.md).

## CPU geometry vs. render meshes

Most mesh operators in TiXL work on **MeshBuffers** — packed GPU vertex and index buffers that are fast to draw but hard to restructure. The geometry operators work on CPU-side data instead:

- **Geometry** — points, and **primitives** that connect them through **vertices**: polygons with any number of corners, and cubic-bezier curves, open or closed (for example the glyphs of a text). Both kinds flow through the same connection, so selections and transforms work on either. Operators for one kind, such as [ExtrudeCurves] or [ExtrudeFaces], leave the other as it is. Quads stay quads, which is what makes modeling operations like beveling possible. Geometry can be split into **parts** (one per glyph, fracture chunk or copy), each with its own pivot. Attributes live on points, vertices, primitives, edges or parts, the terms Houdini uses.
- **Fields** — functions that return a value for any position in space, such as noise or the distance to a set of points. They don't hold data; operators like [DisplaceGeometry] sample them where they need them.

You can tell them apart by wire color: geometry and curves are teal-green, fields are a lighter yellow-green, and GPU mesh buffers stay red.

Geometry becomes renderable through [GeometryToMesh], which triangulates the faces and packs them for the GPU. Everything after it is a regular mesh.

## The basic chain

```
[CubeGeometry] -> [BevelGeometry] -> [GeometryToMesh] -> [DrawMesh]
```

- [CubeGeometry] generates a box with hard edges and per-face UVs. **Size** sets its dimensions.
- [QuadGeometry] generates a flat rectangle instead, e.g. for a sheet to displace. **Segments** splits it into a grid, and **Rotation** turns it; -90 around X makes a floor.
- [BevelGeometry] rounds all edges — see below.
- [GeometryToMesh] compiles the result for rendering. Connect its output to any operator that accepts a mesh, such as [DrawMesh] or [TransformMesh].

[GeometryToMesh] only re-uploads when its input changes, so a static geometry chain costs nothing per frame.

## Beveling

By default, [BevelGeometry] replaces every edge with a profile strip and every corner with a patch:

- **Width** — the size of the bevel in world units. It is limited to a share of the shortest edge so opposite bevels cannot cross; very large values stop growing at some point.
- **Segments** — how many faces make up each rounded edge. `1` gives a chamfer, higher values a smoother curve.
- **Roundness** — blends between a straight chamfer profile (`0`) and a circular arc (`1`).
- **RoundCorners** — builds rounded patches at the corners instead of flat fans. Needs more than one segment.
- **FlatShading** — by default bevels are smoothly shaded so the strips blend into the flat faces. Enable it for hard, faceted shading where every segment reads as its own plane.
- **BevelCorners** — for open surfaces such as separate quads: borders stay in place and their corners are rounded, so a quad becomes a rounded tile that [ExtrudeFaces] can turn into a solid.
- **Selection** — limits the bevel to some edges: those with both end points selected, or all edges of selected faces. For example, `IsCut` after a [VoronoiFracture] bevels only the edges of the cuts.

Animating **Width** is cheap on simple shapes — the geometry rebuilds in real time.

## Transforming and inspecting

- [MirrorGeometry] makes geometry symmetrical: model one half with its open side on the mirror plane, and the other half follows and grows together with it. For a model that is already complete, **Cut** removes one side first. Open curves that end on the plane are joined, so half an outline is enough for [ExtrudeCurves].
- [CutGeometry] cuts geometry with a plane and removes one side. **FillCut** closes the opening, so a solid stays closed and can be beveled or cut again. The new faces are marked with `IsCut`, so [SetGeometryColor] or [SetGeometryMaterial] can give the inside another look. Openings can only be filled where the surface has no gaps.
- [BooleanGeometry] combines solids: **Union** joins them, **Subtract** cuts the other geometries out of the first, and **Intersect** keeps what they share. All of them need closed surfaces; [GetGeometryStats] tells whether a shape is watertight. To color the inside of a cut, set the **Selection** of [SetGeometryColor] or [SetGeometryMaterial] to `IsCut`. Detailed shapes take a while, so turn on **Async** or avoid changing them every frame.
- [SolidifyGeometry] merges overlapping parts, such as cubes placed into each other, into one surface with nothing inside. Use it before [BevelGeometry] to also bevel the edges where the parts meet.
- [FlipGeometryNormals] turns faces around, e.g. for imported models that show up inside out.
- [TransformGeometry] scales, rotates and translates geometry while it is still in CPU form. Use it before a bevel: beveling happens after the transform and adapts to stretched shapes.
- [CenterGeometry] moves geometry so a pivot inside its bounding box lands on the origin. Pivot `(0,-0.5,0)` puts the bottom on the ground plane — useful for imported files that aren't centered.
- [TriangulateGeometry] converts all faces into triangles, by default with a constrained Delaunay triangulation that keeps concave faces intact (Mode: Delaunay), or with a cheaper fan that folds over them (Mode: Fan). Rendering does this automatically, so you only need it when a later operation expects triangles.
- [GetGeometryStats] reports counts, bounds, volume and whether the shape is watertight. The output window renders geometry and curve outputs directly, and its **Stats** view shows these numbers.

## Importing geometry

[LoadObjGeometry] loads a Wavefront `.obj` file as geometry. Quads and other N-gons are kept, so imported models can be beveled. OBJ objects and groups become parts, and the file reloads automatically when it changes on disk. For glTF files and character animation, use [LoadGltfScene] instead — see [Character animation](CharacterAnimation.md).

## Deforming and coloring with fields

Fields describe a value that varies through space. Build one, optionally reshape it, then let an operator sample it:

```
[NoiseField] -> [RemapFieldValues] -> [DisplaceGeometry]
                     ^
             [GainAndBiasCurve]
```

- [NoiseField] — 3D noise with **Frequency**, **Octaves** and **Amplitude**. Animate **Offset** to make it flow.
- [DistanceToPointsField] — the distance to the closest point of a point list.
- [CustomScalarField] — write the field as a short C# expression using the position `p` and the parameters `A`–`D`. Compile errors appear in the log, and the last working version stays active while you type.
- [RemapFieldValues] with a [GainAndBiasCurve] shapes the values, the same way GainAndBias parameters do in the GPU operators.

[DisplaceGeometry] moves each point along its normal by the field value times **Amount**. Displacement needs enough points to show detail — a plain cube only has eight corners, so subdivide or bevel first.

[ColorFromField] writes a color attribute from a field. Both can be limited with a selection, see [Attributes and domains](#attributes-and-domains). [DrawMesh] multiplies it with the material color.

## Attributes and domains

An **attribute** is a named value stored for every element of one **domain**: points, vertices, primitives, edges or parts. The same name can exist on several domains at once, and each is a separate attribute.

**Finding them.** Select a geometry operator and look at the control at the top left of the output window. Green dots next to a domain mean it carries custom attributes, one dot each, up to three. Hover the domain to list all of its attributes with their types, or click it to open the table, where custom attributes are the first columns, with green headers. Normals, texture coordinates, curve handles, orientation and scale count as standard attributes and get no dot.

**Using them on another domain.** Operators find an attribute by its name, wherever it is stored. One on the operator's own domain always wins; otherwise the value is converted. Vertices make this possible: each vertex belongs to one point and one primitive, and each primitive to at most one part.

- **Values are averaged.** A primitive gets the mean of its points, a point the mean of the primitives around it, and everything in a part gets the part's value. Integers take the first value instead, since they are often ids. This applies to `@Name` in snippets, [SetColorFromGradient] and [SetColorFromList].
- **Selections take the largest value.** Selecting one point also selects every primitive that uses it. This applies to all Selection inputs, [FilterGeometry], and attributes that scale an effect, such as in [SubdivideGeometry] and [ExtrudeCurves].

[SetColorFromGradient], [SetColorFromList] and [FilterGeometry] show a tip when they converted the attribute. These operators can't convert edge attributes, and points without any primitive get 0.

For rendering, [GeometryToMesh] reads `Color` from vertices, points, primitives or parts; the first of these that has it wins.

**Selecting elements.** A selection is a float attribute, by default called `Selection`, with a weight from 0 to 1 per element:

- [SelectGeoByVolume] selects what is inside a sphere or box, or on one side of a plane. **FallOff** fades it out.
- [SelectGeometry] selects a range, a percentage or a text pattern such as `0-10:2 15`. **Scatter** makes it random.
- [SetAttribute] with **AttributeName** at `Selection` selects with code, e.g. `return p.Y > A;`.
- [AttributeFromField] with **SetAttribute** at `Selection` selects with a field, e.g. noise.

The first two can select points, vertices, primitives, parts or edges (**Domain**). [BevelGeometry] bevels exactly the selected edges. Other operators affect the points of selected edges, or the faces next to them.

**Picking elements by hand.** Select a [SelectGeometry] and look at it in the output window. Choose points, vertices, edges, primitives or parts at the top left of the view, then click elements in the table of the sidebar. With the camera control *Left Mouse Selects*, you can also click them in the 3D view. Ctrl+click adds or removes one, and undo works as usual. The picked elements are written to **Pattern** by their index. If an earlier operator adds or removes elements, the indices shift, so pick after the shape is settled.

The first two can also add to, remove from or intersect an earlier selection (**Combine**). [SelectGeometry] can also pick **Within** it: after an [ExtrudeFaces], a **Percentage** of 0.5 then keeps exactly half of the moved faces selected.

**Changing a selection.** [GrowSelection] adds rows of neighbors, or removes them from the border with negative **Steps**. [ConvertSelection] turns selected points, edges, faces or parts into another kind. **Include** decides what counts: everything `Touching` the selection, only what is `FullyInside`, or the `Border`. For example, a [ConvertSelection] with **Domain** at Edges and **Include** at Border, followed by a [BevelGeometry], bevels only the outline of the selected faces.

**Selecting what an operator created.** Operators that add faces mark them with an attribute, which you can pick as the **Selection** of a later operator. The names are in their collapsed group **Set Attributes**: walls, also those of [SweepCurves] and [RevolveCurves], are `IsSide`, cuts of a [VoronoiFracture] `IsCut`, and the ring of a [FillCurves] inset `IsInset`. For the caps of these operators and the bevels of [BevelGeometry], enter a name first. Enter `Selection` to select the faces right away, or names like `Walls1` and `Walls2` to tell several operators apart.

**Randomizing.** [RandomizeGeometry] adds random offsets to the points or to any other **Attribute**. **Domain** decides what gets its own random value: with Parts, every letter or fracture piece moves as a whole. **Range** limits the offsets to some axes. A new attribute name creates a random value per element, e.g. `Depth` for the **DepthFromAttribute** of [ExtrudeFaces].

**Coloring.** Select something and add [SetGeometryColor]: selected faces are colored up to their borders, selected points blend into their surroundings, and everything else keeps its color. [SetColorFromGradient] maps an attribute to a gradient, and [SetColorFromList] picks colors from a palette, e.g. one per letter.

**Several materials.** To make some faces steel and others plastic, add one [SetGeometryMaterial] per material, each with its own **MaterialIndex** and **Selection**. Then connect the geometry to [GeometryToScene] instead of [GeometryToMesh], connect the **Reference** outputs of your [SetMaterial] operators to its **Materials**, and draw the result with [DrawScene]. The topmost material has index 0. Faces without an index use the material of the context. Extruded walls, bevels and copies keep the material of their face, and with [CombineGeometry] each object keeps its own.

**Limiting an operator to a selection.** Operators with a **Selection** input use an upstream `Selection` by default, shown as `<Auto: Selection>`. Without one they show `<Auto>` and affect everything. Pick another float attribute to use that instead, for example `IsCut` for the cut faces of a [VoronoiFracture], or `<All>` to ignore any selection. Weights between 0 and 1 fade the effect where that makes sense; [SetColorFromList] colors an element, [ExtrudeCurves] extrudes a curve, and [ExtrudeFaces] a face, from 0.5 on. [BevelGeometry] does the same with edges.

Curves that aren't extruded stay curves, and [GeometryToMesh] fills unselected letters flat. To extrude whole letters including their holes, set the Domain of the selection to Parts. If the selection should only bend the extruded letters later, set Selection to `<All>` on the extrude operator.

**Converting one permanently.** Use [SetAttribute]: set **Domain** to where the values should go, **AttributeName** to the attribute, **Type** to its type, and **Code** to a copy of it. For example, this turns a point attribute `Wave` into one value per primitive:

```
Domain: Primitives    AttributeName: Wave    Type: Float    Code: return @Wave;
```

The original stays on its domain. If the target domain already has an attribute of that name, `@Wave` reads that one, so pick a new name to convert again.

## Text and curves

The curve operators turn fonts into 3D text:

```
[StringToCurves] -> [ExtrudeCurves] -> [GeometryToMesh] -> [DrawMesh]
```

- [StringToCurves] lays out text with a TrueType or OpenType font and outputs each glyph as a curve part. Variable fonts respond to **Weight** and one additional axis. **LetterSpacing** adds tracking relative to the size, and **Position** (with a move gizmo) places the text block.
- [ExtrudeCurves] fills the outlines. With **Depth** above 0 it extrudes them towards +Z into solid letters, with a negative Depth backwards; **Bevel** and **BevelSegments** round or chamfer the edges. Keep the bevel below half the thinnest stroke, otherwise the surface folds over itself.
- Set **Caps** of [ExtrudeCurves] to `Polygons` for further modelling: each cap stays one polygon per outline instead of triangles, and the walls are quads. Holes are connected to their outline by zero-width slits. **Segments** splits the walls along the depth, so you can bend or twist the result.
- [SweepCurves] moves a **Profile**, drawn in the XY plane, along each curve of **Path**. Closed profiles become solids, open ones ribbons. **Rotation** turns the profile around the path and can be animated freely; on closed paths, **Twist** only takes full turns. **Segments** splits straight pieces, which **ScaleCurve** needs to have an effect in between. For even steps, put [SubdivideCurves] with **EvenSpacing** in front.
- [RevolveCurves] turns a profile around the X or Y axis. Draw it on one side of the axis, or move it away with **Radius**. An outline whose ends lie on the axis becomes a closed solid. For a pie chart, use one operator per slice with its own **StartAngle** and **EndAngle**.
- [ExtrudeFaces] is the counterpart for polygons: faces grow along their normals, so a [CubeGeometry] becomes a 3D cross. Neighboring faces in the same plane stay together; raise **NormalThreshold** to also keep bent surfaces together, or set **Mode** to `Individual` to extrude every face on its own. Neighboring extrusions and unselected faces connect to one surface; turn **StartCap** on to make each extrusion a closed solid, or to close flat inputs like a [QuadGeometry]. **Inset** moves the border in by the same distance on all sides, like a bevel, while **Scale** shrinks the faces around their center. The **Profile** curve shapes both: a straight line makes flat slopes, a rounded curve a rounded bevel. **TwistAngle** twists the extrusions. With **Depth** 0, the faces are only inset, and a negative **Depth** pushes them in. The moved faces are selected afterwards, so a second [ExtrudeFaces] continues from them; set the **Selection** of a later operator to `<All>` to affect everything. **DepthFromAttribute** varies their depth, and the group **Set Attributes** names what later operators can use: **SetCap** marks the moved faces (`Selection` by default), **SetSides** the walls (`IsSide`), and **SetPosition** stores a value from 0 at the original faces to 1 at the end, e.g. as a Selection for the tips.
- [SubdivideCurves] splits long segments into shorter ones without changing the shape — useful before deforming outlines.
- [OffsetCurves] grows or shrinks outlines by a distance. Sharp corners stay closed with a miter, round or bevel join, and holes shrink while outlines grow.
- [CurvesToPoints] flattens curves into GPU points for [DrawLines] and the other point operators; [CurvesToCPoints] outputs the same as a CPU list for the CPoints operators. Each point's Z axis faces away from the filled area, so oriented sprites, ribbons and instances follow the outline.

## Parts, fracture and chunks

Many operators produce geometry with several parts: one per glyph, OBJ group or fracture cell. Parts can be moved, filtered and colored individually.

```
[ScatterPointsInVolume] -> [VoronoiFracture] -> [ExplodeGeometry] -> [GeometryToMesh]
```

- [ScatterPointsInVolume] places a fixed number of points inside a box or a closed geometry. The same **Seed** always gives the same points.
- [VoronoiFracture] cuts the geometry into one cell per seed point. Cut faces are marked with the attribute `IsCut` (**SetCut**); pick it as **Selection** in a later operator to style them separately from the outer surface.

**How VoronoiFracture works**

- **Cell.** Each seed owns the region that is closer to it than to any other seed. The cell starts as the padded bounding box and is clipped by the bisector planes between the seed and its neighbours, nearest first. Once the next plane is farther away than the cell's bounding radius no remaining neighbour can touch it, so the clipping stops early.
- **Part.** The input surface polygons are clipped by the same planes. On every cell plane that actually cuts the cell, the cut outline is triangulated (CDT) and sampled against the solid; the parts of that face inside the solid become flat cap faces and are marked as cuts. One cell becomes one part with its own welded points, the seed as pivot and interpolated surface attributes.
- **Errors and edge cases.** An open input surface keeps its opening. If a cap face cannot be triangulated it is left open instead of being filled with invented surface. Chunks with fewer than four points or no volume are dropped. `FillInterior` decides whether cells that don't touch the surface are included; cells that do touch it are always included.
- [SeparateLooseParts] splits geometry into one part per unconnected piece.
- [ExplodeGeometry] moves parts away from the center (**Distance**) and shrinks them (**Shrink**).
- [FilterGeoPartsByIndex] and [FilterGeoPartsInBox] keep only some parts — the quickest way to inspect a single chunk.
- [SetColorFromList] picks a color per part, face or point from a color list.

Disable **FillInterior** on [VoronoiFracture] to omit cells lying entirely inside a solid.
Open input surfaces keep their original openings with either setting.

To animate parts on the GPU instead of rebuilding geometry every frame, compile them with [GeometryToMeshChunks]. It outputs one mesh with a chunk per part plus a point per pivot; move those points with any point operator and draw the result with [DrawMeshChunks].

## Copying geometry to points

[RepeatAtGeoPoints] copies a geometry to every point of another geometry. The points can be the corners of a mesh, the anchor points of a curve, or loose points without any polygons:

```
[ScatterPointsInVolume] -> [PointsToGeometry] -> [RepeatAtGeoPoints] -> [GeometryToMesh] -> [DrawMesh]
```

[PointsToGeometry] converts a CPU point list, such as [ScatterPointsInVolume], [RadialCPoints], or GPU points read back with [ReadPointsFromGpu], into geometry points.

- The point attributes `Orientation` and `Scale` place each copy. Without an `Orientation`, copies follow the curve or stand on the surface their point belongs to.
- All other point attributes become part attributes of the copies. For example, a `Color` tints each copy, and a **Selection** made on the points lets a following operator change only some copies.
- Each copy becomes a part, so the fracture and chunk operators above work on the result.

## Performance

Geometry operations run on the CPU, and some of them are expensive. [BevelGeometry] and [VoronoiFracture] have an **Async** option that computes the result on a background thread: the previous result stays visible until the new one is ready, and the computation restarts when parameters change. Enable it for heavy inputs so the editor stays responsive while you drag values.

Other things to keep in mind:

- Keep point and face counts moderate. Simple shapes rebuild in real time; detailed imported models or many fracture cells can take noticeably longer.
- Anything that doesn't change doesn't cost anything — results are cached until an input changes.
- For per-frame motion of many parts, prefer [GeometryToMeshChunks] with animated pivot points over animating the geometry itself.

## See also

- [Character animation](CharacterAnimation.md)
- [Real-time rendering](RealtimeRendering.md)
