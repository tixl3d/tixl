#nullable enable
using Lib.Utils;
using T3.Core.Utils;

namespace Lib.geometry.attribute;

/// <summary>
/// Turns a selection of one kind of elements into one of another kind, e.g. selected faces into the edges around them.
/// </summary>
[Guid("8c5a19cf-d83f-4cb2-829c-57ecd5c4cd69")]
internal sealed class ConvertSelection : Instance<ConvertSelection>, IStatusProvider, ICustomDropdownHolder
{
    [Output(Guid = "2c391f83-42a5-4c17-8e19-3dc64d0be55b")]
    public readonly Slot<Geometry?> Result = new();

    public ConvertSelection()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var targetDomain = (GeometrySelectionWriter.Domains)Domain.GetValue(context).Clamp(0, 4);
        var rule = (GeometrySelectionTopology.Rules)Include.GetValue(context).Clamp(0, 2);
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
            _statusMessage = $"Nothing to convert, because there is no selection '{name}'. Add a [SelectGeometry] before.";
            Result.Value = source;
            return;
        }

        var count = _writer.Begin(source, targetDomain);
        if (count == 0 && targetDomain == GeometrySelectionWriter.Domains.Parts)
        {
            _statusMessage = "The geometry has no parts.";
        }
        else if (count == 0 && targetDomain == GeometrySelectionWriter.Domains.Edges)
        {
            _statusMessage = "The geometry has no edges. Only polygons have them.";
        }

        var sourceCount = GeometryElements.GetCount(source, selection.Domain);
        if (_sourceWeights.Length < sourceCount)
            _sourceWeights = new float[sourceCount];

        Array.Clear(_sourceWeights, 0, sourceCount);
        Array.Copy(selection.Values, _sourceWeights, Math.Min(sourceCount, selection.Values.Length));
        _topology.Convert(source, selection.Domain, _sourceWeights, GeometrySelectionWriter.ToAttributeDomain(targetDomain), _writer.Weights, rule);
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

    private float[] _sourceWeights = [];
    private Geometry? _lastSource;
    private string _statusMessage = string.Empty;
    private readonly GeometrySelectionTopology _topology = new();
    private readonly GeometrySelectionWriter _writer = new();

    [Input(Guid = "c142940c-6310-4f41-b07d-3fd5e085e0c0")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "b9987dee-6145-4b64-bb6d-4cd30121c7d5", MappedType = typeof(GeometrySelectionWriter.Domains))]
    public readonly InputSlot<int> Domain = new();

    [Input(Guid = "8e6f6bd4-9ca8-48c0-b31f-b13d2ee5fe53", MappedType = typeof(GeometrySelectionTopology.Rules))]
    public readonly InputSlot<int> Include = new();

    [Input(Guid = "df555c62-fbb3-4ab8-b2f4-3e92617ad6b8")]
    public readonly InputSlot<string> Selection = new();

    [Input(Guid = "6449ab70-43f3-420c-8201-003e5913575c")]
    public readonly InputSlot<string> SetAttribute = new();
}
