#nullable enable
using Lib.Utils;
using T3.Core.Utils;

namespace Lib.geometry.attribute;

/// <summary>
/// Extends a selection to the neighbors of the selected elements, or shrinks it, and keeps the domain it is on.
/// </summary>
[Guid("d03e583a-97bf-4dda-987c-0cfacf90ed68")]
internal sealed class GrowSelection : Instance<GrowSelection>, IStatusProvider, ICustomDropdownHolder
{
    [Output(Guid = "81d83d14-1170-4fad-ba42-bf3f8fd6e954")]
    public readonly Slot<Geometry?> Result = new();

    public GrowSelection()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var steps = Steps.GetValue(context).Clamp(-MaxSteps, MaxSteps);
        var across = (GeometrySelectionTopology.Connections)Across.GetValue(context).Clamp(0, 1);
        var name = Selection.GetValue(context);
        var resultName = SetAttribute.GetValue(context);
        _statusMessage = string.Empty;
        _lastSource = source;
        if (source == null)
        {
            Result.Value = null;
            return;
        }

        if (string.IsNullOrWhiteSpace(name))
            name = GeometryAttributeNames.Selection;

        if (string.IsNullOrWhiteSpace(resultName))
            resultName = name;

        var selection = GeometrySelectionTopology.FindWeights(source, name);
        if (selection == null)
        {
            _statusMessage = $"Nothing to grow, because there is no selection '{name}'. Add a [SelectGeometry] before.";
            Result.Value = source;
            return;
        }

        var domain = selection.Domain;
        if (domain == AttributeDomain.Part)
            _statusMessage = "Parts have no neighbors. Use [ConvertSelection] to select their primitives first.";

        var count = _writer.Begin(source, GeometrySelectionWriter.ToDomain(domain));
        var weights = _writer.Weights;
        Array.Clear(weights, 0, count);
        Array.Copy(selection.Values, weights, Math.Min(count, selection.Values.Length));
        _topology.Grow(source, domain, weights, count, steps, across);
        Result.Value = _writer.Finish(resultName, GeometrySelectionWriter.Combinations.Replace, invert: false);
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return _statusMessage.Length == 0 ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;
    }

    public string GetStatusMessage() => _statusMessage;

    #region ICustomDropdownHolder - the float attributes of the last input
    string ICustomDropdownHolder.GetValueForInput(Guid inputId) => GeometryAttributeChoices.GetSelectionDisplayValue(Selection.GetCurrentValue(), _lastSource);

    IEnumerable<string> ICustomDropdownHolder.GetOptionsForInput(Guid inputId)
    {
        yield return GeometryAttributeChoices.GetSelectionDisplayValue(null, _lastSource);
        foreach (var name in GeometryAttributeChoices.GetAttributeNames(_lastSource, null, floatsOnly: true))
            yield return name;
    }

    void ICustomDropdownHolder.HandleResultForInput(Guid inputId, string? selected, bool isAListItem)
    {
        if (inputId == Selection.Input.InputDefinition.Id && selected != null)
            Selection.SetTypedInputValue(GeometryAttributeChoices.ToSelectionValue(selected));
    }
    #endregion

    private const int MaxSteps = 10000;

    private Geometry? _lastSource;
    private string _statusMessage = string.Empty;
    private readonly GeometrySelectionTopology _topology = new();
    private readonly GeometrySelectionWriter _writer = new();

    [Input(Guid = "fd534ad0-a45e-442d-9112-b47fcda31b8a")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "5c92af7e-b433-404c-a5b3-0fb535891b7c")]
    public readonly InputSlot<int> Steps = new();

    [Input(Guid = "5db445ff-2e3d-4dbd-87d6-02a6e46eb725", MappedType = typeof(GeometrySelectionTopology.Connections))]
    public readonly InputSlot<int> Across = new();

    [Input(Guid = "4b2332c1-ce21-4a97-b7be-c5492d3fa4ac")]
    public readonly InputSlot<string> Selection = new();

    [Input(Guid = "1fb03a59-d0e4-48a7-a2f5-4fa2cdc6d8e3")]
    public readonly InputSlot<string> SetAttribute = new();
}
