#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using T3.Core.DataTypes;
using T3.Core.Utils;
using T3.Core.Utils.Splines;

namespace Lib.Utils;

/// <summary>
/// Turns a curve into the rings a profile is swept through. The profile keeps its rotation around the path as far as
/// possible, so it doesn't spin where the path bends, and corners are mitered. Reuse one per op.
/// </summary>
internal sealed class CurvePathSampler
{
    /// <param name="Up">The direction the Y axis of the profile starts with, as far as the path allows.</param>
    /// <param name="Segments">Straight pieces are split so that none is longer than the path divided by this.</param>
    public readonly record struct Settings(float Tolerance, int Segments, float TwistDeg, float RotationDeg, float Scale, Vector3 Up);

    /// <summary>Per curve segment that has a length: its first ring, and the number of steps to its last.</summary>
    public List<(int FirstRing, int StepCount)> Segments { get; } = [];

    /// <summary>Whether the last path is a loop, which needs at least three different points.</summary>
    public bool IsLoop { get; private set; }

    /// <summary>Replaces the rings with those along a curve.</summary>
    /// <param name="scaleCurve">Multiplies the scale by its value at 0..1 along the path.</param>
    /// <returns>False if the path has no length.</returns>
    public bool TrySample(CurveView path, in Settings settings, Curve? scaleCurve, List<ProfileSweeper.Ring> rings)
    {
        rings.Clear();
        Segments.Clear();
        CollectPoints(path, settings);
        var stepCount = IsLoop ? _points.Count : _points.Count - 1;
        if (stepCount < 1)
            return false;

        CollectOrientations(path, settings.Up);
        var twistDeg = IsLoop ? RoundToTurns(settings.TwistDeg) : settings.TwistDeg;
        var twist = twistDeg.ToRadians() + _closingAngle;
        var length = _distances[^1];
        var ringCount = IsLoop ? _points.Count : stepCount + 1;
        for (var index = 0; index < ringCount; index++)
        {
            var progress = _distances[index] / length;
            var scale = settings.Scale * (scaleCurve == null ? 1 : (float)scaleCurve.GetSampledValue(progress));

            // The last ring of an open path ends the last step
            var step = Math.Min(index, stepCount - 1);
            var angle = settings.RotationDeg.ToRadians() + twist * progress;
            var right = _rights[step];
            var up = Vector3.Cross(_directions[step], right);
            var (sin, cos) = MathF.SinCos(angle);
            var axisX = Miter(right * cos + up * sin, _directions[step], _planeNormals[index]) * scale;
            var axisY = Miter(up * cos - right * sin, _directions[step], _planeNormals[index]) * scale;
            rings.Add(new ProfileSweeper.Ring(_points[index].Position, axisX, axisY, progress, MathF.Abs(scale) < MinScale));
        }

        for (var step = 0; step < stepCount; step++)
        {
            if (step == 0 || _points[step].Segment != _points[step - 1].Segment)
                Segments.Add((step, 1));
            else
                Segments[^1] = Segments[^1] with { StepCount = Segments[^1].StepCount + 1 };
        }

        return true;
    }

    /// <summary>A loop only closes if the profile arrives as it started.</summary>
    public static float RoundToTurns(float degrees) => MathF.Round(degrees / 360) * 360;

    private void CollectPoints(CurveView path, in Settings settings)
    {
        _corners.Clear();
        IsLoop = false;
        var vertexCount = path.VertexCount;
        if (vertexCount == 0)
        {
            _points.Clear();
            return;
        }

        var extent = 0f;
        for (var index = 0; index < vertexCount; index++)
            extent = MathF.Max(extent, Vector3.Distance(path.GetPosition(0), path.GetPosition(index)));

        // Points on top of each other have no direction in between
        var minDistance = MathF.Max(extent * 1e-5f, 1e-7f);
        _corners.Add(new PathPoint(path.GetPosition(0), 0));
        for (var segment = 0; segment < path.SegmentCount; segment++)
        {
            var end = (segment + 1) % vertexCount;
            _flattened.Clear();
            BezierFlattening.FlattenSegment(path.GetPosition(segment), path.GetHandleOutPosition(segment), path.GetHandleInPosition(end),
                                            path.GetPosition(end), settings.Tolerance, _flattened, includeEnd: true);
            foreach (var position in _flattened)
            {
                if (Vector3.Distance(_corners[^1].Position, position) <= minDistance)
                    continue;

                _corners[^1] = _corners[^1] with { Segment = segment };
                _corners.Add(new PathPoint(position, segment));
            }
        }

        // A closed path has returned to its first point here
        IsLoop = path.IsClosed && _corners.Count > 3;
        if (IsLoop)
            _corners[^1] = _corners[^1] with { Position = _corners[0].Position };
        else if (path.IsClosed && _corners.Count == 3)
            _corners.RemoveAt(2);

        SplitSteps(settings);
    }

    /** Splits long steps, and keeps the corners. */
    private void SplitSteps(in Settings settings)
    {
        var length = 0f;
        for (var index = 1; index < _corners.Count; index++)
            length += Vector3.Distance(_corners[index - 1].Position, _corners[index].Position);

        var stepsForTwist = MathF.Min(MathF.Ceiling(MathF.Abs(settings.TwistDeg) / MaxTwistPerStepDeg), MaxStepsForTwist);
        var maxStep = length / MathF.Max(settings.Segments, stepsForTwist);
        _points.Clear();
        _distances.Clear();
        var distance = 0f;
        for (var index = 0; index < _corners.Count - 1; index++)
        {
            var corner = _corners[index];
            var to = _corners[index + 1].Position;
            var stepLength = Vector3.Distance(corner.Position, to);
            var count = maxStep > 0 ? Math.Max((int)MathF.Ceiling(stepLength / maxStep - 1e-3f), 1) : 1;
            for (var split = 0; split < count; split++)
            {
                var fraction = split / (float)count;
                _points.Add(corner with { Position = Vector3.Lerp(corner.Position, to, fraction) });
                _distances.Add(distance + stepLength * fraction);
            }

            distance += stepLength;
        }

        if (!IsLoop && _corners.Count > 1)
            _points.Add(_corners[^1]);

        _distances.Add(distance);
    }

    /** Per step its direction and the rotation-minimizing side vector, and per ring the plane it lies in. */
    private void CollectOrientations(CurveView path, Vector3 up)
    {
        _directions.Clear();
        _rights.Clear();
        _planeNormals.Clear();
        _closingAngle = 0;
        var stepCount = IsLoop ? _points.Count : _points.Count - 1;
        for (var step = 0; step < stepCount; step++)
            _directions.Add(Vector3.Normalize(_points[(step + 1) % _points.Count].Position - _points[step].Position));

        var right = GetStartRight(_directions[0], up);
        for (var step = 0; step < stepCount; step++)
        {
            if (step > 0)
                right = Transport(right, _directions[step - 1], _directions[step]);

            _rights.Add(right);
        }

        for (var ring = 0; ring < _points.Count; ring++)
        {
            if (IsLoop || (ring > 0 && ring < stepCount))
            {
                _planeNormals.Add(_directions[(ring + stepCount - 1) % stepCount] + _directions[ring]);
            }
            else
            {
                _planeNormals.Add(ring == 0 ? GetEndTangent(path, 0, 0, _directions[0]) : GetEndTangent(path, path.SegmentCount - 1, 1, _directions[^1]));
            }
        }

        if (!IsLoop)
            return;

        // After a full round the profile arrives rotated. That is spread over the path, so the ends meet.
        var arriving = Transport(right, _directions[^1], _directions[0]);
        var startUp = Vector3.Cross(_directions[0], _rights[0]);
        _closingAngle = -MathF.Atan2(Vector3.Dot(arriving, startUp), Vector3.Dot(arriving, _rights[0]));
    }

    /** With this, a path along Z leaves the profile as it is. */
    private static Vector3 GetStartRight(Vector3 direction, Vector3 up)
    {
        var right = Vector3.Cross(up, direction);
        if (right.LengthSquared() > up.LengthSquared() * 1e-6f)
            return Vector3.Normalize(right);

        // Up along the path itself: the profile lies flat and keeps its X axis if possible
        right = Vector3.UnitX - direction * direction.X;
        return right.LengthSquared() > 1e-6f ? Vector3.Normalize(right) : Vector3.UnitZ;
    }

    /** Rotates a vector across the path along with the direction, by the shortest way. */
    private static Vector3 Transport(Vector3 vector, Vector3 from, Vector3 to)
    {
        var cos = Vector3.Dot(from, to);
        vector = cos < -0.9999f
                     ? -vector
                     : vector - (from + to) * (Vector3.Dot(vector, to) / (1 + cos));

        return Vector3.Normalize(vector - to * Vector3.Dot(vector, to));
    }

    /** Shifts a vector across the path along it into the plane of a ring. That stretches it towards the corner. */
    private static Vector3 Miter(Vector3 vector, Vector3 direction, Vector3 planeNormal)
    {
        var length = planeNormal.Length();
        if (length < 1e-3f)
            return vector;

        planeNormal /= length;
        var alongPath = Vector3.Dot(planeNormal, direction);
        var toCorner = planeNormal - direction * alongPath;
        var sideLength = toCorner.Length();
        if (sideLength < 1e-6f)
            return vector;

        // Both steps at the corner see the same ring, also where the limit shortens it
        toCorner /= sideLength;
        var miter = toCorner - direction * (sideLength / alongPath);
        var amount = Vector3.Dot(vector, toCorner);
        return vector + (miter * MathF.Min(1, MaxMiter / miter.Length()) - toCorner) * amount;
    }

    /** Ends are cut across the curve itself, not its flattened first or last piece. */
    private static Vector3 GetEndTangent(CurveView path, int segment, float t, Vector3 direction)
    {
        var tangent = path.EvaluateTangent(segment, t);
        var length = tangent.Length();
        return length > 1e-6f && Vector3.Dot(tangent / length, direction) > 0.7f ? tangent / length : direction;
    }

    /// <param name="Segment">The curve segment that leads to the next point.</param>
    private readonly record struct PathPoint(Vector3 Position, int Segment);

    private const float MaxTwistPerStepDeg = 10;
    private const float MaxStepsForTwist = 5000;
    private const float MinScale = 1e-5f;

    /** Outer corners get at most this many times as far from the path as the profile; reached at a turn of about 150 degrees. */
    private const float MaxMiter = 4;

    private float _closingAngle;
    private readonly List<Vector3> _flattened = [];
    private readonly List<PathPoint> _corners = [];
    private readonly List<PathPoint> _points = [];

    /** Per point its distance along the path, followed by the length of the path. */
    private readonly List<float> _distances = [];
    private readonly List<Vector3> _directions = [];
    private readonly List<Vector3> _rights = [];
    private readonly List<Vector3> _planeNormals = [];
}
