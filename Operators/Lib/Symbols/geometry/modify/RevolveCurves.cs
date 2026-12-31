#nullable enable
using System.Collections.Generic;
using Lib.Utils;
using T3.Core.Utils;

namespace Lib.geometry.modify;

/// <summary>
/// Revolves the curves of a profile around the X or Y axis. Closed curves are filled like in [ExtrudeCurves] and become
/// solids, open ones become surfaces that face away from the axis. One output part per profile part.
/// </summary>
[Guid("9020d5b3-b99e-4f1a-bbb2-d5012c436ea1")]
[ExportDependencies("LibTessDotNet.dll", "CDT.Core.dll")]
internal sealed class RevolveCurves : Instance<RevolveCurves>, IStatusProvider
{
    [Output(Guid = "a566164b-b46b-40da-9be8-f8b626048990")]
    public readonly Slot<Geometry?> Result = new();

    public RevolveCurves()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var profile = Profile.GetValue(context);
        var axis = (Axes)Axis.GetValue(context);
        var radius = Radius.GetValue(context);
        var startAngle = StartAngle.GetValue(context);
        var sweepAngle = EndAngle.GetValue(context) - startAngle;
        var segments = Math.Clamp(Segments.GetValue(context), 3, 10000);
        var caps = (CapTypes)Caps.GetValue(context);
        var flatShading = FlatShading.GetValue(context);
        var smoothAngle = Math.Clamp(SmoothAngle.GetValue(context), 0f, 180f);
        var tolerance = MathF.Max(Tolerance.GetValue(context), 1e-5f);
        var profileSettings = new SweptProfile.Settings(tolerance, EvenOdd.GetValue(context), caps == CapTypes.Polygons, flatShading, smoothAngle);
        var sideAttribute = SetSides.GetValue(context)?.Trim() ?? string.Empty;
        var startCapAttribute = SetStartCap.GetValue(context)?.Trim() ?? string.Empty;
        var endCapAttribute = SetEndCap.GetValue(context)?.Trim() ?? string.Empty;

        _statusMessage = string.Empty;
        Result.Value = null;
        if (profile == null)
            return;

        // Distances from the axis are measured along this direction of the profile
        var outward = axis == Axes.X ? Vector2.UnitY : Vector2.UnitX;
        var center = -radius * outward;
        _profile.Load(profile, profileSettings);
        var axisTolerance = _profile.GetExtent(center) * AxisToleranceFactor;
        var isCrossing = _profile.CrossesLine(center, outward, axisTolerance, out var largerSide);
        if (isCrossing)
            _profile.CollectClipped(center, outward * largerSide);
        else
            _profile.Collect();

        _sweeper.Begin(_profile);
        if (MathF.Abs(sweepAngle) > MinAngleDeg)
        {
            CollectRings(axis, radius, startAngle, ref sweepAngle, segments, out var stepCount);
            foreach (var section in _profile.Sections)
            {
                var isOnNegativeSide = -GetDistance(section.Min, axis, radius) > GetDistance(section.Max, axis, radius);
                var side = isOnNegativeSide ? -1 : 1;
                FaceOpenChainsOutwards(section, axis, radius, side);

                // Around Y, a profile on the positive side starts to move towards -Z
                var movesForward = side * MathF.Sign(sweepAngle) * (axis == Axes.X ? 1 : -1) > 0;
                var settings = new ProfileSweeper.Settings(caps != CapTypes.None, flatShading, smoothAngle, movesForward,
                                                           MergesOnAxis: true, center, outward, axisTolerance);
                var source = profile.Parts.Length > 0 ? profile.Parts[section.SourcePart] : default;
                _sweeper.AddPart(section, _sweeper.IsRingLoop ? 0 : 1, stepCount, settings, GetPivot(source.Pivot, axis, radius, startAngle, sweepAngle),
                                 source.Id, source.SeedIndex);
            }
        }

        _sweeper.Finish(_output, profile, sideAttribute, startCapAttribute, endCapAttribute);
        Result.Value = _output;

        if (_sweeper.ExceededLimit)
        {
            _statusMessage = "The result is too large, so parts are missing. Use fewer Segments or a larger Tolerance.";
        }
        else if (_profile.Sections.Count == 0)
        {
            _statusMessage = "Profile has no curves with an extent in the XY plane.";
        }
        else if (isCrossing)
        {
            _statusMessage = "The profile crosses the axis, so only its larger side is used. Move it away with Radius to use all of it.";
        }
        else if (_output.PrimitiveCount == 0 && MathF.Abs(sweepAngle) > MinAngleDeg)
        {
            _statusMessage = "The profile lies on the axis.";
        }
    }

    /** An open surface gets one more ring at both ends, which only shades them as if it continued. */
    private void CollectRings(Axes axis, float radius, float startAngle, ref float sweepAngle, int segments, out int stepCount)
    {
        var rings = _sweeper.Rings;
        rings.Clear();
        _sweeper.IsRingLoop = MathF.Abs(sweepAngle) >= 360 - MinAngleDeg;
        if (_sweeper.IsRingLoop)
            sweepAngle = 360 * MathF.Sign(sweepAngle);

        stepCount = Math.Max((int)MathF.Ceiling(segments * MathF.Abs(sweepAngle) / 360 - 1e-3f), 1);
        var first = _sweeper.IsRingLoop ? 0 : -1;
        var last = _sweeper.IsRingLoop ? stepCount - 1 : stepCount + 1;
        for (var step = first; step <= last; step++)
        {
            var progress = step / (float)stepCount;
            var direction = GetDirection(axis, startAngle + sweepAngle * progress);
            rings.Add(axis == Axes.X
                          ? new ProfileSweeper.Ring(direction * radius, Vector3.UnitX, direction, progress)
                          : new ProfileSweeper.Ring(direction * radius, direction, Vector3.UnitY, progress));
        }
    }

    /** Where the outward direction of the profile points after a rotation around the axis. */
    private static Vector3 GetDirection(Axes axis, float angleDeg)
    {
        var (sin, cos) = MathF.SinCos(angleDeg.ToRadians());
        return axis == Axes.X ? new Vector3(0, cos, sin) : new Vector3(cos, 0, -sin);
    }

    /** For open curves the outside isn't known. The side is taken that gives the enclosed volume a positive sign. */
    private void FaceOpenChainsOutwards(in SweptProfile.Section section, Axes axis, float radius, int side)
    {
        var positions = _profile.Geometry.Positions;
        for (var chain = section.OpenChainStart; chain < section.OpenChainStart + section.OpenChainCount; chain++)
        {
            var (start, count) = _profile.OpenChains[chain];
            var volume = 0f;
            for (var index = start; index < start + count; index++)
            {
                var a = positions[_profile.Edges[index].PointA];
                var b = positions[_profile.Edges[index].PointB];
                var distanceA = GetDistance(new Vector2(a.X, a.Y), axis, radius);
                var distanceB = GetDistance(new Vector2(b.X, b.Y), axis, radius);
                var height = axis == Axes.X ? a.X - b.X : b.Y - a.Y;
                volume += (distanceA * distanceA + distanceA * distanceB + distanceB * distanceB) * height;
            }

            if (volume * side < 0)
                _profile.FlipOpenChain(chain);
        }
    }

    /** Slices of a pie can be moved apart along their pivots; a full turn is centered on the axis. */
    private static Vector3 GetPivot(Vector3 pivot, Axes axis, float radius, float startAngle, float sweepAngle)
    {
        var along = axis == Axes.X ? new Vector3(pivot.X, 0, 0) : new Vector3(0, pivot.Y, 0);
        var distance = MathF.Abs(sweepAngle) >= 360 ? 0 : GetDistance(new Vector2(pivot.X, pivot.Y), axis, radius);
        return along + GetDirection(axis, startAngle + sweepAngle * 0.5f) * distance;
    }

    private static float GetDistance(Vector2 position, Axes axis, float radius) => (axis == Axes.X ? position.Y : position.X) + radius;

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return _statusMessage.Length > 0 ? IStatusProvider.StatusLevel.Warning : IStatusProvider.StatusLevel.Success;
    }

    public string GetStatusMessage() => _statusMessage;

    private enum Axes
    {
        Y,
        X,
    }

    private enum CapTypes
    {
        None,
        Triangles,
        Polygons,
    }

    private const float MinAngleDeg = 0.001f;

    /** Relative to the size of the profile. */
    private const float AxisToleranceFactor = 1e-5f;

    private string _statusMessage = string.Empty;
    private readonly SweptProfile _profile = new();
    private readonly ProfileSweeper _sweeper = new();
    private readonly Geometry _output = new();

    [Input(Guid = "985f9ce5-553f-42c0-8059-cebaa8b9b156")]
    public readonly InputSlot<T3.Core.DataTypes.Geometry> Profile = new();

    [Input(Guid = "7bcbe874-0a62-46d1-ae74-09ac6e75767f", MappedType = typeof(Axes))]
    public readonly InputSlot<int> Axis = new();

    [Input(Guid = "ad3766bc-ef9c-40a8-9612-5b6867da667d")]
    public readonly InputSlot<float> Radius = new();

    [Input(Guid = "41f19274-4aef-4d26-9ce5-457d20376d16")]
    public readonly InputSlot<float> StartAngle = new();

    [Input(Guid = "6df2484c-6e1a-4fd6-bb54-a7e689ca1fd9")]
    public readonly InputSlot<float> EndAngle = new();

    [Input(Guid = "b1a07003-1c09-4f85-8f7a-23fe7d3c002f")]
    public readonly InputSlot<int> Segments = new();

    [Input(Guid = "ed03d992-49cc-484d-8fd0-a7ac17ba47ad", MappedType = typeof(CapTypes))]
    public readonly InputSlot<int> Caps = new();

    [Input(Guid = "888a1c89-e6d7-4f0d-9956-5f9a8db7d6e1")]
    public readonly InputSlot<bool> FlatShading = new();

    [Input(Guid = "341b4790-0c41-45c4-ba60-7f163dc2c566")]
    public readonly InputSlot<float> SmoothAngle = new();

    [Input(Guid = "4410f2c4-4cb7-4699-a01f-ed2ef6d7d8e6")]
    public readonly InputSlot<float> Tolerance = new();

    [Input(Guid = "4a44e241-b8dd-49c2-8850-832271d0aa02")]
    public readonly InputSlot<bool> EvenOdd = new();

    [Input(Guid = "9ee46e2f-5483-4613-96ae-b77e04703f75")]
    public readonly InputSlot<string> SetSides = new();

    [Input(Guid = "7171dd18-06d0-4902-8d51-54f1dc375b09")]
    public readonly InputSlot<string> SetStartCap = new();

    [Input(Guid = "60a978ca-1621-4587-95a5-1176bb62bada")]
    public readonly InputSlot<string> SetEndCap = new();
}
