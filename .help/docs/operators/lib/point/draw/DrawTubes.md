# DrawTubes

*in [Lib.point.draw](README.md)*

Draws connected points as shaded 3D tubes.

The cross-section follows each line without twisting, so point rotations are not needed. Only the rotation of the first point of each line sets where the cross-section starts, which matters for textures and elliptic cross-sections. Separators (NaN points) split the buffer into separate tubes.

For rounder curves, subdivide or smooth the points before drawing them.

Tips
- For thin or very many lines, [DrawLinesShaded] is cheaper: two triangles per segment and perfectly round at any distance, with neighbour smoothing. Use [DrawTubes] for textures around the tube, few-sided or elliptic profiles, caps, mitered corners and faceted shading.

See also: [DrawLinesShaded], [DrawRibbons], [DrawLines]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | The point buffer to draw. Points are connected in order into a tube. |
| **Color** (Vector4) | Base tint multiplied against each point's color and the shading result. |
| **Width** (Single) | Base radius of the tube in world units. Per-point Width Factor / Scale multiplies this value. |
| **WidthFactor** (Int32) | Selects the point attribute used as a per-point width weight. None = uniform width, F1/F2 = use the point's FX1/FX2 value (NaN falls back to 1). |
| **UsePointScale** (Boolean) | Scales the cross-section with the point's Scale.y and Scale.z. Different values give an elliptic tube. |
| **Sides** (Int32) | Number of sides around the tube cross-section. |
| **Spin** (Single) | Constant rotation of the cross-section around the line direction, in degrees. |
| **Twist** (Single) | Turns the cross-section along the tube, in degrees per unit of the TextureMode coordinate (before TextureRange): the total turn for Order and the normalized modes, degrees per world unit for the distance modes. A twisting texture stays aligned with it. |
| **TextureMode** (Int32) | Source of the texture coordinate along the tube, mapped by TextureRange. Order: 0 at the first to 1 at the last point of the buffer. F1, F2: the attribute of the points. Distance: the distance along each line in world units, so adding points at the end does not move the texture before them. DistanceNormalized: the distance along each line from 0 at its start to 1 at its end, so adding points stretches the whole texture. |
| **TextureRange** (Vector2) | Maps the texture coordinate along the tube from X to Y. For Distance, X offsets the texture and Y sets the repeats per world unit. |
| **FlatAround** (Single) | Blends the shading around the tube from round (0) to flat facets, one per side (1). Values outside 0..1 exaggerate or invert the facets. Most visible with few Sides. |
| **FlatAlong** (Single) | Blends the shading along the tube from smooth bends (0) to straight pieces between the points (1), so corners show as kinks. Values outside 0..1 exaggerate or invert the kinks. |
| **Miter** (Single) | Keeps the full width at corners by stretching the joint along the bend (0: round joints that pinch at sharp corners, 1: mitered like bent pipe). Corners sharper than about 150 degrees are limited to 4 times the width. Negative values pinch the corners further. |
| **CloseEnds** (Boolean) | Closes each line end: the last ring collapses into a tip on the line, turning the end segment into a cone. Lines of only two points stay open. |
| **CapInset** (Single) | Moves the tip of a closed end from the end point towards the neighbouring ring: 0 gives a pointy cone, 1 a flat cap. Negative values stretch the tip beyond the end point, values above 1 dent the cap inwards. |
| **EnableDepthWrite** (Boolean) | Whether the tube writes to the depth buffer. Disable for additive/transparent tubes that should not occlude. |
| **BlendMode** (Int32) | Blending mode used when compositing the tube against what is behind it. |
| **Culling** (CullMode) | Face culling mode (None / Front / Back). Default Back culls back-facing triangles for a solid tube. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

