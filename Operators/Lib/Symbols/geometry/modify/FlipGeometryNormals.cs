#nullable enable
using Lib.Utils;

namespace Lib.geometry.modify;

/// <summary>
/// Turns the selected polygons of a Geometry around by reversing their vertex order and inverting their normals; the CPU
/// counterpart of [FlipNormals]. Curves have no facing and stay as they are.
/// </summary>
[Guid("3b8f07d4-e65a-4c19-a2d8-7c40e9b1f536")]
internal sealed class FlipGeometryNormals : Instance<FlipGeometryNormals>, IStatusProvider, ICustomDropdownHolder
{
    [Output(Guid = "e2649a1c-58d3-4b07-9f8e-b5a307c2d641")]
    public readonly Slot<Geometry?> Result = new();

    public FlipGeometryNormals()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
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
            _statusMessage = $"No float attribute '{_selection.MissingName}'; nothing is flipped.";

        CollectFlipped(source);
        _output.Positions = source.Positions;
        _output.PrimitiveVertexOffsets = source.PrimitiveVertexOffsets;
        _output.VertexPoints = source.VertexPoints;
        _output.PrimitiveKind = source.PrimitiveKind;
        _output.PrimitiveClosed = source.PrimitiveClosed;
        _output.Parts = source.Parts;
        _output.Attributes.Clear();
        for (var index = 0; index < source.Attributes.Count; index++)
        {
            var attribute = source.Attributes[index];
            _output.Attributes.Add(attribute is GeometryAttribute<Vector3> { TypeInfo: AttributeTypeInfos.Normal } normals
                                       ? InvertNormals(source, normals)
                                       : attribute);
        }

        _polygonFlip.Apply(_output, _isFlipped);
        Result.Value = _output;
    }

    private void CollectFlipped(Geometry source)
    {
        if (_isFlipped.Length < source.PrimitiveCount)
            _isFlipped = new bool[source.PrimitiveCount];

        for (var primitive = 0; primitive < source.PrimitiveCount; primitive++)
            _isFlipped[primitive] = source.PrimitiveKind[primitive] == PrimitiveKinds.Polygon && _selection.IsSelected(primitive);
    }

    private GeometryAttribute InvertNormals(Geometry source, GeometryAttribute<Vector3> normals)
    {
        if (normals.Domain is not (AttributeDomain.Point or AttributeDomain.Vertex or AttributeDomain.Primitive))
            return normals;

        var inverted = GetBuffer(normals);
        Array.Copy(normals.Values, inverted.Values, normals.Values.Length);
        for (var primitive = 0; primitive < source.PrimitiveCount; primitive++)
        {
            if (!_isFlipped[primitive])
                continue;

            if (normals.Domain == AttributeDomain.Primitive)
            {
                inverted.Values[primitive] = -normals.Values[primitive];
                continue;
            }

            for (var vertex = source.PrimitiveVertexOffsets[primitive]; vertex < source.PrimitiveVertexOffsets[primitive + 1]; vertex++)
            {
                // Read from the source, because several polygons can share a point
                var element = normals.Domain == AttributeDomain.Vertex ? vertex : source.VertexPoints[vertex];
                inverted.Values[element] = -normals.Values[element];
            }
        }

        return inverted;
    }

    /** One buffer per normal attribute, so an animated input doesn't allocate. */
    private GeometryAttribute<Vector3> GetBuffer(GeometryAttribute<Vector3> normals)
    {
        foreach (var buffer in _normalBuffers)
        {
            if (buffer.Domain != normals.Domain || !string.Equals(buffer.Name, normals.Name, StringComparison.Ordinal))
                continue;

            buffer.Resize(normals.Values.Length);
            return buffer;
        }

        var created = new GeometryAttribute<Vector3>(normals.Name, normals.Domain, normals.Values.Length, normals.TypeInfo);
        _normalBuffers.Add(created);
        return created;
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
    private readonly GeometryPolygonFlip _polygonFlip = new();
    private readonly List<GeometryAttribute<Vector3>> _normalBuffers = [];
    private bool[] _isFlipped = [];
    private Geometry? _lastSource;
    private string _statusMessage = string.Empty;

    [Input(Guid = "50c7d8e1-2a94-4f6b-b13e-86f0d5a9c274")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "bd19f63a-7e05-48c2-94d7-1a6c3e80f5b9")]
    public readonly InputSlot<string> Selection = new();
}
