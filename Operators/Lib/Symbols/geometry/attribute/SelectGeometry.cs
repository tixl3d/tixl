#nullable enable
using Lib.Utils;
using T3.Core.Utils;

namespace Lib.geometry.attribute;

/// <summary>
/// Selects elements of a Geometry by their index: a range, a percentage or a text pattern. Scatter shuffles the order
/// that the modes pick from, so every mode can also select randomly, without picking an element twice.
/// Within lets them pick from the elements that are already selected.
/// </summary>
[Guid("617dcaf4-4925-4ffe-acb2-c4438ec2453f")]
internal sealed class SelectGeometry : Instance<SelectGeometry>, IStatusProvider, IInputStatusProvider, IGeometryElementPicker
{
    [Output(Guid = "96253452-f00b-460c-9573-899675d5c2cc")]
    public readonly Slot<Geometry?> Result = new();

    public SelectGeometry()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var domain = (GeometrySelectionWriter.Domains)Domain.GetValue(context).Clamp(0, 4);
        var mode = (Modes)Mode.GetValue(context).Clamp(0, 2);
        var start = Start.GetValue(context);
        var limit = Count.GetValue(context);
        var step = Math.Max(1, Step.GetValue(context));
        var percentage = Percentage.GetValue(context);
        var pattern = Pattern.GetValue(context) ?? string.Empty;
        var scatter = Scatter.GetValue(context).Clamp(0, 1);
        var seed = Seed.GetValue(context);
        var combine = (Combinations)Combine.GetValue(context).Clamp(0, 4);
        var invert = Invert.GetValue(context);
        var name = SetAttribute.GetValue(context);
        _patternError = string.Empty;
        _statusMessage = string.Empty;
        PickedDomain = GeometrySelectionWriter.ToAttributeDomain(domain);
        IsPickedByList = mode == Modes.Pattern;
        PickVersion++;
        _pickedCount = 0;

        if (source == null)
        {
            Result.Value = null;
            return;
        }

        var count = _writer.Begin(source, domain);
        if (count == 0 && domain == GeometrySelectionWriter.Domains.Parts)
        {
            _statusMessage = "The geometry has no parts.";
        }
        else if (count == 0 && domain == GeometrySelectionWriter.Domains.Edges)
        {
            _statusMessage = "The geometry has no edges. Only polygons have them.";
        }

        if (_isSelected.Length < count)
            _isSelected = new bool[count];

        // Within picks from the selected elements as if they were the only ones
        var isWithin = combine == Combinations.Within && TryCollectCandidates(name, count);
        var candidateCount = isWithin ? _candidateCount : count;
        switch (mode)
        {
            case Modes.Range:
                SelectRange(candidateCount, start, limit, step);
                break;
            case Modes.Percentage:
                SelectRange(candidateCount, start, (int)MathF.Round(candidateCount * percentage.Clamp(0, 1)), 1);
                break;
            default:
                IndexPattern.Evaluate(pattern, _isSelected, candidateCount, out var error);
                _patternError = error ?? string.Empty;
                break;
        }

        var weights = _writer.Weights;
        if (isWithin)
            Array.Clear(weights, 0, count);

        if (scatter > 0)
            UpdateOrder(candidateCount, scatter, seed);

        for (var place = 0; place < candidateCount; place++)
        {
            var candidate = scatter > 0 ? _order[place] : place;
            weights[isWithin ? _candidates[candidate] : candidate] = _isSelected[place] ? 1 : 0;
        }

        _pickedCount = count;

        // Intersecting keeps soft weights, and inverts only among the elements selected before
        var combination = combine switch
                              {
                                  Combinations.Add                  => GeometrySelectionWriter.Combinations.Add,
                                  Combinations.Remove               => GeometrySelectionWriter.Combinations.Remove,
                                  Combinations.Intersect            => GeometrySelectionWriter.Combinations.Intersect,
                                  Combinations.Within when isWithin => GeometrySelectionWriter.Combinations.Intersect,
                                  _                                 => GeometrySelectionWriter.Combinations.Replace,
                              };
        Result.Value = _writer.Finish(name, combination, invert);
    }

    /// <summary>The elements that are selected so far.</summary>
    /// <returns>False without an existing selection, so there is nothing to limit.</returns>
    private bool TryCollectCandidates(string? name, int count)
    {
        if (!_writer.TryGetPreviousWeights(name, out var previousWeights))
            return false;

        if (_candidates.Length < count)
            _candidates = new int[count];

        _candidateCount = 0;
        for (var i = 0; i < count; i++)
        {
            if (previousWeights[i] > 0)
                _candidates[_candidateCount++] = i;
        }

        return true;
    }

    /** Every step-th place from start, wrapping past the end. A negative limit selects up to the end instead. */
    private void SelectRange(int count, int start, int limit, int step)
    {
        for (var i = 0; i < count; i++)
        {
            if (limit < 0)
            {
                var first = start < 0 ? Math.Max(0, start + count) : start;
                _isSelected[i] = i >= first && (i - first) % step == 0;
                continue;
            }

            var distance = (int)((((long)i - start) % count + count) % count);
            _isSelected[i] = distance % step == 0 && distance / step < limit;
        }
    }

    /** Which element is at which place, from unchanged at scatter 0 to random at 1. */
    private void UpdateOrder(int count, float scatter, int seed)
    {
        if (count == _orderedCount && scatter == _orderedScatter && seed == _orderedSeed)
            return;

        if (_order.Length < count)
        {
            _order = new int[count];
            _sortKeys = new float[count];
        }

        var seedHash = MathUtils.XxHash((uint)seed);
        for (var i = 0; i < count; i++)
        {
            _order[i] = i;
            _sortKeys[i] = MathUtils.Lerp(i / (float)count, MathUtils.Hash01((uint)i + seedHash), scatter);
        }

        Array.Sort(_sortKeys, _order, 0, count);
        _orderedCount = count;
        _orderedScatter = scatter;
        _orderedSeed = seed;
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return string.IsNullOrEmpty(GetStatusMessage()) ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;
    }

    public string GetStatusMessage() => _patternError.Length > 0 ? _patternError : _statusMessage;

    bool IInputStatusProvider.TryGetInputStatus(Guid inputId, out InputStatus status)
    {
        status = default;
        if (inputId != Pattern.Input.InputDefinition.Id || _patternError.Length == 0)
            return false;

        status = new InputStatus(_patternError);
        return true;
    }

    public AttributeDomain PickedDomain { get; private set; }
    public int PickVersion { get; private set; }
    public bool IsPickedByList { get; private set; }

    bool IGeometryElementPicker.IsPicked(int element) => element < _pickedCount && _writer.Weights[element] > 0;

    void IGeometryElementPicker.CollectPickChanges(AttributeDomain domain, ReadOnlySpan<int> elements, List<(IInputSlot Input, InputValue Value)> changes)
    {
        var domainIndex = 0;
        while (GeometrySelectionWriter.ToAttributeDomain((GeometrySelectionWriter.Domains)domainIndex) != domain)
            domainIndex++;

        AddChange(Domain, domainIndex);
        AddChange(Mode, (int)Modes.Pattern);
        AddChange(Pattern, IndexPattern.Write(elements));

        // With these, the pattern would not mean the elements themselves but places in another order
        AddChange(Scatter, 0);
        if (Combine.Value == (int)Combinations.Within)
            AddChange(Combine, (int)Combinations.Intersect);

        return;

        void AddChange<T>(InputSlot<T> input, T value)
        {
            if (!Equals(input.Value, value))
                changes.Add((input, new InputValue<T>(value)));
        }
    }

    private enum Modes
    {
        Range,
        Percentage,
        Pattern,
    }

    /** The stored values match <see cref="GeometrySelectionWriter.Combinations"/>. */
    private enum Combinations
    {
        Replace,
        Add,
        Remove,
        Intersect,
        Within,
    }

    private readonly GeometrySelectionWriter _writer = new();

    private int _pickedCount;
    private int[] _candidates = [];
    private int _candidateCount;

    /** Per place in the order, not per element. */
    private bool[] _isSelected = [];

    private int[] _order = [];
    private float[] _sortKeys = [];
    private int _orderedCount = -1;
    private float _orderedScatter;
    private int _orderedSeed;
    private string _patternError = string.Empty;
    private string _statusMessage = string.Empty;

    [Input(Guid = "a575d7ef-57fc-4179-a6a4-aae7c1a0eb81")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "5964c39f-4906-452a-be71-f2e0d89419cb", MappedType = typeof(GeometrySelectionWriter.Domains))]
    public readonly InputSlot<int> Domain = new();

    [Input(Guid = "755523ef-459b-4c15-88cf-4a7a8fa16790", MappedType = typeof(Modes))]
    public readonly InputSlot<int> Mode = new();

    [Input(Guid = "b06a1d4b-3ab3-485f-a2e9-51af35f1d3e4")]
    public readonly InputSlot<int> Start = new();

    [Input(Guid = "4cde5a39-5af7-403a-977e-9114cde30182")]
    public readonly InputSlot<int> Count = new();

    [Input(Guid = "486839e5-e4ce-4f6b-8b16-f133570c74ff")]
    public readonly InputSlot<int> Step = new();

    [Input(Guid = "b89c27ba-8ed9-483f-9bb9-c90878a414ea")]
    public readonly InputSlot<float> Percentage = new();

    [Input(Guid = "30a62f8e-9b0b-4e1c-a4da-8063d8ec78bd")]
    public readonly InputSlot<string> Pattern = new();

    [Input(Guid = "372240ef-b7ed-4639-acd1-6a189fc2be56")]
    public readonly InputSlot<float> Scatter = new();

    [Input(Guid = "3519e568-f75a-4432-a9a4-6e6a85a31b7c")]
    public readonly InputSlot<int> Seed = new();

    [Input(Guid = "382e6369-2a13-4b4a-a2d8-64c5abac9979", MappedType = typeof(Combinations))]
    public readonly InputSlot<int> Combine = new();

    [Input(Guid = "455386a1-8a7b-4974-a37a-67a35d807c6a")]
    public readonly InputSlot<bool> Invert = new();

    [Input(Guid = "0901bf24-0f24-4c9b-b0e3-987a1b1fd76d")]
    public readonly InputSlot<string> SetAttribute = new();
}
