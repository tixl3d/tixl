#nullable enable
using System;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Resolves the value of an op's Selection input into one weight per element: empty is Auto (the flowing Selection if
/// there is one, otherwise everything), &lt;All&gt; ignores any selection, and a name that doesn't exist selects nothing.
/// </summary>
internal sealed class GeometrySelection
{
    /// <summary>The name that was asked for but doesn't exist; empty when the selection is fine.</summary>
    public string MissingName { get; private set; } = string.Empty;

    public void Collect(Geometry geometry, AttributeDomain domain, string? value)
    {
        MissingName = string.Empty;
        _selectsEverything = true;
        if (GeometryAttributeChoices.IsAll(value))
            return;

        var count = GeometryElements.GetCount(geometry, domain);
        if (_weights.Length < count)
            _weights = new float[count];

        if (_pointWeights.Length < geometry.PointCount)
            _pointWeights = new float[geometry.PointCount];

        var isNamed = !string.IsNullOrWhiteSpace(value);
        var isFound = GeometryElements.TryGetWeights(geometry, domain, isNamed ? value! : GeometryAttributeNames.Selection, _weights, _pointWeights);
        _selectsEverything = !isFound && !isNamed;
        if (!isFound && isNamed)
            MissingName = value!;
    }

    /// <summary>The weight of an element after <see cref="Collect"/>, 1 when nothing limits the op.</summary>
    public float GetWeight(int element) => _selectsEverything ? 1 : _weights[element];

    /// <summary>For ops that can't fade their effect: whether an element is at least half selected.</summary>
    public bool IsSelected(int element) => GetWeight(element) >= 0.5f;

    private bool _selectsEverything = true;
    private float[] _weights = [];
    private float[] _pointWeights = [];
}
