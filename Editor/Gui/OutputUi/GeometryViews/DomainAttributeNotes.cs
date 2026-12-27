#nullable enable
using System.Text;
using T3.Core.DataTypes;

namespace T3.Editor.Gui.OutputUi.GeometryViews;

/// <summary>
/// How many custom attributes each domain segment carries and a tooltip text listing all of them. Rebuilt only when
/// attributes are added, removed or change their type, so animated values don't allocate.
/// </summary>
internal sealed class DomainAttributeNotes
{
    public DomainAttributeNotes(int segmentCount)
    {
        _customCounts = new int[segmentCount];
        _notes = new string?[segmentCount];
    }

    public ReadOnlySpan<int> CustomCounts => _customCounts;

    /// <summary>The attributes per segment; null for segments without any.</summary>
    public ReadOnlySpan<string?> Notes => _notes;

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
        for (var segment = 0; segment < segmentDomains.Length; segment++)
        {
            _customCounts[segment] = 0;
            _notes[segment] = null;
            if (segmentDomains[segment] is not { } domain)
                continue;

            _builder.Clear();
            _customCounts[segment] = AppendAttributes(attributes, domain, isCustom: true, "Custom attributes:");
            if (_customCounts[segment] > 0 && domain != AttributeDomain.Edge)
                _builder.Append("\nSnippets on any domain can read them as @Name.");

            AppendAttributes(attributes, domain, isCustom: false, "Standard attributes:");
            if (_builder.Length > 0)
                _notes[segment] = _builder.ToString();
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

    /// <returns>The number of attributes listed.</returns>
    private int AppendAttributes(GeometryAttributes attributes, AttributeDomain domain, bool isCustom, string title)
    {
        var count = 0;
        for (var index = 0; index < attributes.Count; index++)
        {
            var attribute = attributes[index];
            if (attribute.Domain != domain || IsCustom(attribute.Name) != isCustom)
                continue;

            if (count++ == 0)
                _builder.Append(_builder.Length > 0 ? "\n\n" : "").Append(title);

            // ImGui reads tooltip text as a format string, and attribute names are user input
            _builder.Append("\n  ").Append(attribute.Name.Replace("%", "%%"))
                    .Append(" (").Append(GeometryStatsPanel.GetTypeName(attribute)).Append(')');
        }

        return count;
    }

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
    private readonly string?[] _notes;
    private readonly StringBuilder _builder = new();
    private int _signature;
}
