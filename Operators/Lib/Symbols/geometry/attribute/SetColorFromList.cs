#nullable enable
using System;
using System.Collections.Generic;
using Lib.Utils;
using T3.Core.Utils;

namespace Lib.geometry.attribute;

/// <summary>
/// Picks one color of a list for every point, vertex, primitive or part, with an integer-like attribute as index: the
/// part index or seed index (one color per fracture chunk), or any float or int attribute, converted if it is stored on
/// another domain. The result is a vertex Color, so upstream colors survive where nothing is selected.
/// </summary>
[Guid("5f2a7c19-83d4-4e6b-a0c8-b7e1d9f3a256")]
internal sealed class SetColorFromList : Instance<SetColorFromList>, IStatusProvider, ICustomDropdownHolder
{
    [Output(Guid = "c81e4b70-2f95-4d3a-96b1-e0d7a5c2f849")]
    public readonly Slot<Geometry?> Result = new();

    public SetColorFromList()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var colors = Colors.GetValue(context);
        var attributeName = Attribute.GetValue(context);
        var domain = Domain.GetValue(context).Clamp(0, 3) switch
                         {
                             (int)Domains.Points     => AttributeDomain.Point,
                             (int)Domains.Vertices   => AttributeDomain.Vertex,
                             (int)Domains.Primitives => AttributeDomain.Primitive,
                             _                       => AttributeDomain.Part,
                         };
        var wrap = (WrapModes)Wrap.GetValue(context).Clamp(0, 1);
        var selectionName = GeometryAttributeChoices.ToSelectionValue(Selection.GetValue(context) ?? string.Empty);

        _lastSource = source;
        _statusMessage = string.Empty;
        _conversionNote = string.Empty;
        if (source == null || colors == null || colors.Count == 0)
        {
            Result.Value = source;
            return;
        }

        // Without parts, everything is one implicit part
        if (domain == AttributeDomain.Part && source.Parts.Length == 0)
            domain = AttributeDomain.Primitive;

        _selection.Collect(source, domain, selectionName);

        var usesPartSeed = attributeName == PartSeedIndexOption;
        var usesPart = usesPartSeed || attributeName == PartIndexOption;
        var values = usesPart ? null : FindValues(source, attributeName, domain);
        if (_selection.MissingName.Length > 0)
            _statusMessage = $"No float attribute '{_selection.MissingName}'; nothing is colored.";

        var output = _writer.Begin(source, GeometryColorWriter.GetLosslessDomain(source));
        Result.Value = _writer.Output;
        if (source.VertexCount == 0)
        {
            for (var point = 0; domain == AttributeDomain.Point && point < source.PointCount; point++)
                TryPickColor(colors, wrap, point, usesPart ? 0 : ReadIndex(values, point), ref output[point]);

            return;
        }

        var offsets = source.PrimitiveVertexOffsets;
        UpdatePrimitiveParts(source);
        for (var primitive = 0; primitive < source.PrimitiveCount; primitive++)
        {
            // Geometry without parts (e.g. the unfractured input while an async fracture is still computing) has seed 0
            var part = _primitiveParts[primitive];
            var partIndex = usesPartSeed && part >= 0 && source.Parts.Length > 0 ? source.Parts[part].SeedIndex : part;
            for (var vertex = offsets[primitive]; vertex < offsets[primitive + 1]; vertex++)
            {
                var element = domain switch
                                  {
                                      AttributeDomain.Point     => source.VertexPoints[vertex],
                                      AttributeDomain.Vertex    => vertex,
                                      AttributeDomain.Primitive => primitive,
                                      _                         => part,
                                  };
                if (element >= 0)
                    TryPickColor(colors, wrap, element, usesPart ? partIndex : ReadIndex(values, element), ref output[vertex]);
            }
        }
    }

    private void TryPickColor(List<Vector4> colors, WrapModes wrap, int element, int index, ref Vector4 color)
    {
        if (index < 0 || !_selection.IsSelected(element))
            return;

        color = colors[wrap == WrapModes.Repeat ? index % colors.Count : Math.Min(index, colors.Count - 1)];
    }

    /** -1 without a value. */
    private static int ReadIndex(GeometryAttribute? values, int element)
    {
        return values switch
                   {
                       GeometryAttribute<float> floats when element < floats.Values.Length => (int)MathF.Round(floats.Values[element]),
                       GeometryAttribute<int> ints when element < ints.Values.Length       => ints.Values[element],
                       _                                                                   => -1,
                   };
    }

    private GeometryAttribute? FindValues(Geometry source, string? name, AttributeDomain domain)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            _statusMessage = "Choose an attribute; nothing is colored.";
            return null;
        }

        var attribute = GeometryAttributeConverter.Find(source.Attributes, name, domain);
        if (attribute is not (GeometryAttribute<float> or GeometryAttribute<int>))
        {
            _statusMessage = $"No float or int attribute '{name}'; nothing is colored.";
            return null;
        }

        _conversionNote = _converter.GetNote(attribute, domain);
        return _converter.Convert(source, attribute, domain, ref _convertedValues);
    }

    private void UpdatePrimitiveParts(Geometry geometry)
    {
        if (_primitiveParts.Length < geometry.PrimitiveCount)
            _primitiveParts = new int[geometry.PrimitiveCount];

        Array.Fill(_primitiveParts, geometry.Parts.Length == 0 ? 0 : -1, 0, geometry.PrimitiveCount);
        for (var partIndex = 0; partIndex < geometry.Parts.Length; partIndex++)
        {
            var part = geometry.Parts[partIndex];
            var end = Math.Min(part.PrimitiveStart + part.PrimitiveCount, geometry.PrimitiveCount);
            for (var primitive = part.PrimitiveStart; primitive < end; primitive++)
            {
                _primitiveParts[primitive] = partIndex;
            }
        }
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        if (_statusMessage.Length > 0)
            return IStatusProvider.StatusLevel.Warning;

        return _conversionNote.Length > 0 ? IStatusProvider.StatusLevel.Tip : IStatusProvider.StatusLevel.Success;
    }

    public string GetStatusMessage() => _statusMessage.Length > 0 ? _statusMessage : _conversionNote;

    #region ICustomDropdownHolder - lists the float and int attributes of the last evaluated input
    string ICustomDropdownHolder.GetValueForInput(Guid inputId)
    {
        return inputId == Selection.Input.InputDefinition.Id
                   ? GeometryAttributeChoices.GetSelectionDisplayValue(Selection.GetCurrentValue(), _lastSource)
                   : Attribute.GetCurrentValue();
    }

    IEnumerable<string> ICustomDropdownHolder.GetOptionsForInput(Guid inputId)
    {
        return inputId == Selection.Input.InputDefinition.Id
                   ? GeometryAttributeChoices.GetSelectionOptions(_lastSource)
                   : GetIndexOptions();
    }

    private IEnumerable<string> GetIndexOptions()
    {
        yield return PartIndexOption;
        yield return PartSeedIndexOption;
        if (_lastSource == null)
            yield break;

        foreach (var name in GeometryAttributeChoices.GetAttributeNames(_lastSource, null, floatsOnly: false))
        {
            if (GeometryAttributeConverter.Find(_lastSource.Attributes, name, AttributeDomain.Primitive) is GeometryAttribute<float> or GeometryAttribute<int>)
                yield return name;
        }
    }

    void ICustomDropdownHolder.HandleResultForInput(Guid inputId, string? selected, bool isAListItem)
    {
        if (selected == null)
            return;

        if (inputId == Selection.Input.InputDefinition.Id)
            Selection.SetTypedInputValue(GeometryAttributeChoices.ToSelectionValue(selected));
        else if (inputId == Attribute.Input.InputDefinition.Id)
            Attribute.SetTypedInputValue(selected);
    }
    #endregion

    private enum Domains
    {
        Points,
        Vertices,
        Primitives,
        Parts,
    }

    private enum WrapModes
    {
        Repeat,
        Clamp,
    }

    private const string PartIndexOption = "Part Index";
    private const string PartSeedIndexOption = "Part Seed Index";

    private readonly GeometryColorWriter _writer = new();
    private int[] _primitiveParts = [];
    private readonly GeometryAttributeConverter _converter = new();
    private GeometryAttribute? _convertedValues;
    private readonly GeometrySelection _selection = new();
    private string _statusMessage = string.Empty;
    private string _conversionNote = string.Empty;
    private Geometry? _lastSource;

    [Input(Guid = "9d3b6e58-1c47-4fa2-b8e0-73a5c9d2f614")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "e2a95c07-6b38-4d1f-a4c6-58f0b7e3d921")]
    public readonly InputSlot<List<Vector4>> Colors = new();

    [Input(Guid = "a6c48e21-3d9f-4b75-8f0a-2e7d1c9b5348")]
    public readonly InputSlot<string> Attribute = new();

    [Input(Guid = "b08f2e64-7a1d-4c53-95e8-d3c60fb7a419", MappedType = typeof(Domains))]
    public readonly InputSlot<int> Domain = new();

    [Input(Guid = "17e0d5a9-b4c2-4f83-96b7-d3f8a1e6c452", MappedType = typeof(WrapModes))]
    public readonly InputSlot<int> Wrap = new();

    [Input(Guid = "2d7c5f1b-e834-4b96-a7d2-08f6b39c4ea1")]
    public readonly InputSlot<string> Selection = new();
}
