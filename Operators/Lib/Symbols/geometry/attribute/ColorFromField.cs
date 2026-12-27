#nullable enable
using System;
using System.Collections.Generic;
using Lib.Utils;

namespace Lib.geometry.attribute;

/// <summary>
/// Writes a corner-domain Color attribute by sampling a ScalarField at each corner's
/// position: the field value is remapped from ValueRange to 0..1 and blends ColorA to
/// ColorB. A selection blends the new color over the old one.
/// </summary>
[Guid("d7e8318c-b5d2-4ca1-b228-bb70d6add820")]
internal sealed class ColorFromField : Instance<ColorFromField>, IStatusProvider, ICustomDropdownHolder
{
    [Output(Guid = "d86945c8-9889-4102-9632-e6dda2dc0e20")]
    public readonly Slot<Geometry?> Result = new();

    public ColorFromField()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var field = Field.GetValue(context);
        var selectionName = GeometryAttributeChoices.ToSelectionValue(Selection.GetValue(context) ?? string.Empty);
        _lastSource = source;
        _statusMessage = string.Empty;
        if (source == null || field == null)
        {
            Result.Value = source;
            return;
        }

        var colorA = ColorA.GetValue(context);
        var colorB = ColorB.GetValue(context);
        var range = ValueRange.GetValue(context);
        var rangeSpan = range.Y - range.X;
        var invSpan = MathF.Abs(rangeSpan) > 1e-10f ? 1f / rangeSpan : 0f;

        _selection.Collect(source, AttributeDomain.Vertex, selectionName);
        if (_selection.MissingName.Length > 0)
            _statusMessage = $"No float attribute '{_selection.MissingName}'; nothing is colored.";

        _output.Positions = source.Positions;
        _output.PrimitiveVertexOffsets = source.PrimitiveVertexOffsets;
        _output.PrimitiveKind = source.PrimitiveKind;
        _output.PrimitiveClosed = source.PrimitiveClosed;
        _output.VertexPoints = source.VertexPoints;
        _output.Parts = source.Parts;

        _output.Attributes.Clear();
        foreach (var attribute in source.Attributes)
        {
            if (!string.Equals(attribute.Name, GeometryAttributeNames.Color, StringComparison.OrdinalIgnoreCase))
                _sharedAttributes.Add(attribute);
        }

        foreach (var shared in _sharedAttributes)
        {
            _output.Attributes.Add(shared);
        }

        _sharedAttributes.Clear();

        var colors = _output.Attributes.GetOrCreate<Vector4>(GeometryAttributeNames.Color, AttributeDomain.Vertex, source.VertexCount);
        // The old colors stay where the selection doesn't reach, wherever they were stored
        var oldAttribute = GeometryAttributeConverter.Find(source.Attributes, GeometryAttributeNames.Color, AttributeDomain.Vertex);
        var oldColors = oldAttribute is GeometryAttribute<Vector4>
                            ? (_converter.Convert(source, oldAttribute, AttributeDomain.Vertex, ref _convertedColors) as GeometryAttribute<Vector4>)?.Values
                            : null;

        var positions = source.Positions;
        var cornerPoints = source.VertexPoints;
        var evaluate = field.Evaluate;
        for (var c = 0; c < source.VertexCount; c++)
        {
            var sample = new FieldSample(positions[cornerPoints[c]]);
            var t = Math.Clamp((evaluate(in sample) - range.X) * invSpan, 0f, 1f);
            var old = oldColors != null && c < oldColors.Length ? oldColors[c] : Vector4.One;
            colors.Values[c] = Vector4.Lerp(old, Vector4.Lerp(colorA, colorB, t), _selection.GetWeight(c));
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
    private readonly GeometryAttributeConverter _converter = new();
    private GeometryAttribute? _convertedColors;
    private Geometry? _lastSource;
    private string _statusMessage = string.Empty;
    private readonly List<GeometryAttribute> _sharedAttributes = [];

    [Input(Guid = "7ff90229-3731-4a5f-adc3-2abab11d3d46")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "5c50c45e-dbe4-4f2a-a1fa-863e3d8e2023")]
    public readonly InputSlot<ScalarField> Field = new();

    [Input(Guid = "aa992691-1a1c-4c52-9024-341812603d35")]
    public readonly InputSlot<Vector4> ColorA = new();

    [Input(Guid = "3f412276-cbc9-4b0d-a5a5-5a02ef1ac230")]
    public readonly InputSlot<Vector4> ColorB = new();

    [Input(Guid = "a42f59fa-1d30-4d68-a350-00300f9726c8")]
    public readonly InputSlot<Vector2> ValueRange = new();

    [Input(Guid = "c81f4d26-3ab7-45e9-8d60-7f92e1a5c34b")]
    public readonly InputSlot<string> Selection = new();
}
