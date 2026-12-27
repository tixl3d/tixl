#nullable enable
using System;
using System.Collections.Generic;
using Lib.Utils;
using T3.Core.Utils;

namespace Lib.geometry.attribute;

/// <summary>
/// Colors faces by picking from a color list with an integer-like attribute as
/// index: the part index or seed index (one color per fracture chunk), or any float or int
/// attribute of the incoming geometry, converted to faces if it is stored on another domain.
/// Only selected faces are touched, so with IsCut as selection the cut faces of a fracture
/// can be tinted per chunk while the original surface keeps its color.
/// </summary>
[Guid("5f2a7c19-83d4-4e6b-a0c8-b7e1d9f3a256")]
internal sealed class ColorFacesFromAttribute : Instance<ColorFacesFromAttribute>, IStatusProvider, ICustomDropdownHolder
{
    [Output(Guid = "c81e4b70-2f95-4d3a-96b1-e0d7a5c2f849")]
    public readonly Slot<Geometry?> Result = new();

    public ColorFacesFromAttribute()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var colors = Colors.GetValue(context);
        var attributeName = Attribute.GetValue(context);
        var wrap = (WrapModes)Wrap.GetValue(context).Clamp(0, 1);
        var selectionName = GeometryAttributeChoices.ToSelectionValue(Selection.GetValue(context) ?? string.Empty);

        _lastSource = source;
        _statusMessage = string.Empty;
        _conversionNote = string.Empty;
        if (source == null || source.PrimitiveCount == 0 || colors == null || colors.Count == 0)
        {
            Result.Value = source;
            return;
        }

        var offsets = source.PrimitiveVertexOffsets;
        var cornerCount = source.VertexCount;

        // Start from the existing corner colors so upstream coloring survives on untouched faces
        var output = _output.Attributes.GetOrCreate<Vector4>(GeometryAttributeNames.Color, AttributeDomain.Vertex, cornerCount);
        if (source.Attributes.TryGet<Vector4>(GeometryAttributeNames.Color, AttributeDomain.Vertex, out var existing))
            Array.Copy(existing.Values, output.Values, cornerCount);
        else
            Array.Fill(output.Values, Vector4.One);

        _selection.Collect(source, AttributeDomain.Primitive, selectionName);

        var usePartIndex = attributeName == PartIndexOption;
        var usePartSeed = attributeName == PartSeedIndexOption;
        GeometryAttribute? faceValues = null;
        if (!usePartIndex && !usePartSeed)
            faceValues = FindFaceValues(source, attributeName);

        if (usePartIndex || usePartSeed)
            BuildFaceToPart(source);

        for (var faceIndex = 0; faceIndex < source.PrimitiveCount; faceIndex++)
        {
            if (!_selection.IsSelected(faceIndex))
                continue;

            int index;
            if (usePartIndex)
                index = _faceToPart[faceIndex];
            else if (usePartSeed)
            {
                // Geometry without parts (e.g. the unfractured input while an async
                // fracture is still computing) counts as one implicit part with seed 0
                var partIndex = _faceToPart[faceIndex];
                index = source.Parts.Length == 0 ? 0 : partIndex >= 0 ? source.Parts[partIndex].SeedIndex : -1;
            }
            else
                index = faceValues switch
                            {
                                GeometryAttribute<float> floats when faceIndex < floats.Values.Length => (int)MathF.Round(floats.Values[faceIndex]),
                                GeometryAttribute<int> ints when faceIndex < ints.Values.Length       => ints.Values[faceIndex],
                                _                                                                     => -1,
                            };

            if (index < 0)
                continue;

            var colorIndex = wrap == WrapModes.Repeat
                                 ? index % colors.Count
                                 : Math.Min(index, colors.Count - 1);
            var color = colors[colorIndex];
            for (var c = offsets[faceIndex]; c < offsets[faceIndex + 1]; c++)
            {
                output.Values[c] = color;
            }
        }

        if (_selection.MissingName.Length > 0)
            _statusMessage = $"No float attribute '{_selection.MissingName}'; nothing is colored.";

        // Share everything but the Color attribute
        _output.Positions = source.Positions;
        _output.PrimitiveVertexOffsets = source.PrimitiveVertexOffsets;
        _output.PrimitiveKind = source.PrimitiveKind;
        _output.PrimitiveClosed = source.PrimitiveClosed;
        _output.VertexPoints = source.VertexPoints;
        _output.Parts = source.Parts;
        _shared.Clear();
        foreach (var attribute in source.Attributes)
        {
            if (!string.Equals(attribute.Name, GeometryAttributeNames.Color, StringComparison.OrdinalIgnoreCase))
                _shared.Add(attribute);
        }

        _output.Attributes.Clear();
        foreach (var attribute in _shared)
        {
            _output.Attributes.Add(attribute);
        }

        _output.Attributes.Add(output);
        _output.InvalidateTopologyCaches();
        Result.Value = _output;
    }

    private GeometryAttribute? FindFaceValues(Geometry source, string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            _statusMessage = "Choose an attribute; nothing is colored.";
            return null;
        }

        var attribute = GeometryAttributeConverter.Find(source.Attributes, name, AttributeDomain.Primitive);
        if (attribute is not (GeometryAttribute<float> or GeometryAttribute<int>))
        {
            _statusMessage = $"No float or int attribute '{name}'; nothing is colored.";
            return null;
        }

        _conversionNote = _converter.GetNote(attribute, AttributeDomain.Primitive);
        return _converter.Convert(source, attribute, AttributeDomain.Primitive, ref _convertedValues);
    }

    private void BuildFaceToPart(Geometry geometry)
    {
        if (_faceToPart.Length != geometry.PrimitiveCount)
            _faceToPart = new int[geometry.PrimitiveCount];

        // No parts means one implicit part covering everything
        Array.Fill(_faceToPart, geometry.Parts.Length == 0 ? 0 : -1);
        for (var partIndex = 0; partIndex < geometry.Parts.Length; partIndex++)
        {
            var part = geometry.Parts[partIndex];
            var end = Math.Min(part.PrimitiveStart + part.PrimitiveCount, geometry.PrimitiveCount);
            for (var faceIndex = part.PrimitiveStart; faceIndex < end; faceIndex++)
            {
                _faceToPart[faceIndex] = partIndex;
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

    private enum WrapModes
    {
        Repeat,
        Clamp,
    }

    private const string PartIndexOption = "Part Index";
    private const string PartSeedIndexOption = "Part Seed Index";

    private readonly Geometry _output = new();
    private readonly List<GeometryAttribute> _shared = [];
    private int[] _faceToPart = [];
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

    [Input(Guid = "17e0d5a9-b4c2-4f83-96b7-d3f8a1e6c452", MappedType = typeof(WrapModes))]
    public readonly InputSlot<int> Wrap = new();

    [Input(Guid = "2d7c5f1b-e834-4b96-a7d2-08f6b39c4ea1")]
    public readonly InputSlot<string> Selection = new();
}
