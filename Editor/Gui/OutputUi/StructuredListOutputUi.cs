#nullable enable
using System.Diagnostics;
using ImGuiNET;
using T3.Core.DataTypes;
using T3.Core.Operator;
using T3.Core.Operator.Slots;
using T3.Editor.Gui.OutputUi.Previews;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.TableView;

namespace T3.Editor.Gui.OutputUi;

/// <summary>
/// Lists a CPU list's values in an editable table. Lists of <see cref="Point"/> are rendered as points, with the table
/// or a count in a sidebar (see <see cref="PreviewSidebar"/>); hovering a row marks its point on the render.
/// </summary>
/// <remarks>
/// The hovered row, change tinting and measured layout are kept per view; the sidebar's segment is shared by all.
/// </remarks>
internal sealed class StructuredListOutputUi : OutputUi<StructuredList>
{
    /** What one view of the output shows and has measured. */
    private sealed class View
    {
        public readonly PreviewSidebar Sidebar = new(_sidebarState);
        public readonly PreviewPointGeometry HoveredPoint = new();
        public readonly string?[] Counts = new string?[Segments.Length];
        public bool IsPresentingPoints;
        public int HoveredRow = -1;

        /** The list drawn last and the one before it, to tint the values that changed. */
        public StructuredList? ShownList;
        public StructuredList? PreviousList;

        public string Summary = string.Empty;
        public int SummaryCount = -1;
    }

    /** What the view drawn last presents, which is what the caller asks about right after drawing. */
    public override Type PresentedType => _lastView is { IsPresentingPoints: true } ? typeof(Command) : Type;

    public override IOutputUi Clone()
    {
        return new StructuredListOutputUi()
                   {
                       OutputDefinition = OutputDefinition,
                       PosOnCanvas = PosOnCanvas,
                       Size = Size
                   };
    }

    protected override void Recompute(ISlot slot, EvaluationContext context, string viewId)
    {
        var view = GetView(viewId);
        view.IsPresentingPoints = false;

        // The list is pulled through the preview, so it needn't be evaluated on its own first.
        if (slot is Slot<StructuredList> listSlot
            && view.Sidebar.ShowsPreview
            && IsPointList(listSlot.Value)
            && !PreviewLayout.IsCompactView())
        {
            view.Sidebar.BeginView(context);
            var previousOverlay = context.PreviewOverlay;
            var overlay = previousOverlay;
            overlay.Hovered = GetHoveredPoint(view, listSlot.Value);
            context.PreviewOverlay = overlay;
            view.IsPresentingPoints = _pointsPreview.Render(listSlot, context);
            context.PreviewOverlay = previousOverlay;
            view.Sidebar.EndView(context);
            if (view.IsPresentingPoints)
                return;
        }

        EvaluateWithoutGizmos(slot, context);
    }

    protected override void DrawTypedValue(ISlot slot, string viewId)
    {
        if (slot is not Slot<StructuredList> typedSlot)
        {
            Debug.Assert(false);
            return;
        }

        var view = GetView(viewId);
        var list = typedSlot.Value;
        if (list == null)
        {
            view.IsPresentingPoints = false;
            ImGui.TextUnformatted("NULL?");
            return;
        }

        if (!IsPointList(list) || PreviewLayout.IsCompactView())
        {
            view.IsPresentingPoints = false;
            DrawTable(view, typedSlot, list);
            return;
        }

        UpdateSummary(view, list.NumElements);
        if (view.IsPresentingPoints)
        {
            DrawRendered(view, viewId);
        }

        var sidebar = view.Sidebar;
        if (!sidebar.Begin(Segments, view.Counts))
        {
            view.HoveredRow = -1;
            PreviewLayout.DrawSummary(view.Summary);
            return;
        }

        if (sidebar.Selected == TableSegment)
        {
            DrawTable(view, typedSlot, list);
            view.HoveredRow = TableList.LastHoveredRow;
        }
        else
        {
            view.HoveredRow = -1;
            ImGui.TextUnformatted(view.Summary);
        }

        sidebar.End();
    }

    /** Allocates only the first time a view shows this output; the set of view ids is small and fixed. */
    private View GetView(string viewId)
    {
        if (!_views.TryGetValue(viewId, out var view))
        {
            view = new View();
            _views[viewId] = view;
        }

        _lastView = view;
        return view;
    }

    /** Into the rectangle right of the sidebar while it is open, otherwise onto the output canvas as usual. */
    private void DrawRendered(View view, string viewId)
    {
        if (view.Sidebar.TryGetViewRect(out var viewRect))
        {
            _pointsPreview.DrawRenderedInRect(viewRect);
            return;
        }
        _pointsPreview.DrawRendered(viewId);
    }

    private static void DrawTable(View view, Slot<StructuredList> slot, StructuredList list)
    {
        // Ops like [ReadPointsFromGpu] output a new list per read; an unchanged reference means nothing changed.
        view.PreviousList = list != view.ShownList ? view.ShownList : null;
        view.ShownList = list;

        var modified = TableList.Draw(list, view.PreviousList);
        if (modified)
            slot.DirtyFlag.Invalidate();
    }

    private static bool IsPointList(StructuredList? list)
    {
        return list != null && list.Type == typeof(Point);
    }

    /** Rebuilt only when the count changes, so drawing stays allocation-free. */
    private static void UpdateSummary(View view, int count)
    {
        if (count == view.SummaryCount)
            return;

        view.SummaryCount = count;
        view.Summary = count == 1 ? "1 point" : $"{count:N0} points";
        view.Counts[TableSegment] = PreviewSidebar.FormatCount(count);
    }

    /** The hovered table row's point, for the preview to highlight. */
    private static Geometry? GetHoveredPoint(View view, StructuredList? list)
    {
        var row = view.HoveredRow;
        if (view.Sidebar.Selected != TableSegment || list is not StructuredList<Point> points || row < 0 || row >= points.NumElements)
            return null;

        return view.HoveredPoint.Get(true, points.TypedElements[row].Position);
    }

    private static readonly Guid PreviewSymbolId = Guid.Parse("0c3eb144-a156-4d72-bc7e-afdf13ba61f7");
    private static readonly Guid PreviewInputId = Guid.Parse("37e80d44-7206-4046-9c11-2a8ba34e6929");

    private const int TableSegment = 1;

    private static readonly PreviewSidebar.Segment[] Segments =
        [
            new(Icon.Hidden, "Hide the sidebar; the points use the whole view."),
            new(Icon.DomainPoints, "List the values of the points."),
            new(Icon.Info, "Point count."),
        ];

    /** Shared by all point list outputs and views, so switching ops keeps the layout. */
    private static readonly PreviewSidebar.State _sidebarState = new();

    /** Shared by the views: each renders it and draws the result before the next view renders. */
    private readonly CommandPreview<StructuredList> _pointsPreview = new(PreviewSymbolId, PreviewInputId, "_OutputPreviewCPoints");

    private readonly Dictionary<string, View> _views = new();
    private View? _lastView;
}
