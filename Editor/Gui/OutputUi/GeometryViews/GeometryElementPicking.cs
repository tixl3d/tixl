#nullable enable
using System.Runtime.InteropServices;
using ImGuiNET;
using T3.Core.DataTypes;
using T3.Core.Operator;
using T3.Core.Operator.Interfaces;
using T3.Core.Operator.Slots;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.UiModel.Commands;
using T3.Editor.UiModel.Commands.Graph;
using T3.Editor.UiModel.ProjectHandling;

namespace T3.Editor.Gui.OutputUi.GeometryViews;

/// <summary>
/// Connects the element selection of a <see cref="GeometryTableView"/> with an <see cref="IGeometryElementPicker"/> like
/// [SelectGeometry]: while that operator is selected and shown, the table shows what it picks, and clicks on elements
/// change its parameters, so they can be undone.
/// </summary>
internal sealed class GeometryElementPicking
{
    /// <summary>Call every frame before anything uses the shown domain.</summary>
    /// <param name="domain">The domain to show, because the operator just got selected or its domain changed.</param>
    /// <returns>True if the view should switch to that domain.</returns>
    public bool TryFollowDomain(Instance shownInstance, bool isInOutputWindow, out AttributeDomain domain)
    {
        domain = default;
        _justActivated = false;
        if (!isInOutputWindow
            || shownInstance is not IGeometryElementPicker picker
            || shownInstance.Parent is not { } composition
            || composition.Symbol.SymbolPackage.IsReadOnly
            || !ReferenceEquals(ProjectView.Focused?.NodeSelection.GetSelectedInstanceWithoutComposition(), shownInstance))
        {
            _picker = null;
            return false;
        }

        _justActivated = !ReferenceEquals(picker, _picker);
        _picker = picker;
        _instance = shownInstance;
        domain = picker.PickedDomain;
        if (!_justActivated && domain == _followedDomain)
            return false;

        _followedDomain = domain;
        return true;
    }

    /// <summary>Shows what the operator picks. Call after the domain is settled and before the table handles clicks.</summary>
    public void ReadPicks(GeometryTableView tableView, AttributeDomain? shownDomain, int elementCount)
    {
        if (_picker == null || shownDomain == null)
            return;

        var isPickedDomain = shownDomain == _picker.PickedDomain;
        var hasChanged = _justActivated || _picker.PickVersion != _readVersion || shownDomain != _readDomain;
        _readVersion = _picker.PickVersion;
        _readDomain = shownDomain.Value;

        // Ctrl+click changes a range or percentage too, so it has to start from the elements these select
        _isSeeded = !_picker.IsPickedByList && isPickedDomain && ImGui.GetIO().KeyCtrl && ImGui.IsMouseReleased(ImGuiMouseButton.Left);
        if (hasChanged || _isSeeded)
        {
            var showsPicks = isPickedDomain && (_picker.IsPickedByList || _isSeeded);
            for (var element = 0; element < elementCount; element++)
                tableView.SetSelected(element, showsPicks && _picker.IsPicked(element));
        }

        _selectionVersion = tableView.SelectionVersion;
    }

    /// <summary>Changes the operator if the selection was changed since <see cref="ReadPicks"/>.</summary>
    public void WritePicks(GeometryTableView tableView, AttributeDomain? shownDomain, int elementCount)
    {
        if (_picker == null || shownDomain == null)
            return;

        if (tableView.SelectionVersion == _selectionVersion)
        {
            if (_isSeeded)
                tableView.ClearSelection();

            return;
        }

        _elements.Clear();
        for (var element = 0; element < elementCount; element++)
        {
            if (tableView.IsSelected(element))
                _elements.Add(element);
        }

        _changes.Clear();
        _picker.CollectPickChanges(shownDomain.Value, CollectionsMarshal.AsSpan(_elements), _changes);
        if (_changes.Count == 0)
            return;

        var composition = _instance!.Parent!;
        foreach (var (input, _) in _changes)
        {
            if (!input.HasInputConnections)
                continue;

            ActionToast.Show("{Can't pick elements}  " + input.Input.Name + " of " + _instance.Symbol.Name + " is connected");
            _readVersion = _picker.PickVersion - 1;
            return;
        }

        if (!_picker.IsPickedByList)
            ActionToast.Show("{" + _instance.Symbol.Name + " now selects the elements you pick}");

        var macro = new MacroCommand("Pick elements");
        foreach (var (input, value) in _changes)
            macro.AddAndExecCommand(new ChangeInputValueCommand(composition.Symbol, _instance.SymbolChildId, input.Input, value, _instance));

        UndoRedoStack.Add(macro);
        _followedDomain = shownDomain.Value;
    }

    private IGeometryElementPicker? _picker;
    private Instance? _instance;
    private bool _justActivated;
    private bool _isSeeded;
    private AttributeDomain _followedDomain;
    private AttributeDomain _readDomain;
    private int _readVersion;
    private int _selectionVersion;
    private readonly List<int> _elements = [];
    private readonly List<(IInputSlot Input, InputValue Value)> _changes = [];
}
