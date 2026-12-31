#nullable enable
using System.Collections.Generic;
using Lib.Utils;

namespace Lib.geometry.modify;

/// <summary>
/// Moves the curves of a profile along the curves of a path. Closed profile curves are filled like in [ExtrudeCurves] and
/// become solids, open ones become surfaces. One output part per profile part and path, or per path segment.
/// </summary>
[Guid("7cacd6ed-d1f6-4c87-a084-0d1ed88c2b3f")]
[ExportDependencies("LibTessDotNet.dll", "CDT.Core.dll")]
internal sealed class SweepCurves : Instance<SweepCurves>, IStatusProvider
{
    [Output(Guid = "6eba3c76-65e9-4392-8c5b-18849d162fff")]
    public readonly Slot<Geometry?> Result = new();

    public SweepCurves()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var path = Path.GetValue(context);
        var profile = Profile.GetValue(context);
        var scaleCurve = ScaleCurve.GetValue(context);
        var caps = (CapTypes)Caps.GetValue(context);
        var isPartPerSegment = (PartModes)PartPer.GetValue(context) == PartModes.Segment;
        var flatShading = FlatShading.GetValue(context);
        var smoothAngle = Math.Clamp(SmoothAngle.GetValue(context), 0f, 180f);
        var tolerance = MathF.Max(Tolerance.GetValue(context), 1e-5f);
        var sampling = new CurvePathSampler.Settings(tolerance,
                                                     Math.Clamp(Segments.GetValue(context), 1, 10000),
                                                     Twist.GetValue(context),
                                                     Rotation.GetValue(context),
                                                     Scale.GetValue(context),
                                                     Up.GetValue(context));
        var profileSettings = new SweptProfile.Settings(tolerance, EvenOdd.GetValue(context), caps == CapTypes.Polygons, flatShading, smoothAngle);
        var sideAttribute = SetSides.GetValue(context)?.Trim() ?? string.Empty;
        var startCapAttribute = SetStartCap.GetValue(context)?.Trim() ?? string.Empty;
        var endCapAttribute = SetEndCap.GetValue(context)?.Trim() ?? string.Empty;

        _statusMessage = string.Empty;
        Result.Value = null;
        if (path == null || profile == null)
        {
            if (path != null || profile != null)
                _statusMessage = path == null ? "Connect a curve to Path." : "Connect a curve to Profile.";

            return;
        }

        _profile.Load(profile, profileSettings);
        _profile.Collect();
        _sweeper.Begin(_profile);

        var pathCount = 0;
        foreach (var _ in path.Curves)
            pathCount++;

        var settings = new ProfileSweeper.Settings(caps != CapTypes.None, flatShading, smoothAngle);
        var pathIndex = 0;
        var partIndex = 0;
        var hasRoundedTwist = false;
        foreach (var curve in path.Curves)
        {
            var isSampled = _sampler.TrySample(curve, sampling, scaleCurve, _sweeper.Rings);
            pathIndex++;
            if (!isSampled)
                continue;

            _sweeper.IsRingLoop = _sampler.IsLoop;
            hasRoundedTwist |= _sampler.IsLoop && MathF.Abs(sampling.TwistDeg - CurvePathSampler.RoundToTurns(sampling.TwistDeg)) > 0.01f;
            foreach (var section in _profile.Sections)
            {
                if (isPartPerSegment)
                {
                    for (var segment = 0; segment < _sampler.Segments.Count; segment++)
                    {
                        var (firstRing, stepCount) = _sampler.Segments[segment];
                        _sweeper.AddPart(section, firstRing, stepCount, settings, GetPivot(firstRing, stepCount), partIndex++, segment);
                    }

                    continue;
                }

                // A single path keeps the parts of the profile, e.g. letters
                var source = profile.Parts.Length > 0 ? profile.Parts[section.SourcePart] : default;
                var id = pathCount == 1 ? source.Id : partIndex;
                var seed = pathCount == 1 ? source.SeedIndex : pathIndex - 1;
                var totalSteps = _sampler.IsLoop ? _sweeper.Rings.Count : _sweeper.Rings.Count - 1;
                _sweeper.AddPart(section, 0, totalSteps, settings, GetPivot(0, totalSteps), id, seed);
                partIndex++;
            }
        }

        _sweeper.Finish(_output, profile, sideAttribute, startCapAttribute, endCapAttribute);
        Result.Value = _output;

        if (_sweeper.ExceededLimit)
        {
            _statusMessage = "The result is too large, so parts are missing. Use fewer Segments or a larger Tolerance.";
        }
        else if (pathCount == 0)
        {
            _statusMessage = "Path has no curves.";
        }
        else if (_profile.Sections.Count == 0)
        {
            _statusMessage = "Profile has no curves with an extent in the XY plane.";
        }
        else if (_output.PrimitiveCount == 0 && sampling.Scale != 0)
        {
            _statusMessage = "Nothing to sweep. The path has no length, or ScaleCurve is 0 everywhere.";
        }
        else if (hasRoundedTwist)
        {
            _statusMessage = "Twist is rounded to full turns, because the ends of a closed path have to meet.";
        }
    }

    private Vector3 GetPivot(int firstRing, int stepCount)
    {
        var rings = _sweeper.Rings;
        return rings[(firstRing + stepCount / 2) % rings.Count].Origin * 0.5f + rings[(firstRing + (stepCount + 1) / 2) % rings.Count].Origin * 0.5f;
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return _statusMessage.Length > 0 ? IStatusProvider.StatusLevel.Warning : IStatusProvider.StatusLevel.Success;
    }

    public string GetStatusMessage() => _statusMessage;

    private enum CapTypes
    {
        None,
        Triangles,
        Polygons,
    }

    private enum PartModes
    {
        Profile,
        Segment,
    }

    private string _statusMessage = string.Empty;
    private readonly SweptProfile _profile = new();
    private readonly CurvePathSampler _sampler = new();
    private readonly ProfileSweeper _sweeper = new();
    private readonly Geometry _output = new();

    [Input(Guid = "a874fb99-cfdf-4399-9aa9-322cae556410")]
    public readonly InputSlot<T3.Core.DataTypes.Geometry> Path = new();

    [Input(Guid = "ec2a4b69-a2b3-461a-a480-55c52982f4f3")]
    public readonly InputSlot<T3.Core.DataTypes.Geometry> Profile = new();

    [Input(Guid = "7483f45f-57cb-41b4-9cb5-d876d8dcf750")]
    public readonly InputSlot<float> Rotation = new();

    [Input(Guid = "00edcf9d-81ed-4966-b5ea-c8c244254f57")]
    public readonly InputSlot<float> Twist = new();

    [Input(Guid = "f3295ce2-d7bd-47ec-8e12-ccbe1266aaff")]
    public readonly InputSlot<float> Scale = new();

    [Input(Guid = "46bf6403-5aaf-4453-905e-bc04fa3a4419")]
    public readonly InputSlot<Curve> ScaleCurve = new();

    [Input(Guid = "51357aca-f4b4-471c-8362-049f84dced22")]
    public readonly InputSlot<int> Segments = new();

    [Input(Guid = "042f8760-df7e-4ab5-8b84-52caa565dd61")]
    public readonly InputSlot<Vector3> Up = new();

    [Input(Guid = "cce3d81a-adc5-4baf-9c20-d8c8b4449f55", MappedType = typeof(CapTypes))]
    public readonly InputSlot<int> Caps = new();

    [Input(Guid = "6e607697-214a-460f-8e8d-14392d1d4d75", MappedType = typeof(PartModes))]
    public readonly InputSlot<int> PartPer = new();

    [Input(Guid = "807f522b-1ad3-48ff-8d13-aa47b06d1b63")]
    public readonly InputSlot<bool> FlatShading = new();

    [Input(Guid = "641bd4d7-edce-4f35-a0a8-47913a4d56ce")]
    public readonly InputSlot<float> SmoothAngle = new();

    [Input(Guid = "b2967923-7462-45c5-bf9d-45606f1842f6")]
    public readonly InputSlot<float> Tolerance = new();

    [Input(Guid = "01597370-3827-48e7-806b-5d82209ea6f2")]
    public readonly InputSlot<bool> EvenOdd = new();

    [Input(Guid = "953c1db1-501f-462b-bdc3-a3d71354e224")]
    public readonly InputSlot<string> SetSides = new();

    [Input(Guid = "212d61d3-7a02-4092-8ac8-71779a18fbb2")]
    public readonly InputSlot<string> SetStartCap = new();

    [Input(Guid = "74e96e74-8349-4037-b337-784440ea841f")]
    public readonly InputSlot<string> SetEndCap = new();
}
