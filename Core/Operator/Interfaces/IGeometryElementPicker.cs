#nullable enable
using System;
using System.Collections.Generic;
using T3.Core.DataTypes;
using T3.Core.Operator.Slots;

namespace T3.Core.Operator.Interfaces;

/// <summary>
/// Implemented by operators that pick elements of a geometry by their index and keep the numbering of their input. While such
/// an operator is selected and shown, clicking elements in the output window changes what it picks.
/// </summary>
public interface IGeometryElementPicker
{
    AttributeDomain PickedDomain { get; }

    /// <summary>Changes with every update, so views can follow without comparing all elements.</summary>
    int PickVersion { get; }

    /// <summary>False while something else than a list of elements decides, like a range that clicking would replace.</summary>
    bool IsPickedByList { get; }

    /// <summary>As of the last update, before anything is combined with an earlier selection.</summary>
    bool IsPicked(int element);

    /// <summary>Adds the inputs that have to change to pick exactly these elements. The operator doesn't change them itself, so the editor can offer undo.</summary>
    /// <param name="elements">In ascending order.</param>
    void CollectPickChanges(AttributeDomain domain, ReadOnlySpan<int> elements, List<(IInputSlot Input, InputValue Value)> changes);
}
