# Lib.point.modify

## Operators

- [**AddNoise**](AddNoise.md) — Offsets point positions with 3D simplex noise and rotates the points to follow the distorted space.
- [**AttributesFromImageChannels**](AttributesFromImageChannels.md) — Modifies point attributes like position, rotation, scale, F1 or F2 from the brightness and RGB channels of an image sampled at each point position.
- [**ClearSomePoints**](ClearSomePoints.md) — Overrides a random fraction of points with separators to insert gaps into lines.
- [**CustomPointShader**](CustomPointShader.md) — Manipulates the points of a buffer with a short HLSL code fragment - a very fast way to write custom compute shaders.
- [**FilterPoints**](FilterPoints.md) — Picks a subset of points based on start index, step and count or percentage.
- [**LinearSamplePointAttributes**](LinearSamplePointAttributes.md) — Modifies point attributes from the channels of an image sampled along the point index instead of the point position.
- [**MapPointAttributes**](MapPointAttributes.md) — Sets the points attribute and color from input attributes. This can be very powerful to remap point attributes.
- [**MoveToSDF**](MoveToSDF.md) — Moves points to the nearest SDF surface.
- [**PointAttributeFromNoise**](PointAttributeFromNoise.md) — Changes point attributes with a built-in noise function.
- [**PointColorWithField**](PointColorWithField.md) — Uses a color field to set point colors from their position in that field.
- [**RandomizePoints**](RandomizePoints.md) — Smoothly randomizes various point attributes. It's an extremely versatile operator that provides various options of applying the random modifications and can be smoothly animated.
- [**ResampleLinePoints**](ResampleLinePoints.md) — Creates a new buffer with a given number of points evenly interpolated along the connected line points, optionally smoothing them.
- [**SamplePointAttributes_v1**](SamplePointAttributes_v1.md) — Obsolete. Use [AttributesFromImageChannels] instead.
- [**SamplePointColorAttributes**](SamplePointColorAttributes.md) — Colors points by sampling an image at their positions.
- [**SamplePointsByCameraDistance**](SamplePointsByCameraDistance.md) — Multiplies the F1 attribute of points by a curve value that depends on their distance to the active camera.
- [**SelectPoints**](SelectPoints.md) — Simulates a selection of points by setting the F1 or F2 attribute.
- [**SelectPointsWithSDF**](SelectPointsWithSDF.md) — Selects points by writing a value derived from an SDF field into F1 or F2.
- [**SetAttributesWithPointFields**](SetAttributesWithPointFields.md) — Modifies point attributes like position, orientation, color and W depending on their distance to a second, small set of field points.
- [**SetPointAttributes**](SetPointAttributes.md) — Sets various attributes of points to fixed values.
- [**SortPoints**](SortPoints.md) — Sorts points by distance to the camera, so that distant sprites can be drawn first and closer ones get blended correctly.
- [**TransformWithImage**](TransformWithImage.md) — Allows modifying various point attributes from an image.

---

*Auto-generated from the operator library.*
