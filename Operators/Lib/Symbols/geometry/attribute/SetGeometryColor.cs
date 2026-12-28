#nullable enable
using Lib.Utils;
using T3.Core.Utils;

namespace Lib.geometry.attribute;

/// <summary>
/// Blends a single color over a Geometry or its selected elements. The result is a vertex Color, which keeps the
/// borders of selected faces hard and fades with selected points.
/// </summary>
[Guid("3f8a61d7-c25e-4b09-93f4-e17d5a8c60b2")]
internal sealed class SetGeometryColor : Instance<SetGeometryColor>, IStatusProvider, ICustomDropdownHolder
{
    [Output(Guid = "a92c0f4e-61b8-4d73-8e5a-2f94c7d31b06")]
    public readonly Slot<Geometry?> Result = new();

    public SetGeometryColor()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var color = Color.GetValue(context);
        var blendMode = (BlendModes)BlendMode.GetValue(context).Clamp(0, (int)BlendModes.Add);
        var strength = Strength.GetValue(context);
        var selectionName = GeometryAttributeChoices.ToSelectionValue(Selection.GetValue(context) ?? string.Empty);
        _statusMessage = string.Empty;
        _lastSource = source;

        if (source == null)
        {
            Result.Value = null;
            return;
        }

        var domain = GeometryColorWriter.GetLosslessDomain(source);
        _selection.Collect(source, domain, selectionName);
        if (_selection.MissingName.Length > 0)
            _statusMessage = $"No float attribute '{_selection.MissingName}'; nothing is colored.";

        var colors = _writer.Begin(source, domain);
        var count = GeometryElements.GetCount(source, domain);
        for (var i = 0; i < count; i++)
            colors[i] = Vector4.Lerp(colors[i], Blend(colors[i], color, blendMode), strength * _selection.GetWeight(i));

        Result.Value = _writer.Output;
    }

    /** Only Normal replaces the alpha; the other modes combine the colors and keep it. */
    private static Vector4 Blend(Vector4 old, Vector4 color, BlendModes mode)
    {
        var blended = mode switch
                          {
                              BlendModes.Multiply => old * color,
                              BlendModes.Screen   => Vector4.One - (Vector4.One - old) * (Vector4.One - color),
                              BlendModes.Overlay  => new Vector4(Overlay(old.X, color.X), Overlay(old.Y, color.Y), Overlay(old.Z, color.Z), 1),
                              BlendModes.Add      => old + color,
                              _                   => color,
                          };
        if (mode != BlendModes.Normal)
            blended.W = old.W;

        return blended;
    }

    private static float Overlay(float old, float color)
    {
        return old < 0.5f ? 2 * old * color : 1 - 2 * (1 - old) * (1 - color);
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

    private enum BlendModes
    {
        Normal,
        Multiply,
        Screen,
        Overlay,
        Add,
    }

    private readonly GeometryColorWriter _writer = new();
    private readonly GeometrySelection _selection = new();
    private Geometry? _lastSource;
    private string _statusMessage = string.Empty;

    [Input(Guid = "5b17e9c3-84fa-4260-b9d1-0c6e3f7a28d5")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "c6402fd8-1e97-4a3b-8c5d-b38f06a7e192")]
    public readonly InputSlot<Vector4> Color = new();

    [Input(Guid = "08e5d3a9-f7b2-4c16-a04e-6d912bc8f573", MappedType = typeof(BlendModes))]
    public readonly InputSlot<int> BlendMode = new();

    [Input(Guid = "7d29b4f0-3a6c-4e85-91b7-f50ca8e24d63")]
    public readonly InputSlot<float> Strength = new();

    [Input(Guid = "e41f7c82-59d0-4b3e-a6f8-13d7b0954eca")]
    public readonly InputSlot<string> Selection = new();
}
