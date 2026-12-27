using ImGuiNET;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using T3.Core.DataTypes;
using T3.Core.Operator;
using T3.Core.Utils;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Interaction;
using T3.Editor.Gui.Interaction.WithCurves;
using T3.Editor.UiModel.InputsAndTypes;
using T3.Editor.UiModel.ProjectHandling;
using T3.Serialization;

namespace T3.Editor.Gui.InputUi.CombinedInputs;

public sealed class CurveInputUi : InputValueUi<Curve>
{
    /// <summary>The range the operator uses, see <see cref="CurveRanges"/>.</summary>
    public CurveRanges Range { get; private set; }

    public override IInputUi Clone()
    {
        return new CurveInputUi
                   {
                       InputDefinition = InputDefinition,
                       Parent = Parent,
                       PosOnCanvas = PosOnCanvas,
                       Relevancy = Relevancy,
                       Size = Size,
                       Range = Range,
                   };
    }
        
    protected override InputEditStateFlags DrawEditControl(string name, Symbol.Child.Input input, ref Curve curve, bool readOnly)
    {
        var comp = ProjectView.Focused?.CompositionInstance;
        if (comp == null)
            return InputEditStateFlags.Nothing;
            
        if (curve == null)
        {
            // value was null!
            ImGui.TextUnformatted(name + " is null?!");
            return InputEditStateFlags.Nothing;
        }
            
        ImGui.Dummy(Vector2.One);    // Add Line Break

        var keepPositionForIcon = ImGui.GetCursorPos();
            
        var cloneIfModified = input.IsDefault;
        var modified= CurveInputEditing.DrawCanvasForCurve(ref curve, input, cloneIfModified, comp, Range, T3Ui.EditingFlags.PreventZoomWithMouseWheel);

        if (CurveEditPopup.DrawPopupIndicator(comp, input, Range, ref curve, keepPositionForIcon, cloneIfModified, out var popupResult))
        {
            modified = popupResult;
        }

        if (cloneIfModified && (modified & InputEditStateFlags.Modified) != InputEditStateFlags.Nothing)
        {
            input.IsDefault = false;
        } 
        return modified;
    }
        
    protected override void DrawReadOnlyControl(string name, ref Curve value)
    {
    }

    public override bool DrawSettings()
    {
        var modified = base.DrawSettings();
        FormInputs.AddVerticalSpace();

        FormInputs.DrawFieldSetHeader("Curve Range");
        var range = Range;
        if (FormInputs.AddEnumDropdown(ref range, null,
                                       """
                                       The part of the curve this operator uses.

                                       Free: no limits.
                                       Normalized X: points stay within 0..1 horizontally. Their values snap to 0 and 1, but can exceed them.
                                       Normalized XY: points stay within 0..1 on both axes.

                                       This only affects editing. Existing curves are not changed.
                                       """,
                                       itemLabel: CurveRangeLimits.GetLabel))
        {
            modified = true;
            Range = range;
        }

        return modified;
    }

    public override void Write(JsonTextWriter writer)
    {
        base.Write(writer);

        if (Range != CurveRanges.Free)
            writer.WriteObject(nameof(Range), Range.ToString());
    }

    public override void Read(JToken inputToken)
    {
        base.Read(inputToken);

        Range = JsonUtils.TryGetEnumValue<CurveRanges>(inputToken?[nameof(Range)], out var range)
                    ? range
                    : CurveRanges.Free;
    }
}