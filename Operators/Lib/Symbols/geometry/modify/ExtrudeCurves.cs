#nullable enable
using System;
using System.Collections.Generic;
using LibTessDotNet;
using Lib.Utils;

namespace Lib.geometry.modify;

/// <summary>
/// Fills the closed curve primitives of a Geometry with polygons and optionally extrudes them towards +Z: front cap, back cap
/// and side walls with a rounded or chamfered bevel, in one op because the bevel needs the cap boundary and the walls
/// to agree. One output part per input part (glyph), with the input's part attributes, so per-character selection and
/// coloring keep working. A selection limits which curves are extruded; the others stay curves of their part. With
/// KeepCurves all source curves stay in each part, after its polygons. Polygons and open curves in the
/// input stay in their part. The caps are triangles, or one polygon per outline for further modelling.
/// </summary>
[Guid("b6e3f8d1-4a27-4c95-9d0e-7f2c5a1b8e63")]
[ExportDependencies("LibTessDotNet.dll", "CDT.Core.dll")]
internal sealed class ExtrudeCurves : Instance<ExtrudeCurves>, IStatusProvider, ICustomDropdownHolder
{
    [Output(Guid = "1c9a5e7d-3b62-4f08-a4d1-8e6b0c2f7a95")]
    public readonly Slot<Geometry?> Result = new();

    public ExtrudeCurves()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var curves = Curves.GetValue(context);
        var depth = Depth.GetValue(context);
        var bevel = MathF.Max(Bevel.GetValue(context), 0);
        var bevelSegments = Math.Clamp(BevelSegments.GetValue(context), 1, 16);
        var tolerance = MathF.Max(Tolerance.GetValue(context), 1e-5f);
        var front = Front.GetValue(context);
        var back = Back.GetValue(context);
        var sides = Sides.GetValue(context);
        var windingRule = EvenOdd.GetValue(context) ? WindingRule.EvenOdd : WindingRule.NonZero;
        var weight = Weight.GetValue(context);
        var flatShading = FlatShading.GetValue(context);
        var smoothAngle = Math.Clamp(SmoothAngle.GetValue(context), 0f, 180f);
        var keepCurves = KeepCurves.GetValue(context);
        var depthAttribute = DepthFromAttribute.GetValue(context);
        var selectionName = GeometryAttributeChoices.ToSelectionValue(Selection.GetValue(context) ?? string.Empty);
        var capAttribute = SetCap.GetValue(context)?.Trim() ?? string.Empty;
        var sideAttribute = SetSides.GetValue(context)?.Trim() ?? string.Empty;
        _statusMessage = string.Empty;
        _lastSource = curves;

        if (curves == null || curves.PrimitiveCount == 0)
        {
            Result.Value = null;
            return;
        }

        _builder.Lattice = MathF.Max(Lattice.GetValue(context), 0);
        _builder.UsePolygonCaps = (CapTypes)Caps.GetValue(context) == CapTypes.Polygons;
        _builder.WallSegments = Math.Clamp(Segments.GetValue(context), 1, 64);
        _builder.WallGainAndBias = Distribution.GetValue(context);
        _builder.KeepHeight = true;
        _builder.CarryVertexAttributes = true;
        _builder.Begin();

        var parts = curves.Parts;
        var hasDepthFactors = CollectDepthFactors(curves, depthAttribute);
        _selection.Collect(curves, AttributeDomain.Primitive, selectionName);
        if (_selection.MissingName.Length > 0)
            _statusMessage = $"No float attribute '{_selection.MissingName}'; nothing is extruded.";

        var curveViews = curves.Curves;
        var partCount = parts.Length > 0 ? parts.Length : 1;
        for (var partIndex = 0; partIndex < partCount; partIndex++)
        {
            var primitiveStart = parts.Length > 0 ? parts[partIndex].PrimitiveStart : 0;
            var primitiveEnd = parts.Length > 0 ? primitiveStart + parts[partIndex].PrimitiveCount : curves.PrimitiveCount;
            var pivot = parts.Length > 0 ? parts[partIndex].Pivot : Vector3.Zero;
            var id = parts.Length > 0 ? parts[partIndex].Id : 0;
            var seed = parts.Length > 0 ? parts[partIndex].SeedIndex : 0;
            var partDepth = hasDepthFactors ? depth * MathF.Max(_depthFactors[partIndex], 0) : depth;

            // A bevel that doesn't fit into the depth is halved from both ends
            var partBevel = MathF.Min(bevel, MathF.Abs(partDepth) * 0.5f);
            _builder.BuildPart(curves, curveViews, primitiveStart, primitiveEnd, tolerance, partDepth, partBevel, bevelSegments, weight, flatShading,
                               smoothAngle, front, back, sides, windingRule, partIndex, pivot, id, seed, selection: _selection);
        }

        // A Selection without any selected face would silently disable the ops that follow
        var movesBack = depth < 0;
        if (!(movesBack ? back : front) && GeometryAttributeChoices.WritesSelection(capAttribute))
            capAttribute = string.Empty;

        if ((!sides || depth == 0) && GeometryAttributeChoices.WritesSelection(sideAttribute))
            sideAttribute = string.Empty;

        _builder.Finish(_output, curves, sideAttribute, capAttribute: capAttribute, markBackCaps: movesBack);
        if (_builder.LatticeIssue != null && _statusMessage.Length == 0)
            _statusMessage = _builder.LatticeIssue;

        if (_output.PrimitiveCount == 0 && _statusMessage.Length == 0)
            _statusMessage = ExtrusionStatus.DescribeEmptyResult(curves, front, back, sides, _selection);

        Result.Value = _passThrough.AddAllButClosedCurves(_output, curves, _builder.PartSources, keepCurves, _selection);
    }

    /// <summary>
    /// Depth factor per part from the named attribute: a part attribute directly, others through their points, taking
    /// the part's largest value. Without parts the whole geometry is one part.
    /// </summary>
    /// <returns>False when every part uses Depth as it is.</returns>
    private bool CollectDepthFactors(Geometry curves, string? attributeName)
    {
        if (string.IsNullOrWhiteSpace(attributeName))
            return false;

        var partCount = Math.Max(curves.Parts.Length, 1);
        if (_depthFactors.Length < partCount)
            _depthFactors = new float[partCount];

        if (_pointWeights.Length < curves.PointCount)
            _pointWeights = new float[curves.PointCount];

        bool found;
        if (curves.Parts.Length > 0)
        {
            found = GeometryElements.TryGetWeights(curves, AttributeDomain.Part, attributeName, _depthFactors, _pointWeights);
        }
        else
        {
            found = curves.TryGetPointWeights(attributeName, _pointWeights);
            var largest = 0f;
            for (var point = 0; point < curves.PointCount; point++)
                largest = MathF.Max(largest, _pointWeights[point]);

            _depthFactors[0] = largest;
        }

        if (found)
            return true;

        _statusMessage = $"No float attribute '{attributeName}'; every part uses Depth.";
        return false;
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return string.IsNullOrEmpty(_statusMessage) ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;
    }

    public string GetStatusMessage() => _statusMessage;

    #region ICustomDropdownHolder - float attributes of the last input
    string ICustomDropdownHolder.GetValueForInput(Guid inputId)
    {
        return inputId == Selection.Input.InputDefinition.Id
                   ? GeometryAttributeChoices.GetSelectionDisplayValue(Selection.GetCurrentValue(), _lastSource)
                   : DepthFromAttribute.GetCurrentValue();
    }

    IEnumerable<string> ICustomDropdownHolder.GetOptionsForInput(Guid inputId)
    {
        return inputId == Selection.Input.InputDefinition.Id
                   ? GeometryAttributeChoices.GetSelectionOptions(_lastSource)
                   : GeometryAttributeChoices.GetAttributeNames(_lastSource, null, floatsOnly: true);
    }

    void ICustomDropdownHolder.HandleResultForInput(Guid inputId, string? selected, bool isAListItem)
    {
        if (selected == null)
            return;

        if (inputId == DepthFromAttribute.Input.InputDefinition.Id)
            DepthFromAttribute.SetTypedInputValue(selected);
        else if (inputId == Selection.Input.InputDefinition.Id)
            Selection.SetTypedInputValue(GeometryAttributeChoices.ToSelectionValue(selected));
    }
    #endregion

    private enum CapTypes
    {
        Triangles,
        Polygons,
    }

    private float[] _depthFactors = [];
    private float[] _pointWeights = [];
    private Geometry? _lastSource;
    private string _statusMessage = string.Empty;
    private readonly GeometrySelection _selection = new();
    private readonly CurveSolidBuilder _builder = new();
    private readonly GeometryPassThrough _passThrough = new();
    private readonly Geometry _output = new();

        [Input(Guid = "4a7e2c9f-6d15-4b83-a0e6-9c3f8b1d5e27")]
        public readonly InputSlot<T3.Core.DataTypes.Geometry> Curves = new InputSlot<T3.Core.DataTypes.Geometry>();

        [Input(Guid = "c1f5b8e3-2a94-4d67-8e0b-7d3a9f6c2b14")]
        public readonly InputSlot<float> Depth = new InputSlot<float>();

        [Input(Guid = "5c7feaba-714e-4134-bc65-e8438ef6839d")]
        public readonly InputSlot<string> DepthFromAttribute = new InputSlot<string>();

        [Input(Guid = "d3a96b07-52ce-4f1b-8d74-1be0c7f5a392")]
        public readonly InputSlot<int> Segments = new InputSlot<int>();

        [Input(Guid = "f08c4e6d-917b-4a25-b3f8-62d5a0e9c174")]
        public readonly InputSlot<System.Numerics.Vector2> Distribution = new InputSlot<System.Numerics.Vector2>();

        [Input(Guid = "9e3a7d1c-5b48-4f26-b9c0-1a6e4d8f3c72")]
        public readonly InputSlot<float> Bevel = new InputSlot<float>();

        [Input(Guid = "2b8d5f7a-e319-4c60-a5d8-6f0c3e9a1b48")]
        public readonly InputSlot<int> BevelSegments = new InputSlot<int>();

        [Input(Guid = "5c0e9b3d-7a41-4f28-b6d3-2e8f1a4c7d95")]
        public readonly InputSlot<float> Weight = new InputSlot<float>();

        [Input(Guid = "8d4b2e6f-1c93-4a57-9f0e-6b3d5c8a2e41")]
        public readonly InputSlot<bool> FlatShading = new InputSlot<bool>();

        [Input(Guid = "1f7a3c5e-9b62-4d18-a4c7-3e0f8b6d2a59")]
        public readonly InputSlot<float> SmoothAngle = new InputSlot<float>();

        [Input(Guid = "7d4c1a9e-8f52-4b37-9e6a-3c1b5d7f2a80")]
        public readonly InputSlot<float> Tolerance = new InputSlot<float>();

        [Input(Guid = "e5b2d8c4-1a76-4f93-b0d5-8c4e7a2f9b16")]
        public readonly InputSlot<bool> Front = new InputSlot<bool>();

        [Input(Guid = "3f9c6e2b-d485-4a10-8b7e-5d2a1c8f4e63")]
        public readonly InputSlot<bool> Back = new InputSlot<bool>();

        [Input(Guid = "a8e1c4f7-2b93-4d58-9a6c-0e5d3b7f1c29")]
        public readonly InputSlot<bool> Sides = new InputSlot<bool>();

        [Input(Guid = "24e7b5c1-8f3a-4d09-a6be-9c10d7f3e258", MappedType = typeof(CapTypes))]
        public readonly InputSlot<int> Caps = new InputSlot<int>();

        [Input(Guid = "6c2f9b5e-7d31-4a84-b1e0-4f8c2a6d9e75")]
        public readonly InputSlot<bool> EvenOdd = new InputSlot<bool>();

        [Input(Guid = "532a6559-788f-44f4-ba03-7ce2b3e7561d")]
        public readonly InputSlot<bool> KeepCurves = new InputSlot<bool>();

        [Input(Guid = "9bf01fa0-e722-4caa-9130-18578a0db485")]
        public readonly InputSlot<float> Lattice = new InputSlot<float>();

        [Input(Guid = "7b3e9d52-41fa-4c86-a90d-c5e8267f1b34")]
        public readonly InputSlot<string> Selection = new InputSlot<string>();

        [Input(Guid = "6a0e4926-1fbb-493b-9f02-0a0dff78d934")]
        public readonly InputSlot<string> SetCap = new InputSlot<string>();

        [Input(Guid = "7257b54d-5f43-4976-8b1c-35b6bf9038af")]
        public readonly InputSlot<string> SetSides = new InputSlot<string>();
}
