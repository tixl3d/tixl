#nullable enable
using ImGuiNET;
using T3.Core.DataTypes;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Styling;
using Color = T3.Core.DataTypes.Vector.Color;

namespace T3.Editor.Gui.OutputUi.GeometryViews;

/// <summary>
/// How many custom attributes each domain segment carries, and a list of all of them for its tooltip. Rebuilt only when
/// attributes are added, removed or change their type, so animated values don't allocate.
/// </summary>
internal sealed class DomainAttributeNotes
{
    public DomainAttributeNotes(int segmentCount)
    {
        _customCounts = new int[segmentCount];
        DrawList = DrawAttributes;
    }

    public ReadOnlySpan<int> CustomCounts => _customCounts;

    /// <summary>Draws the attributes of a segment into the current tooltip. Kept as a delegate, so passing it doesn't allocate.</summary>
    public readonly Action<int> DrawList;

    /// <param name="segmentDomains">The domain of each segment, null for segments that don't show one.</param>
    public void Update(GeometryAttributes attributes, ReadOnlySpan<AttributeDomain?> segmentDomains)
    {
        var signature = new HashCode();
        for (var index = 0; index < attributes.Count; index++)
        {
            signature.Add(attributes[index].Name);
            signature.Add(attributes[index].Domain);
            signature.Add(attributes[index].ValueType);
        }

        var hash = signature.ToHashCode();
        if (hash == _signature)
            return;

        _signature = hash;
        _entries.Clear();
        Array.Clear(_customCounts);
        for (var index = 0; index < attributes.Count; index++)
        {
            var attribute = attributes[index];
            var segment = segmentDomains.IndexOf(attribute.Domain);
            if (segment < 0)
                continue;

            var isCustom = IsCustom(attribute.Name);
            _entries.Add(new Entry(segment, isCustom, $"<{GeometryStatsPanel.GetTypeName(attribute)}>", "@" + attribute.Name));
            if (isCustom)
                _customCounts[segment]++;
        }
    }

    /// <summary>
    /// False for the attributes generators and importers write to describe the shape itself. Everything else was
    /// added on purpose, including well-known names like Selection and Color.
    /// </summary>
    public static bool IsCustom(string attributeName)
    {
        foreach (var name in StandardNames)
        {
            if (string.Equals(name, attributeName, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }

    private void DrawAttributes(int segment)
    {
        DrawGroup(segment, isCustom: true, "Custom attributes", Color.Mix(UiColors.Text, UiColors.StatusControlled, 0.6f));
        DrawGroup(segment, isCustom: false, "Standard attributes", UiColors.Text);
    }

    private void DrawGroup(int segment, bool isCustom, string title, Color nameColor)
    {
        var hasTitle = false;
        foreach (var entry in _entries)
        {
            if (entry.Segment != segment || entry.IsCustom != isCustom)
                continue;

            if (!hasTitle)
            {
                FormInputs.AddVerticalSpace(8);
                CustomComponents.StylizedText(title, Fonts.FontSmall, UiColors.TextMuted);
                hasTitle = true;
            }

            CustomComponents.StylizedText(entry.TypeLabel, Fonts.FontNormal, UiColors.TextMuted);
            ImGui.SameLine(0, 5 * T3Ui.UiScaleFactor);
            CustomComponents.StylizedText(entry.NameLabel, Fonts.FontNormal, nameColor);
        }
    }

    private readonly record struct Entry(int Segment, bool IsCustom, string TypeLabel, string NameLabel);

    private static readonly string[] StandardNames =
        [
            GeometryAttributeNames.Normal,
            GeometryAttributeNames.TexCoord,
            GeometryAttributeNames.TexCoord2,
            GeometryAttributeNames.HandleIn,
            GeometryAttributeNames.HandleOut,
            GeometryAttributeNames.Orientation,
            GeometryAttributeNames.Scale,
        ];

    private readonly int[] _customCounts;
    private readonly List<Entry> _entries = [];
    private int _signature;
}
