#nullable enable
using Lib.Utils;

namespace Lib.geometry.attribute;

/// <summary>
/// Writes the MaterialIndex of a Geometry's faces or curves, which [GeometryToScene] draws with the matching material.
/// </summary>
[Guid("6d2f94b8-0a5e-47c1-9e83-b7c61f0d24a5")]
internal sealed class SetGeometryMaterial : Instance<SetGeometryMaterial>, IStatusProvider, ICustomDropdownHolder
{
    [Output(Guid = "f3a80c57-9d16-4e2b-85f4-2c7be9410d68")]
    public readonly Slot<Geometry?> Result = new();

    public SetGeometryMaterial()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var materialIndex = Math.Max(MaterialIndex.GetValue(context), GeometryAttributeNames.NoMaterial);
        var selectionName = GeometryAttributeChoices.ToSelectionValue(Selection.GetValue(context) ?? string.Empty);
        _statusMessage = string.Empty;
        _lastSource = source;

        if (source == null)
        {
            Result.Value = null;
            return;
        }

        _selection.Collect(source, AttributeDomain.Primitive, selectionName);
        if (_selection.MissingName.Length > 0)
            _statusMessage = $"No float attribute '{_selection.MissingName}'; no material is set.";
        else if (source.PrimitiveCount == 0)
            _statusMessage = "The geometry has no faces or curves that could get a material.";

        var indices = _writer.Begin(source);
        for (var primitive = 0; primitive < indices.Length; primitive++)
        {
            if (_selection.IsSelected(primitive))
                indices[primitive] = materialIndex;
        }

        Result.Value = _writer.Output;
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

    private readonly GeometryMaterialWriter _writer = new();
    private readonly GeometrySelection _selection = new();
    private Geometry? _lastSource;
    private string _statusMessage = string.Empty;

    [Input(Guid = "18c7e5a2-b36d-4f90-a1d8-5e02f97c4b3e")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "a94b06d3-e27f-4185-bc6a-70d3f15e8c29")]
    public readonly InputSlot<int> MaterialIndex = new();

    [Input(Guid = "c0e5719f-4d8b-4a62-93f7-e61ab8250fd4")]
    public readonly InputSlot<string> Selection = new();
}
