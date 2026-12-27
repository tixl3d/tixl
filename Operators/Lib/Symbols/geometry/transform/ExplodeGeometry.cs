#nullable enable
using System;
using System.Collections.Generic;
using Lib.Utils;

namespace Lib.geometry.transform;

/// <summary>
/// Separates the parts of a Geometry visually: each part shrinks toward its
/// pivot and moves outward from the geometry center by Distance, both scaled by the
/// weight of a selection. Topology and
/// attributes are shared with the input.
/// </summary>
[Guid("c4f81d6a-95e2-4b37-a0d8-7e3b2c9f5061")]
internal sealed class ExplodeGeometry : Instance<ExplodeGeometry>, IStatusProvider, ICustomDropdownHolder
{
    [Output(Guid = "1e9c5b70-a4d8-4f26-b3e9-08d7a2c6f154")]
    public readonly Slot<Geometry?> Result = new();

    public ExplodeGeometry()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var distance = Distance.GetValue(context);
        var shrink = Math.Clamp(Shrink.GetValue(context), 0f, 1f);
        var autoCenter = AutoCenter.GetValue(context);
        var explicitCenter = Center.GetValue(context);
        var selectionName = GeometryAttributeChoices.ToSelectionValue(Selection.GetValue(context) ?? string.Empty);
        _lastSource = source;
        _statusMessage = string.Empty;

        if (source == null || source.Parts.Length == 0 || (distance == 0 && shrink == 0))
        {
            Result.Value = source;
            return;
        }

        _selection.Collect(source, AttributeDomain.Part, selectionName);
        if (_selection.MissingName.Length > 0)
            _statusMessage = $"No float attribute '{_selection.MissingName}'; nothing is moved.";

        var positions = source.Positions;
        if (_output.Positions.Length != positions.Length)
            _output.Positions = new Vector3[positions.Length];
        Array.Copy(positions, _output.Positions, positions.Length);

        // AutoCenter follows the mean pivot - which moves whenever parts are filtered
        // upstream; an explicit Center keeps the remaining parts where they were.
        var center = explicitCenter;
        if (autoCenter)
        {
            center = Vector3.Zero;
            foreach (var part in source.Parts)
            {
                center += part.Pivot;
            }

            center /= source.Parts.Length;
        }

        var parts = source.Parts;
        if (_parts.Length != parts.Length)
            _parts = new PrimitivePart[parts.Length];

        var offsets = source.PrimitiveVertexOffsets;
        var corners = source.VertexPoints;
        for (var partIndex = 0; partIndex < parts.Length; partIndex++)
        {
            var part = parts[partIndex];
            var direction = part.Pivot - center;
            var length = direction.Length();
            var weight = _selection.GetWeight(partIndex);
            var push = length > 1e-6f ? direction / length * (distance * weight) : Vector3.Zero;

            // Shrinking contracts toward the pivot, so only the push moves it.
            _parts[partIndex] = part with { Pivot = part.Pivot + push };

            var cornerStart = offsets[part.PrimitiveStart];
            var cornerEnd = offsets[part.PrimitiveStart + part.PrimitiveCount];
            for (var c = cornerStart; c < cornerEnd; c++)
            {
                var pointId = corners[c];
                var p = positions[pointId];
                _output.Positions[pointId] = Vector3.Lerp(p, part.Pivot, shrink * weight) + push;
            }
        }

        _output.PrimitiveVertexOffsets = source.PrimitiveVertexOffsets;

        _output.PrimitiveKind = source.PrimitiveKind;

        _output.PrimitiveClosed = source.PrimitiveClosed;
        _output.VertexPoints = source.VertexPoints;
        _output.Parts = _parts;
        _output.Attributes.Clear();
        foreach (var attribute in source.Attributes)
        {
            _output.Attributes.Add(attribute);
        }

        _output.InvalidateTopologyCaches();
        Result.Value = _output;
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return _statusMessage.Length > 0 ? IStatusProvider.StatusLevel.Warning : IStatusProvider.StatusLevel.Success;
    }

    public string GetStatusMessage() => _statusMessage;

    #region ICustomDropdownHolder - the float attributes of the last input as selections
    string ICustomDropdownHolder.GetValueForInput(Guid inputId) => GeometryAttributeChoices.GetSelectionDisplayValue(Selection.GetCurrentValue(), _lastSource);

    IEnumerable<string> ICustomDropdownHolder.GetOptionsForInput(Guid inputId) => GeometryAttributeChoices.GetSelectionOptions(_lastSource);

    void ICustomDropdownHolder.HandleResultForInput(Guid inputId, string? selected, bool isAListItem)
    {
        if (inputId == Selection.Input.InputDefinition.Id && selected != null)
            Selection.SetTypedInputValue(GeometryAttributeChoices.ToSelectionValue(selected));
    }
    #endregion

    private readonly Geometry _output = new();
    private readonly GeometrySelection _selection = new();
    private Geometry? _lastSource;
    private string _statusMessage = string.Empty;
    private PrimitivePart[] _parts = [];

    [Input(Guid = "b7a03e58-c1f9-4d24-8b6a-52e0d9c7f183")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "60d2c9b4-8e57-4a01-bf3d-94a6e1c8d725")]
    public readonly InputSlot<float> Distance = new();

    [Input(Guid = "f3958a26-1d70-4c4b-a8e2-c65b0d493f17")]
    public readonly InputSlot<float> Shrink = new();

    [Input(Guid = "a7c2e9d4-5b18-4f06-93ea-0d6c1b8f2a57")]
    public readonly InputSlot<bool> AutoCenter = new();

    [Input(Guid = "3e8b0f61-c4a9-4d27-b5f0-72d9e1a6c483")]
    public readonly InputSlot<Vector3> Center = new();

    [Input(Guid = "94d6b1e8-2f5c-4a37-b0c9-e61a8d43f725")]
    public readonly InputSlot<string> Selection = new();
}
