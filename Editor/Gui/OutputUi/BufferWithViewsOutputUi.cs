#nullable enable
using System.Diagnostics;
using ImGuiNET;
using T3.Core.DataTypes;
using T3.Core.Operator;
using T3.Core.Operator.Slots;
using T3.Editor.Gui.OutputUi.Buffers;
using T3.Editor.Gui.OutputUi.Previews;
using T3.Editor.Gui.Styling;

namespace T3.Editor.Gui.OutputUi;

/// <summary>
/// Shows a GPU buffer: renders it as points and, in a sidebar (see <see cref="PreviewSidebar"/>), lists a readback of
/// its values or its count, stride and size. Buffers don't carry their element type, so only a 64-byte stride is
/// rendered as points; other buffers show the sidebar over the whole view. Hovering a row of a point buffer marks the
/// point on the render. Views too small for the controls, like connection tooltips, only show the summary.
/// </summary>
/// <remarks>The table, readback and measured layout are kept per view; the sidebar's segment is shared by all.</remarks>
internal sealed class BufferWithViewsOutputUi : OutputUi<BufferWithViews>
{
    /** What one view of the output shows and has measured. */
    private sealed class View
    {
        public readonly PreviewSidebar Sidebar = new(_sidebarState);
        public readonly BufferTableView TableView = new();
        public readonly PreviewPointGeometry HoveredPoint = new();
        public readonly string?[] Counts = new string?[Segments.Length];
        public bool IsPresentingPoints;

        public string Summary = string.Empty;
        public int SummaryCount = -1;
        public int SummaryStride = -1;
    }

    /** What the view drawn last presents, which is what the caller asks about right after drawing. */
    public override Type PresentedType => _lastView is { IsPresentingPoints: true } ? typeof(Command) : Type;

    public override IOutputUi Clone()
    {
        return new BufferWithViewsOutputUi()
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
        if (slot is not Slot<BufferWithViews> bufferSlot || PreviewLayout.IsCompactView())
        {
            EvaluateWithoutGizmos(slot, context);
            return;
        }

        // The buffer is pulled through the visualizer, so it needn't be evaluated on its own first.
        var sidebar = view.Sidebar;
        if (CanShowPoints(bufferSlot.Value) && sidebar.ShowsPreview)
        {
            sidebar.BeginView(context);
            var previousOverlay = context.PreviewOverlay;
            var overlay = previousOverlay;
            var hasHovered = view.TableView.TryGetHoveredPosition(out var hovered) && sidebar.Selected == TableSegment;
            overlay.Hovered = view.HoveredPoint.Get(hasHovered, hovered);
            context.PreviewOverlay = overlay;
            view.IsPresentingPoints = _pointsPreview.Render(bufferSlot, context);
            context.PreviewOverlay = previousOverlay;
            sidebar.EndView(context);
        }

        if (!view.IsPresentingPoints)
            EvaluateWithoutGizmos(slot, context);

        if (bufferSlot.Value != null && sidebar.Selected == TableSegment)
            view.TableView.UpdateReadback(bufferSlot.Value);
    }

    protected override void DrawTypedValue(ISlot slot, string viewId)
    {
        if (slot is not Slot<BufferWithViews> bufferSlot)
        {
            Debug.Assert(false);
            return;
        }

        var view = GetView(viewId);
        var buffer = bufferSlot.Value;
        var isDefined = buffer?.Buffer is { IsDisposed: false } && buffer.ElementStride > 0;
        if (isDefined)
            UpdateSummary(view, buffer!);

        if (PreviewLayout.IsCompactView() || !isDefined)
        {
            view.IsPresentingPoints = false;
            CustomComponents.StylizedText(nameof(BufferWithViews), Fonts.FontSmall, UiColors.TextMuted);
            ImGui.TextUnformatted(isDefined ? view.Summary : "Undefined");
            return;
        }

        var canShowPoints = CanShowPoints(buffer);
        if (view.IsPresentingPoints)
        {
            DrawRendered(view, viewId);
        }

        var sidebar = view.Sidebar;
        if (!sidebar.Begin(Segments, view.Counts, hasNoPreview: !canShowPoints))
        {
            view.TableView.ClearHover();
            PreviewLayout.DrawSummary(view.Summary);
            return;
        }

        if (sidebar.Selected == TableSegment)
        {
            view.TableView.DrawRangeControls(buffer!.ElementCount);
            view.TableView.DrawTable();
        }
        else
        {
            view.TableView.ClearHover();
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

    private static bool CanShowPoints(BufferWithViews? buffer)
    {
        return buffer is { Srv: not null } && buffer.ElementStride == BufferTableView.PointStride;
    }

    /** Rebuilt only when the buffer layout changes, so drawing stays allocation-free. */
    private static void UpdateSummary(View view, BufferWithViews buffer)
    {
        var count = buffer.ElementCount;
        var stride = buffer.ElementStride;
        if (count == view.SummaryCount && stride == view.SummaryStride)
            return;

        view.SummaryCount = count;
        view.SummaryStride = stride;
        view.Summary = $"{count:N0} × {stride} bytes = {FormatByteSize((long)count * stride)}";
        view.Counts[TableSegment] = PreviewSidebar.FormatCount(count);
    }

    private static string FormatByteSize(long bytes)
    {
        return bytes switch
                   {
                       >= 1L << 30 => $"{bytes / (double)(1L << 30):0.##} GB",
                       >= 1L << 20 => $"{bytes / (double)(1L << 20):0.##} MB",
                       >= 1L << 10 => $"{bytes / (double)(1L << 10):0.##} KB",
                       _           => $"{bytes} bytes",
                   };
    }

    private const int TableSegment = 1;

    private static readonly PreviewSidebar.Segment[] Segments =
        [
            new(Icon.Hidden, "Hide the sidebar; the points use the whole view."),
            new(Icon.DomainPoints, "Read the buffer back from the GPU and list its values.\nOrange values grew since the last frame, blue ones shrank."),
            new(Icon.Info, "Element count, stride and size."),
        ];

    private static readonly Guid PreviewSymbolId = Guid.Parse("6bf2c69e-0ab5-40b2-8ea1-b469333f4247");
    private static readonly Guid PreviewInputId = Guid.Parse("89d49547-bbf2-4acf-80b8-aba4175acade");

    /** Shared by all buffer outputs and views, so switching ops keeps the layout. */
    private static readonly PreviewSidebar.State _sidebarState = new();

    /** Shared by the views: each renders it and draws the result before the next view renders. */
    private readonly CommandPreview<BufferWithViews> _pointsPreview = new(PreviewSymbolId, PreviewInputId, "_OutputPreviewPoints");

    private readonly Dictionary<string, View> _views = new();
    private View? _lastView;
}
